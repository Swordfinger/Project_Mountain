using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using static ArmoryArt;
public class BuildDojo {
 const string file=D+"Scenes/CombatTestArena.unity";
 static GameObject Node(string n,Transform t,V p=default){
    var g=new GameObject(n);g.transform.SetParent(t,false);g.transform.localPosition=p;return g;
 }
 static Material Paint(string n,string hex,bool lit=false){
    ColorUtility.TryParseHtmlString("#"+hex,out var c);var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=c;m.SetFloat("_Smoothness",.1f);
    if(lit){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c.linear*1.6f);}
    AssetDatabase.CreateAsset(m,P+n+".mat");return m;
 }
 static GameObject Part(Transform t,V pos,V scale,Material mat,bool solid=false,bool round=false){
    var o=GameObject.CreatePrimitive(round?PrimitiveType.Cylinder:PrimitiveType.Cube);o.transform.SetParent(t,false);o.transform.localPosition=pos;o.transform.localScale=scale;
    if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());else o.layer=8;
    o.GetComponent<Renderer>().sharedMaterial=mat;o.name=mat.name;return o;
 }
 static GameObject From(string path,Transform parent,V p){
    var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MapPrototype/"+path+".prefab"),parent);
    g.transform.localPosition=p;return g;
 }
 static SpriteRenderer SpriteAt(Transform t,Sprite s,V pos,float size,Material ink){
    var g=Node("Silhouette",t,pos);var sr=g.AddComponent<SpriteRenderer>();sr.sprite=s;sr.sharedMaterial=ink;g.transform.localScale=V.one*size;return sr;
 }
 static void Floor(Transform env,Material brass,Material wood,Material rock){
    var dark=Paint("Slate","303442");var gray=Paint("Granite","535563");var tile=Paint("Tile","494B59");var charcoal=Paint("Grout","25222D");
    Part(env,new V(0,-.24f,0),new V(42,.46f,40),charcoal,true);
    var paving=Node("Paving",env).transform;
    for(int x=-10;x<=10;x++)for(int z=-9;z<=9;z++){
        var b=Part(paving,new V(x*2,-.04f,z*2),new V(1.978f,.08f,1.978f),(x*x+z*z)%7==0?gray:(x+z)%3==0?dark:tile);
        b.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;b.isStatic=true;
    }
    foreach(float radius in new[]{5.7f,6,13.5f}){
        for(int i=0;i<80;i++){
            float yaw=i*4.5f;var q=Quaternion.Euler(0,yaw,0);
            Part(env,q*V.forward*radius+V.up*.008f,new V(radius*.077f,.014f,.065f),brass).transform.rotation=q;
        }
    }
    foreach(int sign in new[]{-1,1}){
        Part(env,new V(sign*20,1,0),new V(1,2,40),rock,true);
        Part(env,new V(0,1,sign*18),new V(40,2,1),rock,true);
        for(int j=-16;j<=16;j+=4){
            foreach(var p in new[]{new V(j,0,sign*18),new V(20*sign,0,j)}){
                Part(env,p+V.up*1.9f,new V(.74f,3.8f,.74f),wood,true);
                Part(env,p+V.up*3.7f,new V(1,.18f,1),brass);
                From("Village_01_Final/Prefabs/Grove"+((j+16)/4%4),env,p+p.normalized*4);
                From("Village_01_Final/Prefabs/Lantern",env,p+V.up*3.9f);
            }
        }
        for(int j=-1;j<=1;j+=2){
            V p=new V(sign*8,0,6*j);
            Part(env,p+V.up*1.1f,new V(1.35f,2.2f,3.7f),rock,true);
            Part(env,p+V.up*2.22f,new V(1.5f,.18f,3.95f),brass);
            From("Village_01_Final/Prefabs/Banner",env,p+V.up*2.3f);
            From("Village_01_Final/Prefabs/Lantern",env,p+V.right*sign*1.35f);
        }
    }
 }
 public static string Build(){
    var old=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if(old.isDirty||Application.isPlaying||Application.dataPath!=System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),"Mountain_B_MapPrototype","Assets").Replace('\\','/')||System.IO.File.Exists(file)||System.IO.File.Exists(P+"Slate.mat"))throw new System.Exception("Unsafe output");
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var r=TuneArms.Rules;
    var root=Node("Moon Court",null).transform;
    var light=Node("Dusk",root).AddComponent<Light>();light.type=LightType.Directional;light.shadows=LightShadows.Soft;light.intensity=1.38f;light.color=new Color(1,.87f,.71f);
    light.transform.rotation=Quaternion.Euler(52,135,0);RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.71f,.91f);
    var wood=Paint("Cypress","75342C");var brass=Paint("Old Gold","BD8850");var rock=Paint("Basalt","373441");var sea=Paint("Spring","27C0CC",true);
    Floor(Node("Training grounds",root).transform,brass,wood,rock);
    var g=From("Wayfarer/Prefabs/Wayfarer",root,new V(0,.12f,-8));
    PrefabUtility.UnpackPrefabInstance(g,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
    var h=g.AddComponent<DuelHero>();h.rules=r;h.inv=g.GetComponent<ValeJourney>();h.inv.enabled=false;h.inv.health.maximum=r.hp;
    var items=new ValeItem[9];System.Array.Copy(h.inv.items,items,5);for(int i=0;i<4;i++)items[5+i]=r.arms[i].item;h.inv.items=items;
    h.look=g.GetComponentInChildren<ValeLook>();
    var cam=Node("Arena Camera",root,new V(0,24,-30)).AddComponent<Camera>();cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=6.5f;cam.transform.rotation=Quaternion.Euler(45,0,0);cam.gameObject.AddComponent<AudioListener>();
    var follow=cam.gameObject.AddComponent<ElderFollow>();follow.target=g.transform.Find("CameraTarget");follow.zoom=6.5f;
    h.fx=Node("Combat FX",root).AddComponent<DuelFX>();h.fx.rules=r;
    h.shots=Node("Missiles",root).AddComponent<MissilePool>();var pose=h.pose=g.AddComponent<DuelPose>();pose.h=h;
    pose.hand=Node("WeaponSocket",g.transform).transform;pose.off=Node("OffHandSocket",g.transform).transform;pose.tip=Node("ProjectileSpawnPoint",pose.hand).transform;
    pose.sheath=Node("SheathSocket",g.transform).transform;pose.back=Node("BackSocket",g.transform).transform;pose.anchor=Node("VFXAnchor",g.transform).transform;
    Node("Battle HUD",root).AddComponent<DuelHUD>().h=h;
    h.racks=new Transform[4];h.drops=new GameObject[4];
    for(int i=0;i<4;i++){
        var t=h.racks[i]=Node(r.arms[i].item.title,root,new V(-4.5f+i*3,0,-6.5f)).transform;
        Part(t,V.up*.16f,new V(1.85f,.16f,1.85f),rock,false,true);
        Part(t,V.up*.35f,new V(1.65f,.05f,1.65f),brass,false,true);Part(t,V.up*.43f,new V(1.5f,.06f,1.5f),wood,false,true);
        var drop=h.drops[i]=(GameObject)PrefabUtility.InstantiatePrefab(r.arms[i].pickup,t);
        drop.transform.localPosition=V.up*1.38f;drop.transform.localRotation=Quaternion.Euler(45,0,-32);drop.transform.localScale=V.one*.82f;
        var halo=SpriteAt(t,r.rune,V.up*.51f,2,r.ink);halo.transform.rotation=Quaternion.Euler(90,0,0);halo.color=r.arms[i].tint;
    }
    h.shrine=Node("Restoration",root,new V(7,0,-9)).transform;Part(h.shrine,V.up*.32f,new V(1.6f,.32f,1.6f),brass,false,true);
    Part(h.shrine,V.up*1.48f,V.one,sea).transform.rotation=Quaternion.Euler(45,45,45);
    r.foes=new FoeStats[7];h.enemies=new ArenaFoe[7];
    string[] titles={"训练木桩","移动靶","剑士","铁卫","破绽斥候","山门守将","术士"};
    V[] points={new V(0,0,-2),new V(5,0,1),new V(-11,0,-2),new V(11,0,-2),new V(-5,0,5),new V(0,0,12),new V(11,0,9)};
    for(int i=0;i<7;i++){
        bool boss=i==5,magic=i==6;
        var stats=r.foes[i]=new FoeStats{title=titles[i],hp=i<2?1500:boss?2000:i==3?980:540,damage=boss?38:16,power=boss?72:i==3?48:26,
          posture=boss?410:i==3?320:120,speed=i==1?2.8f:boss?1:1.45f,wind=boss?1.55f:.85f,recovery=boss?2.2f:1.75f,range=magic?11:boss?3.8f:2.25f,notice=magic?11:6,body=boss?1.55f:1,weakDuration=i==4?3.5f:2};
        var t=Node(titles[i],root,points[i]).transform;var e=h.enemies[i]=t.gameObject.AddComponent<ArenaFoe>();e.hero=h;e.type=i;e.data=stats;
        var c=t.gameObject.AddComponent<CharacterController>();c.height=1.85f*stats.body;c.center=V.up*c.height*.5f;c.radius=.43f*stats.body;c.minMoveDistance=0;
        var pix=new ValePixels();pix.Draw(4,0,0,4,i==3||boss?2:1,magic||boss,i>=2,i<2?1:2);
        var texture=pix.Finish("Opponent"+i);var path=P+"Opponent"+i+".asset";AssetDatabase.CreateAsset(texture,path);var spr=ValePixels.Wrap(texture);AssetDatabase.AddObjectToAsset(spr,path);EditorUtility.SetDirty(texture);AssetDatabase.SaveAssetIfDirty(texture);
        e.art=SpriteAt(t,spr,V.zero,stats.body,r.ink);e.art.transform.rotation=cam.transform.rotation;
        var shade=SpriteAt(t,r.burn,V.up*.035f,1.86f*stats.body,r.ink);shade.transform.rotation=Quaternion.Euler(90,0,0);shade.color=Color.black;
        if(i==0){
            var dummy=From("Characters/YoungElder/Prefabs/TrainingDummy",t,V.zero);PrefabUtility.UnpackPrefabInstance(dummy,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            foreach(var b in dummy.GetComponentsInChildren<Collider>())Object.DestroyImmediate(b);
            Object.DestroyImmediate(dummy.GetComponent<ElderHealth>());e.art.sprite=null;
        }
        e.mark=SpriteAt(t,r.ring,stats.weakOffset,.46f,r.ink);e.mark.enabled=false;
        e.zone=Node("WeakPoint",t,stats.weakOffset).AddComponent<SphereCollider>();e.zone.isTrigger=true;e.zone.radius=stats.weakRadius;e.zone.enabled=false;
    }
    EditorUtility.SetDirty(r);AssetDatabase.SaveAssetIfDirty(r);
    if(!EditorSceneManager.SaveScene(scene,file))throw new System.Exception("Save failed");
    return EditorSceneManager.OpenScene(file).path;
 }
}
