#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;

// One-shot, read-only scene audit. The output is a manifest and a set of leads,
// not proof of collision coverage. No changes are made to assets or open scenes.
public static class SceneClippingAudit
{
    const string Header = "level\tcheck\tasset\tobject (sibling index)\tprefab source\tevidence";
    static string F(float n) => n.ToString("0.####", CultureInfo.InvariantCulture);
    static string Vec(V p) => F(p.x)+","+F(p.y)+","+F(p.z);
    static V Abs(V v) => new V(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
    static string PathOf(Transform t)
    {
        if (!t) return "-";
        string value = t.name+"["+t.GetSiblingIndex()+"]";
        while (t.parent) { t=t.parent; value=t.name+"["+t.GetSiblingIndex()+"]/"+value; }
        return value;
    }
    static string Clean(string s) => (s ?? "").Replace('\n',' ').Replace('\r',' ').Replace('\t',' ');
    static StreamWriter Create(string file)
    {
        string path=Path.GetFullPath(file);
        string assets=Path.GetFullPath(Application.dataPath)+Path.DirectorySeparatorChar;
        if (path.StartsWith(assets,StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Write reports outside Assets");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        return new StreamWriter(new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read),
                                new UTF8Encoding(false));
    }

    [MenuItem("Tools/Mountain/Audit map geometry and depth")]
    static void Run()
    {
        string folder=Path.Combine("Library","MountainAudit",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Debug.Log(Scan(folder)+"\n"+Path.GetFullPath(folder));
    }

    public static string Scan(string outputFolder)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("Wait until the Editor is idle in Edit Mode.");
        var active=SceneManager.GetActiveScene();
        int opened=SceneManager.sceneCount;
        using var detail=Create(Path.Combine(outputFolder,"Clipping.tsv"));
        using var issues=Create(Path.Combine(outputFolder,"Findings.tsv"));
        using var summary=Create(Path.Combine(outputFolder,"Summary.tsv"));
        var job=new Audit(detail,issues,summary);
        foreach (string path in AssetDatabase.GetAllAssetPaths()
                 .Where(p=>p.StartsWith("Assets/",StringComparison.Ordinal) &&
                    (p.EndsWith(".unity",StringComparison.OrdinalIgnoreCase) ||
                     p.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase)))
                 .OrderBy(p=>p,StringComparer.Ordinal))
        {
            Scene preview=default;
            job.Begin(path);
            try {
                if (path.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase)) {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!prefab) throw new InvalidDataException("Cannot load prefab");
                    job.Inspect(new[]{prefab},true,false);
                } else {
                    preview=EditorSceneManager.OpenPreviewScene(path);
                    if (!preview.IsValid() || !preview.isLoaded) throw new InvalidDataException("Cannot open preview");
                    job.Inspect(preview.GetRootGameObjects(),false,false);
                }
            }
            catch(Exception e) { job.Error(e); }
            finally {
                if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
                job.End();
            }
        }
        if (active!=SceneManager.GetActiveScene() || opened!=SceneManager.sceneCount)
            throw new InvalidOperationException("Loaded scenes changed during audit. Inspect the Editor before proceeding.");
        return job.Result();
    }

    public static string Live(string outputPath)
    {
        using var log=Create(outputPath);
        var job=new Audit(log,null,null);
        for (int i=0;i<SceneManager.sceneCount;i++) {
            var sc=SceneManager.GetSceneAt(i);
            if (!sc.isLoaded || !sc.IsValid()) continue;
            job.Begin(sc.path);
            try { job.Inspect(sc.GetRootGameObjects(),false,Application.isPlaying); }
            catch(Exception e) { job.Error(e); }
            finally { job.End(); }
        }
        return job.Result();
    }

    sealed class Audit
    {
        readonly StreamWriter detail,issues,summary;
        readonly Dictionary<Material,string> materials=new Dictionary<Material,string>();
        string asset="<project>";
        int scenes,prefabs,failed,flags,checks;
        int nodes,colliders,solid,triggers,disabled,renderers,actors,findings;
        readonly HashSet<string> Expected=new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "ResidentialHouse","NPCHouse","GeneralStore","Blacksmith","Bench","Lantern","Barrel",
            "Crate","Fence","Banner","Fountain","River","WoodenBridge","Boundaries","HiddenCave",
            "Terrain","RiverBanks","Cliffs",
            "Grove0","Grove1","Grove2","Grove3","Bronze Cache","Violet Cache","Elder Herbert","Smith Lorne"
        };
        public Audit(StreamWriter info,StreamWriter risks,StreamWriter totals)
        {
            detail=info; issues=risks; summary=totals;
            detail.WriteLine(Header);
            issues?.WriteLine(Header);
            summary?.WriteLine("asset\tnodes\trenderers\tcolliders\tsolids\ttriggers\tdisabled/inactive\tcontrollers\tfindings");
            Row("INFO","Session",null,DateTime.UtcNow.ToString("o")+" Unity="+Application.unityVersion+
                " RP="+GraphicsSettings.currentRenderPipeline+" playing="+Application.isPlaying+
                " sort="+string.Join(",",SortingLayer.layers.Select(x=>x.name+"="+x.value)));
            for (int i=0;i<32;i++) {
                var ignored=Enumerable.Range(0,32).Where(j=>Physics.GetIgnoreLayerCollision(i,j));
                Row("INFO","Physics",null,i+" "+LayerMask.LayerToName(i)+" ignores="+string.Join(",",ignored));
            }
            Row("INFO","Limits",null,"Preview geometry is source data. Runtime additions, mesh contacts, " +
                "deformed poses, transparent rendering, occlusion, clipping and fast motion require play testing.");
        }
        public void Begin(string path) {
            asset=path;
            if (path.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase)) prefabs++; else scenes++;
            nodes=colliders=solid=triggers=disabled=renderers=actors=findings=0;
        }
        public void Error(Exception e) { failed++; Row("ERROR","Incomplete",null,e.ToString()); }
        public void End() {
            summary?.WriteLine($"{Clean(asset)}\t{nodes}\t{renderers}\t{colliders}\t{solid}\t{triggers}\t{disabled}\t{actors}\t{findings}");
            Row("INFO","Counts",null,$"{nodes} nodes, {renderers} renderers, {solid}/{colliders} solid/total, {findings} leads");
        }
        public string Result() => $"Scenes {scenes}, prefabs {prefabs}, errors {failed}, review {flags}, runtime checks {checks}";
        void Row(string level,string check,Transform t,string evidence)
        {
            string source=!t?"":EditorUtility.IsPersistent(t)?AssetDatabase.GetAssetPath(t):
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
            string line=string.Join("\t",level,check,Clean(asset),Clean(PathOf(t)),Clean(source),Clean(evidence));
            detail.WriteLine(line);
            if (level=="INFO") return;
            if (level=="CHECK") checks++;
            if (level=="REVIEW") flags++;
            findings++; issues?.WriteLine(line);
        }

        // Prefab assets are not loaded in a scene. activeInHierarchy is always
        // false there, even for a fully enabled source hierarchy.
        static bool Active(GameObject g) {
            if (!EditorUtility.IsPersistent(g)) return g.activeInHierarchy;
            for(var t=g.transform;t;t=t.parent) if(!t.gameObject.activeSelf)return false;
            return true;
        }
        static Collider SiblingProxy(Transform t) {
            if(!t.parent || !t.GetComponent<SpriteRenderer>())return null;
            foreach(Transform sibling in t.parent) {
                if(sibling==t || sibling.name!=t.name || !Active(sibling.gameObject))continue;
                if((sibling.position-t.position).sqrMagnitude>.0016f)continue;
                var proxy=sibling.GetComponent<Collider>();
                if(proxy && proxy.enabled && !(proxy is CharacterController) && !proxy.isTrigger)return proxy;
            }
            return null;
        }
        public void Inspect(GameObject[] roots,bool prefab,bool running)
        {
            var hierarchy=roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            nodes=hierarchy.Length;
            var obstacles=new List<Collider>();
            var occupied=new HashSet<Transform>();
            var bodies=new List<CharacterController>();
            foreach (var t in hierarchy) {
                var go=t.gameObject;
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0)
                    Row("REVIEW","MissingScript",t,"Check source asset and runtime collision logic.");
                if (!prefab && PrefabUtility.IsAnyPrefabInstanceRoot(go)) Overrides(go);
                if (go.TryGetComponent<Camera>(out var c))
                    Row("INFO","Camera",t,$"ortho={c.orthographic} size={F(c.orthographicSize)} angles={Vec(t.eulerAngles)} sort={c.transparencySortMode} axis={Vec(c.transparencySortAxis)} mask={c.cullingMask}");
                if (go.TryGetComponent<SortingGroup>(out var group))
                    Row("INFO","SortingGroup",t,$"{group.sortingLayerName} order={group.sortingOrder} enabled={group.enabled}");
                foreach (var col in go.GetComponents<Collider>()) {
                    bool active=col.enabled && Active(go);
                    bool trigger=!(col is CharacterController) && col.isTrigger;
                    colliders++;
                    if (!active) disabled++;
                    else if (trigger) triggers++;
                    else {
                        solid++; obstacles.Add(col);
                        for (var p=t;p;p=p.parent) occupied.Add(p);
                        if (col is CharacterController cc) bodies.Add(cc);
                    }
                    ColliderInfo(col,active,trigger);
                }
                foreach (var r in go.GetComponents<Renderer>()) RendererInfo(r);
                var pose=go.GetComponent("DuelPose");
                if (pose) Sockets(pose,running);
                if (go.GetComponent("ValeLook") || go.GetComponent("ElderVisual") || go.GetComponent("ArenaFoe"))
                    Row("INFO","Actor",t,$"world={Vec(t.position)} local={Vec(t.localPosition)} scale={Vec(t.lossyScale)} visualYawPitchRoll={Vec(t.eulerAngles)}");
            }
            actors=bodies.Count;
            foreach (var t in hierarchy) {
                if (!Active(t.gameObject)) continue;
                string name=t.name.Replace("(Clone)","").Trim();
                if (Expected.Contains(name) && !occupied.Contains(t)) {
                    if(t.TryGetComponent<Light>(out _)&&!t.GetComponentInChildren<Renderer>()){
                        Row("INFO","LightOnly",t,"Light only. Verify physical lamp separately.");continue;
                    }
                    var proxy=SiblingProxy(t);
                    if(proxy) Row("INFO","SiblingProxy",t,PathOf(proxy.transform));
                    else Row("REVIEW","SolidMissing",t,"No active non-trigger collider on this subtree. Check parent or runtime proxies.");
                }
                if (name=="Fountain" && t.TryGetComponent<CapsuleCollider>(out var bowl) &&
                    t.TryGetComponent<MeshFilter>(out var surface) && surface.sharedMesh) {
                    var rim=surface.sharedMesh.bounds.extents;
                    float radius=Mathf.Max(rim.x,rim.z);
                    var edge=t.Find("Pool rim");
                    var rimCollider=edge?edge.GetComponent<MeshCollider>():null;
                    if (rimCollider && rimCollider.enabled && !rimCollider.isTrigger && Active(edge.gameObject) &&
                        rimCollider.sharedMesh && rimCollider.convex) {
                        Bounds world=rimCollider.bounds;
                        float step=Mathf.Min(world.extents.x,world.extents.z);
                        float expected=radius*Mathf.Max(Mathf.Abs(t.lossyScale.x),Mathf.Abs(t.lossyScale.z));
                        V drift=world.center-t.position; drift.y=0;
                        bool covers=step>=expected && step<expected+.1f && drift.magnitude<.02f &&
                                    world.max.y>=t.position.y+1.1f && world.min.y<=t.position.y+.07f;
                        Row(covers?"INFO":"CHECK","RimBounds",edge,
                            $"rim horizontal extent={F(step)} outer radius={F(expected)} offset={F(drift.magnitude)} base={F(world.min.y)} top={F(world.max.y)} central column radius={F(bowl.radius)}. Verify contact all around.");
                    }
                    else if (Mathf.Abs(bowl.radius-radius)>.01f || bowl.height-2*bowl.radius<1.1f)
                        Row("CHECK","BasinFootprint",t,$"capsule radius={F(bowl.radius)} mesh radius={F(radius)} cylindrical section={F(bowl.height-2*bowl.radius)}");
                }
                if (name=="Fountain" || name=="WoodenBridge" || name=="River" ||
                    name=="VillagePlaza" || name=="HiddenCave" || name=="GeneralStore" || name=="Blacksmith")
                    Row("CHECK","Composite",t,"Compare all sub-shapes, paths, ledges and water with geometry in Play Mode.");
                if (t.GetComponent<Renderer>() && !occupied.Contains(t) && t.GetComponent<MeshFilter>() &&
                    t.GetComponent<Renderer>().localBounds.size.y>.65f &&
                    !t.GetComponentInParent<Collider>() && !Expected.Contains(name))
                    Row("INFO","MeshWithoutLocalSolid",t,"May be decorative, composite or covered by a sibling proxy.");
            }
            if (!prefab) foreach (var cc in bodies) Spawn(cc,obstacles,running);
        }

        void Overrides(GameObject go)
        {
            if (PrefabUtility.GetPrefabInstanceStatus(go)==PrefabInstanceStatus.MissingAsset) {
                Row("REVIEW","MissingPrefab",go.transform,"Prefab source missing"); return;
            }
            foreach (var item in PrefabUtility.GetRemovedComponents(go))
                if (item.assetComponent is Collider || item.assetComponent is Renderer)
                    Row("REVIEW","Removed",go.transform,item.assetComponent.GetType().Name+" "+item.assetComponent.name);
            foreach (var item in PrefabUtility.GetAddedComponents(go))
                if (item.instanceComponent is Collider c) Row("INFO","AddedCollider",c.transform,c.GetType().Name);
            var mods=PrefabUtility.GetPropertyModifications(go);
            if (mods==null) return;
            foreach (var m in mods) {
                bool signal=m.target is Collider || m.target is Renderer ||
                    (m.target is GameObject && m.propertyPath=="m_Layer") ||
                    (m.target is Transform && m.propertyPath.StartsWith("m_LocalScale",StringComparison.Ordinal));
                if (!signal) continue;
                bool risky=(m.target is Collider && m.propertyPath=="m_Enabled" && m.value=="0") ||
                    (m.target is Collider && m.propertyPath=="m_IsTrigger" && m.value=="1") ||
                    (m.target is GameObject && m.propertyPath=="m_Layer");
                Row(risky?"REVIEW":"INFO","Override",go.transform,
                    m.target.name+"."+m.propertyPath+"="+(m.objectReference?m.objectReference.name:m.value));
            }
        }

        void ColliderInfo(Collider c,bool active,bool trigger)
        {
            Transform t=c.transform;
            var scale=Abs(t.lossyScale);
            int layer=c.gameObject.layer;
            string label=$"{c.GetType().Name} active={active} enabled={c.enabled} trigger={trigger} layer={layer}:{LayerMask.LayerToName(layer)} world={Vec(t.position)} scale={Vec(t.lossyScale)} angles={Vec(t.eulerAngles)}";
            V size=V.one;
            if (c is BoxCollider box) {
                size=box.size;
                label+=$" center={Vec(box.center)} size={Vec(size)}";
            } else if (c is SphereCollider sphere) {
                size=V.one*(2*sphere.radius);
                label+=$" center={Vec(sphere.center)} radius={F(sphere.radius)}";
            } else if (c is CapsuleCollider cap) {
                size=V.one*(2*cap.radius); size[cap.direction]=cap.height;
                label+=$" center={Vec(cap.center)} radius={F(cap.radius)} height={F(cap.height)} axis={cap.direction}";
                if (cap.height<cap.radius*2-.001f)
                    Row("REVIEW","CapsuleShape",t,"Height below diameter, check effective dimensions.");
            } else if (c is CharacterController cc) {
                size=new V(2*cc.radius,cc.height,2*cc.radius);
                label+=$" center={Vec(cc.center)} radius={F(cc.radius)} height={F(cc.height)} skin={F(cc.skinWidth)} step={F(cc.stepOffset)} minMove={F(cc.minMoveDistance)} slope={F(cc.slopeLimit)} collision={cc.detectCollisions}";
                if (!cc.detectCollisions || cc.skinWidth>=cc.radius || cc.height<2*cc.radius || cc.stepOffset>cc.height)
                    Row("REVIEW","Controller",t,label);
            } else if (c is MeshCollider mesh) {
                label+=$" mesh={(mesh.sharedMesh?mesh.sharedMesh.name:"missing")} convex={mesh.convex}";
                if (!mesh.sharedMesh) Row("REVIEW","MissingMesh",t,label);
                if (mesh.sharedMesh && mesh.sharedMesh.vertexCount>30000)
                    Row("CHECK","MeshCost",t,"vertices="+mesh.sharedMesh.vertexCount);
            }
            Row("INFO","Collider",t,label);
            if (!active && !trigger)
                Row("CHECK","InactiveSolid",t,"Verify intentional inactive, pooled, dead or disabled state.");
            if (Mathf.Min(scale.x,scale.y,scale.z)<.0001f || Mathf.Min(size.x,size.y,size.z)<=.0001f)
                Row("REVIEW","DegenerateCollider",t,label);
            bool movementOnly=layer==2 && c is CharacterController mover && mover.detectCollisions &&
                t.name.EndsWith(" • feet",StringComparison.Ordinal) && t.parent && t.parent.name=="Mountain • roadside camp" &&
                !Physics.GetIgnoreLayerCollision(0,2);
            if (movementOnly) Row("INFO","NonTargetableWalker",t,"NPC walking controller excluded from projectile queries.");
            if (active && !trigger && (layer==2&&!movementOnly || layer==5 || c.GetComponent<ParticleSystem>()))
                Row("REVIEW","UnexpectedSolid",t,label);
        }

        static string Property(Material mat,string name) => mat.HasProperty(name)?F(mat.GetFloat(name)):"shader";
        string MaterialInfo(Material m)
        {
            if (!m || !m.shader) return "<missing>";
            if (materials.TryGetValue(m,out var cached)) return cached;
            string p=AssetDatabase.GetAssetPath(m.shader);
            string states="";
            if (p.StartsWith("Assets/",StringComparison.Ordinal) && p.EndsWith(".shader",StringComparison.OrdinalIgnoreCase) && File.Exists(p)) {
                string source=Regex.Replace(File.ReadAllText(p),@"//[^\n]*|/\*[\s\S]*?\*/","");
                states=" shaderTokens="+string.Join(",",Regex.Matches(source,@"\b(?:ZTest|ZWrite)\s+(?:\w+|\[\w+\])",RegexOptions.IgnoreCase)
                    .Cast<Match>().Select(x=>x.Value).Distinct());
            }
            string description=$"{m.name} shader={m.shader.name} queue={m.renderQueue} type={m.GetTag("RenderType",false)} ZTest={Property(m,"_ZTest")} ZWrite={Property(m,"_ZWrite")} alphaClip={Property(m,"_AlphaClip")}{states}";
            materials[m]=description; return description;
        }

        void RendererInfo(Renderer r)
        {
            renderers++;
            var t=r.transform;
            string info=$"active={r.enabled && Active(t.gameObject)} layer={t.gameObject.layer} world={Vec(t.position)} angles={Vec(t.eulerAngles)} order={r.sortingLayerName}/{r.sortingOrder} localSize={Vec(r.localBounds.size)}";
            if (r is SpriteRenderer s) {
                info+=" sortPoint="+s.spriteSortPoint;
                if (s.sprite) {
                    var rect=s.sprite.rect; var pivot=s.sprite.pivot;
                    info+=" sprite="+s.sprite.name+" pivot="+F(pivot.x/Mathf.Max(rect.width,1))+","+F(pivot.y/Mathf.Max(rect.height,1));
                    if (s.GetComponent("ValeLook") && pivot.y>rect.height*.42f)
                        Row("CHECK","FootPivot",t,info);
                }
                if (Mathf.Abs(r.sortingOrder)>1000) Row("CHECK","ExtremeOrder",t,info);
            }
            var slots=r.sharedMaterials;
            if (slots.Length>1) {
                var labels=new HashSet<string>();
                foreach (var slot in slots) {
                    if (!slot) Row("REVIEW","EmptySlot",t,"One or more submeshes without material.");
                    else labels.Add(MaterialInfo(slot));
                }
                if (t.name=="Fountain" || t.name=="River" || t.name=="VillagePlaza" || t.name=="WoodenBridge")
                    foreach (var entry in labels) Row("INFO","SubmeshMaterial",t,entry);
            }
            var m=r.sharedMaterial;
            if (m && m.shader) {
                string state=MaterialInfo(m);
                info+=" "+state+" slots="+slots.Length;
                if (r is SpriteRenderer && ((m.HasProperty("_ZTest") && Mathf.Approximately(m.GetFloat("_ZTest"),(float)CompareFunction.Always)) ||
                    state.IndexOf("ZTest Always",StringComparison.OrdinalIgnoreCase)>=0))
                    Row("REVIEW","AlwaysDepth",t,state);
                if (m.renderQueue>2500 && m.HasProperty("_ZWrite") && m.GetFloat("_ZWrite")>.5f)
                    Row("CHECK","TransparentDepthWrite",t,state);
                if (!m.shader.isSupported || m.shader.name=="Hidden/InternalErrorShader")
                    Row("REVIEW","UnsupportedShader",t,state);
            } else if (r.enabled && (r is MeshRenderer || r is SpriteRenderer))
                Row("REVIEW","MissingMaterial",t,info);
            Row("INFO",r.GetType().Name,t,info);
        }

        void Sockets(Component pose,bool running)
        {
            using var so=new SerializedObject(pose);
            Transform hand=null;
            foreach (string key in new[]{"hand","off","sheath","back","anchor","tip"}) {
                var field=so.FindProperty(key);
                Transform node=field==null?null:field.objectReferenceValue as Transform;
                if (key=="hand") hand=node;
                if (!node || !node.IsChildOf(pose.transform)) {
                    Row("REVIEW","Socket",pose.transform,key+" missing or outside actor"); continue;
                }
                Row("INFO","Socket",node,key+" local="+Vec(node.localPosition)+" world="+Vec(node.position));
                if (key=="tip") {
                    if (!hand || !node.IsChildOf(hand)) Row("REVIEW","DetachedCrystal",node,PathOf(hand));
                    if (node.name!="CrystalEmissionPoint")
                        Row(running?"REVIEW":"CHECK","CrystalEmissionPoint",node,"Confirm runtime binding and current weapon.");
                }
            }
        }

        // Preview scenes cannot safely use a global query. Compare each vertical
        // controller line with primitive colliders in this hierarchy only. The
        // distance is convex along the segment, including rotated box corners.
        void Spawn(CharacterController cc,List<Collider> all,bool running)
        {
            Transform t=cc.transform;
            var s=Abs(t.lossyScale);
            float radius=cc.radius*Mathf.Max(s.x,s.z);
            V center=t.TransformPoint(cc.center);
            V half=V.up*Mathf.Max(0,cc.height*s.y*.5f-radius);
            V low=center-half, high=center+half;
            foreach (var col in all) {
                var other=col.transform;
                if (other.IsChildOf(t) || t.IsChildOf(other)) continue;
                if (Physics.GetIgnoreLayerCollision(cc.gameObject.layer,col.gameObject.layer)) {
                    if (Expected.Contains(other.name)) Row("REVIEW","LayerPair",t,PathOf(other)+" ignored by layer matrix");
                    continue;
                }
                float separation=PrimitiveGap(low,high,col)-radius;
                if (separation<-.005f) {
                    string kind=running?"BodyContact":"SpawnOverlap";
                    Row(separation< -cc.skinWidth-.01f?"REVIEW":"CHECK",kind,t,PathOf(other)+" estimated overlap="+F(-separation)+" skin="+F(cc.skinWidth));
                }
            }
            Row("INFO","ContactLimit",t,"Up-axis controller. Primitive contacts only. Confirm slopes, mesh floors, scaled parents and scripted collision overrides live.");
        }

        static float PrimitiveGap(V lo,V hi,Collider c)
        {
            var t=c.transform;
            V scale=Abs(t.lossyScale),center,extent=default,axis=default;
            float radius=0;
            if (c is BoxCollider box) {
                center=t.TransformPoint(box.center);
                extent=V.Scale(scale,box.size)*.5f;
            } else if (c is CapsuleCollider cap) {
                center=t.TransformPoint(cap.center);
                int i=cap.direction;
                radius=cap.radius*Mathf.Max(scale[(i+1)%3],scale[(i+2)%3]);
                axis[i]=Mathf.Max(0,scale[i]*cap.height*.5f-radius);
            } else if (c is SphereCollider sphere) {
                center=t.TransformPoint(sphere.center);
                radius=sphere.radius*Mathf.Max(scale.x,scale.y,scale.z);
            } else if (c is CharacterController ctrl) {
                center=t.TransformPoint(ctrl.center);
                radius=ctrl.radius*Mathf.Max(scale.x,scale.z);
                axis.y=Mathf.Max(0,scale.y*ctrl.height*.5f-radius);
            } else return float.PositiveInfinity;
            var inv=Quaternion.Inverse(t.rotation);
            var a=inv*(lo-center); var delta=inv*(hi-lo);
            V boxSize=extent+axis;
            float Sqr(float f) => V.Max(V.zero,Abs(a+delta*f)-boxSize).sqrMagnitude;
            float left=0,right=1;
            for (int j=0;j<20;j++) {
                float step=(right-left)/3;
                if (Sqr(left+step)<Sqr(right-step)) right-=step; else left+=step;
            }
            return Mathf.Sqrt(Sqr((left+right)*.5f))-radius;
        }
    }
}
#endif


