using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using System.IO;
using V=UnityEngine.Vector3;

public class ElderSetup {
    const string D="Assets/MapPrototype/Characters/YoungElder/";
    const string Original="Assets/MapPrototype/Village_01_Final/Village_Prototype_01.unity";
    const string ScenePath=D+"Village_YoungElder.unity";
    static GameObject Child(string n,Transform parent,V pos=default){
        var g=new GameObject(n);g.transform.SetParent(parent,false);g.transform.localPosition=pos;return g;
    }
    static Transform Part(string name,Transform parent,V pos,V scale,Material mat,PrimitiveType type=PrimitiveType.Cube){
        var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;return g.transform;
    }
    static Material Mat(string name,string hex,string shader="Universal Render Pipeline/Lit"){
        var m=new Material(Shader.Find(shader));ColorUtility.TryParseHtmlString("#"+hex,out var c);
        if(m.HasProperty("_BaseColor")||m.HasProperty("_Color"))m.color=c;
        AssetDatabase.CreateAsset(m,D+"Art/"+name+".mat");return m;
    }
    static ParticleSystem Particles(string name,Transform t,Material mat,float speed,float life){
        var ps=Child(name,t).AddComponent<ParticleSystem>();ps.Stop();
        var main=ps.main;main.loop=false;main.playOnAwake=false;main.startLifetime=life;main.startSize=new ParticleSystem.MinMaxCurve(.03f,.087f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.35f,speed);main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=.38f;
        var em=ps.emission;em.enabled=false;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.1f;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
        return ps;
    }
    static AnimatorController Motions(){
        var controller=AnimatorController.CreateAnimatorControllerAtPath(D+"Motion/Elder.controller");
        var sm=controller.layers[0].stateMachine;
        void Add(string name,int i,float length,float stride,float bob,float lean,bool loop){
            var clip=new AnimationClip{name=name,frameRate=60};
            void Curve(string property,params float[] values){
                var curve=new AnimationCurve();
                for(int j=0;j<values.Length;j++)curve.AddKey(length*j/(values.Length-1),values[j]);
                clip.SetCurve("",typeof(ElderVisual),property,curve);
            }
            Curve("stride",0,stride,0,-stride,0);
            Curve("bob",0,bob,0,loop&&stride!=0?bob:0,0);
            if(loop)Curve("lean",0,lean,0,-lean*.35f,0);
            else Curve("lean",0,-lean,lean*.55f,lean*.2f,0);
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,D+"Motion/"+name+".anim");
            var state=sm.AddState(name,new V(290+i%2*255,50+i/2*85,0));state.motion=clip;
            if(i==0)sm.defaultState=state;
        }
        Add("Idle",0,2.6f,0,.012f,.65f,true);Add("Walk",1,.82f,.69f,.025f,2,true);Add("Run",2,.54f,1,.042f,5,true);
        Add("Attack",3,.55f,.23f,.024f,9,false);Add("Dodge",4,.25f,.8f,.06f,19,false);Add("Hit",5,.27f,.13f,.022f,-12,false);
        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssetIfDirty(controller);return controller;
    }
    static void Sword(Transform socket,Material wood,Material brass,Material steel){
        var s=Child("Wayfarer",socket).transform;
        Part("Grip",s,V.zero,new V(.058f,.16f,.058f),wood,PrimitiveType.Cylinder);
        Part("Pommel",s,new V(0,-.17f,0),V.one*.096f,brass,PrimitiveType.Sphere);
        Part("Guard",s,new V(0,.15f,0),new V(.39f,.062f,.09f),brass);
        Part("Blade",s,new V(0,.61f,0),new V(.092f,.86f,.045f),steel);
        Part("Fuller",s,new V(0,.55f,-.025f),new V(.019f,.68f,.01f),brass);
        Part("Point",s,new V(0,1.035f,0),new V(.067f,.067f,.044f),steel).localRotation=Quaternion.Euler(0,0,45);
    }
    public static string Player(){
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.isDirty||scene.path!=Original||File.Exists(ScenePath)||File.Exists(D+"Motion/Elder.controller"))throw new System.Exception("Requires untouched village and unused output");
        if(!EditorSceneManager.SaveScene(scene,ScenePath,true))throw new System.Exception("Copy failed");
        scene=EditorSceneManager.OpenScene(ScenePath);
        var old=Object.FindAnyObjectByType<VillageWalker>();var cam=old.view;var g=old.gameObject;
        Object.DestroyImmediate(old);Object.DestroyImmediate(g.GetComponent<MeshRenderer>());Object.DestroyImmediate(g.GetComponent<MeshFilter>());
        g.name="Player_YoungElder";g.transform.position=GameObject.Find("PlayerSpawn").transform.position;
        var cc=g.GetComponent<CharacterController>();cc.radius=.3f;cc.height=1.8f;cc.center=V.up*.9f;cc.skinWidth=.034f;cc.stepOffset=.28f;cc.minMoveDistance=0;
        var motor=g.AddComponent<ElderMotor>();motor.controls=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        var t=g.transform;var combat=g.GetComponent<ElderCombat>();
        var combatNode=Child("Combat",t).transform;
        combat.origin=Child("AttackOrigin",combatNode,V.up*.91f).transform;
        var hurt=Child("Hurtbox",combatNode,V.up*.9f).AddComponent<CapsuleCollider>();hurt.height=1.8f;hurt.radius=.3f;hurt.isTrigger=true;
        Child("GroundCheck",t);
        motor.interactionPoint=Child("InteractionPoint",t,V.forward+V.up).transform;
        var target=Child("CameraTarget",t,V.up*.9f).transform;
        var visual=Child("Visual",t).AddComponent<ElderVisual>();visual.transform.rotation=cam.transform.rotation;
        visual.portrait=Child("BodySprite",visual.transform).AddComponent<SpriteRenderer>();
        visual.portrait.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(D+"Source/YoungElder.png");
        visual.portrait.sharedMaterial=Mat("Ink","FFFFFF","YoungElder/Ink");
        visual.socket=Child("WeaponSocket",visual.transform,new V(.165f,1.01f,-.04f)).transform;
        visual.socket.localRotation=Quaternion.Euler(0,0,-43);
        var oak=Mat("Walnut","613622");var brass=Mat("Brass","EFA649");var steel=Mat("Silver","E3FAFF");
        Sword(visual.socket,oak,brass,steel);
        visual.gameObject.AddComponent<Animator>().runtimeAnimatorController=Motions();
        visual.shadow=Part("GroundShadow",t,new V(0,.009f,0),new V(.92f,.003f,.55f),Mat("Shade","3D271C77","Sprites/Default"),PrimitiveType.Cylinder);
        visual.shadow.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var fx=Child("Effects",t).transform;
        visual.dust=Particles("Footfalls",fx,Mat("Dust","DAAF78","Universal Render Pipeline/Particles/Unlit"),1.65f,.27f);
        combat.sparks=Particles("Sparks",fx,Mat("Gold","FFE093","Universal Render Pipeline/Particles/Unlit"),4,.25f);
        var arc=combat.arc=Child("Slash",fx).AddComponent<LineRenderer>();
        arc.enabled=false;arc.sharedMaterial=Mat("Slash","FFFFFF","Sprites/Default");arc.positionCount=29;arc.useWorldSpace=true;
        arc.startColor=new Color(1,.59f,.16f,.22f);arc.endColor=new Color(1,1,.84f,1);arc.widthCurve=AnimationCurve.EaseInOut(0,.03f,1,1);
        PrefabUtility.SaveAsPrefabAssetAndConnect(g,D+"Prefabs/YoungElder.prefab",InteractionMode.AutomatedAction);
        cam.gameObject.AddComponent<ElderFollow>().target=target;
        return g.name+" "+g.transform.position+" "+visual.portrait.sprite.name+" "+motor.controls.name+" "+cam.name;
    }
    public static string Dummy(){
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=ScenePath||Application.isPlaying||GameObject.Find("Training Dummy")||File.Exists(D+"Prefabs/TrainingDummy.prefab"))throw new System.Exception("Check scene");
        var t=Child("Training Dummy",GameObject.Find("Village_Prototype_01/Gameplay").transform,new V(5.6f,0,-32)).transform;
        var wood=Mat("Cedar","A16438");var straw=Mat("Straw","DCAA62");var red=Mat("Target","A43325");
        var black=Mat("Bindings","382723");
        Part("Base",t,V.up*.12f,new V(1,.12f,1),black,PrimitiveType.Cylinder);
        Part("Post",t,V.up*1.03f,new V(.23f,2.03f,.22f),wood);
        Part("Shoulders",t,V.up*1.48f,new V(1.62f,.19f,.21f),wood);
        Part("Padding",t,V.up*1.21f,new V(.73f,.53f,.64f),straw,PrimitiveType.Cylinder);
        Part("Head",t,V.up*1.95f,new V(.52f,.26f,.52f),wood,PrimitiveType.Cylinder);
        foreach(float y in new[]{.81f,1.62f,2.06f})Part("Leather",t,V.up*y,new V(y>2?.54f:.76f,.05f,y>2?.54f:.67f),black,PrimitiveType.Cylinder);
        for(int j=0;j<3;j++)Part("Bullseye",t,new V(0,1.22f,-.33f-.025f*j),new V(.67f-.2f*j,.02f,.67f-.2f*j),j==1?straw:red,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
        var col=t.gameObject.AddComponent<CapsuleCollider>();col.center=V.up*1.1f;col.height=2.2f;col.radius=.38f;
        var box=Child("Hurtbox",t,V.up*1.22f).AddComponent<BoxCollider>();box.size=new V(1,1.85f,1);box.isTrigger=true;
        t.gameObject.AddComponent<ElderHealth>().training=true;
        PrefabUtility.SaveAsPrefabAssetAndConnect(t.gameObject,D+"Prefabs/TrainingDummy.prefab",InteractionMode.AutomatedAction);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
        return EditorSceneManager.OpenScene(ScenePath).path;
    }
}
