using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.IO;
using V=UnityEngine.Vector3;
public class WayfarerBuild {
    const string D="Assets/MapPrototype/Wayfarer/", Scene=D+"Village_Wayfarer.unity";
    static GameObject Node(string name,Transform parent,V position){
        var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=position;return g;
    }
    static Sprite Art(string name,int id,bool icon=false){
        var draw=new ValePixels();if(icon)draw.Icon(id);else draw.Draw(4,0,0,4,0,false,false,id);
        var texture=draw.Finish(name);string path=D+"Art/"+name+".asset";
        AssetDatabase.CreateAsset(texture,path);var s=ValePixels.Wrap(texture);s.name=name;
        AssetDatabase.AddObjectToAsset(s,path);EditorUtility.SetDirty(texture);AssetDatabase.SaveAssetIfDirty(texture);return s;
    }
    static ValeItem Item(int i,string title,string desc,int slot,int atk=0,int def=0,int life=0){
        var o=ScriptableObject.CreateInstance<ValeItem>();o.title=title;o.description=desc;o.slot=slot;o.attack=atk;o.defense=def;o.life=life;
        o.icon=Art("Emblem_"+i,i,true);AssetDatabase.CreateAsset(o,D+"Items/"+title+".asset");return o;
    }
    static AnimatorController Animations(){
        var ctrl=AnimatorController.CreateAnimatorControllerAtPath(D+"Motion/Wayfarer.controller");var sm=ctrl.layers[0].stateMachine;
        int[] frames={4,8,8,8,6,4};float[] times={2.4f,.78f,.536f,.55f,.25f,.27f};
        var sheet=new Texture2D(512,38*64,TextureFormat.RGBA32,false){name="EightWays",filterMode=FilterMode.Point};
        int row=0;
        for(int i=0;i<6;i++){
            string name=((ValeMotor.Mode)i).ToString();
            var clip=new AnimationClip{name=name,frameRate=frames[i]/times[i]};
            var curve=new AnimationCurve();
            for(int j=0;j<frames[i];j++,row++){
                for(int k=0;k<8;k++){
                    var p=new ValePixels();p.Draw(k,i,j,frames[i],0,false,false);
                    sheet.SetPixels32(k*64,(37-row)*64,64,64,p.Data);
                }
                curve.AddKey(times[i]*j/frames[i],j);
                AnimationUtility.SetKeyRightTangentMode(curve,j,AnimationUtility.TangentMode.Constant);
            }
            curve.AddKey(times[i],frames[i]-1);
            clip.SetCurve("",typeof(ValeLook),"sample",curve);
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=i<3;AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,D+"Motion/"+name+".anim");
            var state=sm.AddState(name,new V(260+i%2*238,45+i/2*80,0));state.motion=clip;if(i==0)sm.defaultState=state;
        }
        sheet.Apply();File.WriteAllBytes(D+"Art/EightWays.png",sheet.EncodeToPNG());Object.DestroyImmediate(sheet);
        AssetDatabase.ImportAsset(D+"Art/EightWays.png");var importer=(TextureImporter)AssetImporter.GetAtPath(D+"Art/EightWays.png");
        importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.SaveAndReimport();
        EditorUtility.SetDirty(ctrl);AssetDatabase.SaveAssetIfDirty(ctrl);return ctrl;
    }
    static Material Mat(string name,string hex){
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));ColorUtility.TryParseHtmlString("#"+hex,out var color);m.color=color;
        AssetDatabase.CreateAsset(m,D+"Art/"+name+".mat");return m;
    }
    static Transform Box(Transform t,string n,V p,V size,Material m){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);Object.DestroyImmediate(g.GetComponent<Collider>());g.name=n;
        g.transform.SetParent(t,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;return g.transform;
    }
    static ValeSite[] Places(Transform parent,Material ink){
        var gold=Mat("Crown","F6B644");gold.EnableKeyword("_EMISSION");gold.SetColor("_EmissionColor",new Color(.7f,.25f,.015f));
        var wood=Mat("Cherry","974522");var rim=Mat("BlackIron","3E2630");var glow=Mat("Amber","FFDF6D");glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(2.5f,1.25f,.24f));
        var sites=new ValeSite[4];
        V[] coords={new V(3.96f,0,-37),new V(-3.88f,0,-32),new V(20,0,-24),new V(-5,0,-12)};
        for(int j=0;j<4;j++){
            var n=new[]{"Bronze Cache","Violet Cache","Smith Lorne","Elder Herbert"}[j];
            var site=sites[j]=Node(n,parent,coords[j]).AddComponent<ValeSite>();var t=site.transform;
            if(j<2){
                site.loot=j==0?new[]{0,1}:new[]{2,3};
                var c=t.gameObject.AddComponent<BoxCollider>();c.size=new V(1.48f,1.1f,1.05f);c.center=V.up*.55f;
                Box(t,"Timber",V.up*.4f,new V(1.45f,.75f,1),wood);
                Box(t,"Foot",V.up*.1f,new V(1.53f,.14f,1.06f),rim);Box(t,"Treasure",V.up*.77f,new V(1.39f,.09f,.95f),glow);
                var lid=site.lid=Node("Hinged lid",t,new V(0,.8f,.5f)).transform;
                Box(lid,"Lid",new V(0,.16f,-.5f),new V(1.5f,.35f,1.04f),wood);
                Box(lid,"Trim",new V(0,0,-.5f),new V(1.54f,.1f,1.09f),gold);
                foreach(int k in new[]{-1,1}){
                    Box(lid,"Band",new V(.53f*k,.18f,-.5f),new V(.11f,.4f,1.1f),gold);
                    Box(t,"Strap",new V(.53f*k,.41f,0),new V(.11f,.73f,1.06f),gold);
                }
                Box(lid,"Lock",new V(0,-.06f,-1.06f),new V(.28f,.32f,.085f),rim);
                Box(lid,"Key",new V(0,-.06f,-1.12f),new V(.105f,.17f,.035f),gold);
            }else{
                var s=t.gameObject.AddComponent<SpriteRenderer>();s.sharedMaterial=ink;s.sprite=Art(n,j==2?2:1);
                var col=t.gameObject.AddComponent<CapsuleCollider>();col.height=1.8f;col.radius=.36f;col.center=V.up*.9f;
                var shadow=Object.Instantiate(GameObject.Find("GroundShadow"),t,false);shadow.transform.localPosition=V.up*.041f;
            }
            var mark=site.sign=Node("Marker",t,V.up*(j<2?2:2.6f)).transform;
            Box(mark,"Seal",V.zero,new V(.58f,.58f,.066f),rim).localRotation=Quaternion.Euler(0,0,45);
            Box(mark,"Gold",V.back*.04f,new V(.5f,.5f,.05f),gold).localRotation=Quaternion.Euler(0,0,45);
            Box(mark,"Mark",new V(0,.058f,-.08f),new V(.089f,.245f,.05f),rim);Box(mark,"Dot",new V(0,-.15f,-.08f),V.one*.094f,rim);
            PrefabUtility.SaveAsPrefabAssetAndConnect(t.gameObject,D+"Prefabs/"+n+".prefab",InteractionMode.AutomatedAction);
        }return sites;
    }
    public static string RefreshArt(){
        var sheet=new Texture2D(512,38*64,TextureFormat.RGBA32,false);
        int row=0;int[] counts={4,8,8,8,6,4};
        for(int i=0;i<6;i++)for(int j=0;j<counts[i];j++,row++)for(int k=0;k<8;k++){
            var p=new ValePixels();p.Draw(k,i,j,counts[i],0,false,false);
            sheet.SetPixels32(k*64,(37-row)*64,64,64,p.Data);
        }
        sheet.Apply();File.WriteAllBytes(D+"Art/EightWays.png",sheet.EncodeToPNG());Object.DestroyImmediate(sheet);AssetDatabase.ImportAsset(D+"Art/EightWays.png");
        foreach(var n in new[]{"Wayfarer","Elder Herbert","Smith Lorne"}){
            var t=AssetDatabase.LoadAssetAtPath<Texture2D>(D+"Art/"+n+".asset");
            var p=new ValePixels();p.Draw(4,0,0,4,0,false,false,n=="Wayfarer"?0:n=="Elder Herbert"?1:2);
            var tex=p.Finish(n);EditorUtility.CopySerialized(tex,t);EditorUtility.SetDirty(t);AssetDatabase.SaveAssetIfDirty(t);Object.DestroyImmediate(tex);
        }
        return row+" strips";
    }
    public static string Build(){
        var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(active.path!="Assets/MapPrototype/Characters/YoungElder/Village_YoungElder.unity"||Application.isPlaying||active.isDirty||File.Exists(Scene)||File.Exists(D+"Art/Wayfarer.asset"))throw new System.Exception("Check input and output paths");
        if(!EditorSceneManager.SaveScene(active,Scene,true))throw new System.Exception("Copy failed");
        active=EditorSceneManager.OpenScene(Scene);
        var old=Object.FindAnyObjectByType<ElderMotor>();var g=old.gameObject;
        PrefabUtility.UnpackPrefabInstance(g,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        var weapon=g.GetComponentInChildren<ElderVisual>();var combat=g.GetComponent<ElderCombat>();
        var fx=combat.sparks;var arc=combat.arc;var start=combat.origin;var input=old.controls;var interact=old.interactionPoint;var shadow=weapon.shadow;var dust=weapon.dust;
        Object.DestroyImmediate(weapon.gameObject);Object.DestroyImmediate(old);Object.DestroyImmediate(combat);Object.DestroyImmediate(g.GetComponent<ElderHealth>());
        var dummy=GameObject.Find("Training Dummy");
        PrefabUtility.UnpackPrefabInstance(dummy,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        Object.DestroyImmediate(dummy.GetComponent<ElderHealth>());dummy.AddComponent<ValeHealth>().training=true;
        g.name="Player_Wayfarer";var game=g.AddComponent<ValeJourney>();var m=game.motor=g.AddComponent<ValeMotor>();
        m.interactionPoint=interact;m.controls=input;m.heading=ValeMotor.Heading.South;
        game.health=g.GetComponent<ValeHealth>();game.health.maximum=120;
        var hit=g.GetComponent<ValeCombat>();hit.sparks=fx;hit.origin=start;hit.arc=arc;hit.damage=16;
        var actor=Node("Pixel Actor",g.transform,V.zero).AddComponent<ValeLook>();actor.game=game;actor.shadow=shadow;actor.dust=dust;
        actor.transform.rotation=Camera.main.transform.rotation;
        actor.animator=actor.gameObject.AddComponent<Animator>();actor.animator.runtimeAnimatorController=Animations();
        var ink=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(ink,D+"Art/Pixel.mat");
        actor.body=actor.gameObject.AddComponent<SpriteRenderer>();actor.body.sharedMaterial=ink;actor.body.sprite=Art("Wayfarer",0);
        game.items=new[]{Item(0,"青铜长剑","谷地铁匠铸造的短锋。交给洛恩可换取护符。",0,12),Item(1,"旅者皮甲","柔软的双层牛皮。村长正为守卫寻找这样的护甲。",1,0,12,30),
            Item(2,"细环链甲","细密的铁环分散冲击，与皮甲共用上衣栏。",1,0,18,15),Item(3,"冒险者披风","绣着金线的紫色披风，赶路时脚步更轻。",2),Item(4,"旅者护符","洛恩赠予的青石护符，镶着一圈古老的铜边。",3,0,4,10)};
        PrefabUtility.SaveAsPrefabAssetAndConnect(g,D+"Prefabs/Wayfarer.prefab",InteractionMode.AutomatedAction);
        game.sites=Places(g.transform.parent,ink);PrefabUtility.RecordPrefabInstancePropertyModifications(game);
        var hud=Node("Village Interface",g.transform.root,V.zero).AddComponent<ValeUI>();hud.game=game;hud.actor=actor;
        Camera.main.GetComponent<ElderFollow>().zoom=6.4f;
        if(!EditorSceneManager.SaveScene(active))throw new System.Exception("Save failed");
        return EditorSceneManager.OpenScene(Scene).path;
    }
}
