using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

// Actor roots never inherit the card's rotation. Each step uses the controller's
// swept capsule (including its built-in slide). Subdivide large skill/knockback
// moves too, so a hitch cannot turn them into a teleport.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class SummitMotion {
    public const int Solid=8;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){
        court=default;
        System.Array.Clear(contacts,0,contacts.Length);
        SceneManager.sceneLoaded-=Install;
        SceneManager.sceneLoaded+=Install;
    }
    static void Install(Scene scene,LoadSceneMode mode){
        if(!scene.path.StartsWith("Assets/MapPrototype/"))return;
        if(scene.name.StartsWith("Village"))SummitTerrain.Install(scene);
        if(scene.name=="CombatTestArena")court=scene;
        foreach(var root in scene.GetRootGameObjects()){
            foreach(var c in root.GetComponentsInChildren<CharacterController>()){
                c.minMoveDistance=0;
                c.skinWidth=Mathf.Min(c.skinWidth,Mathf.Max(.018f,c.radius*.1f));
                if(!scene.name.StartsWith("Village"))c.stepOffset=0;
            }
        }
        Physics.SyncTransforms();
    }
    static Scene court;
    static readonly Collider[] contacts=new Collider[32];
    // The court is level. Clip the horizontal footprint before native movement:
    // rounded capsule feet can otherwise roll over a low prop, even with stepOffset=0.
    static V CourtStep(CharacterController body,V delta){
        if(delta.x==0&&delta.z==0)return delta;
        V origin=body.transform.position+body.center;
        origin.y=.42f;
        V next=origin+new V(delta.x,0,delta.z);
        float radius=body.radius+body.skinWidth+.006f;
        int count=Physics.OverlapSphereNonAlloc(next,radius+.15f,contacts,~0,QueryTriggerInteraction.Ignore);
        for(int pass=0;pass<3;pass++){
            bool changed=false;
            for(int i=0;i<count;i++){
                var o=contacts[i];
                if(!o||o==body||o.bounds.max.y<.12f||o.bounds.min.y>1.25f||
                    Physics.GetIgnoreLayerCollision(body.gameObject.layer,o.gameObject.layer))continue;
                float margin=radius;
                V point;
                if(o is CharacterController other){
                    point=other.transform.position+other.center; margin+=other.radius+other.skinWidth;
                }else if(o is CapsuleCollider cap&&cap.direction==1){
                    point=cap.bounds.center;margin+=cap.bounds.extents.x;
                }else{
                    if(o is MeshCollider mesh&&!mesh.convex)continue;
                    point=o.ClosestPoint(new V(next.x,o.bounds.center.y,next.z));
                }
                point.y=origin.y;
                V away=next-point;float d=away.magnitude;
                if(d>=margin-.0001f||d<.0001f)continue;
                V n=away/d;
                float correction=Mathf.Min(margin-d,V.Dot(n,origin-next));
                if(correction>.0001f){next+=n*correction;changed=true;}
            }
            if(!changed)break;
        }
        return new V(next.x-origin.x,delta.y,next.z-origin.z);
    }
    
    public static CollisionFlags Move(CharacterController body,V delta){
        if(!body||!body.enabled||delta.sqrMagnitude<=1e-13f)return CollisionFlags.None;
        int n=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/Mathf.Min(.14f,Mathf.Max(.06f,body.radius*.48f))));
        var inc=delta/n;
        CollisionFlags result=CollisionFlags.None;
        bool flat=body.gameObject.scene==court;
        for(int i=0;i<n;i++){
            V step=flat?CourtStep(body,inc):inc;
            if((step-inc).sqrMagnitude>.0000001f)result|=CollisionFlags.Sides;
            result|=body.Move(step);
        }
        return result;
    }
    // Spawn only. Ignore the supporting floor and trigger volumes.
    public static V SafeHome(CharacterController actor,V p){
        var spawnHits=new Collider[24];
        for(int ring=0;ring<=14;ring++)for(int i=0;i<(ring==0?1:16);i++){
            V f=p+Quaternion.Euler(0,22.5f*i,0)*V.right*(ring*.35f);
            float r=actor.radius;
            V o=f+actor.center;
            var dy=V.up*Mathf.Max(0,actor.height*.5f-r);
            int n=Physics.OverlapCapsuleNonAlloc(o-dy+V.up*.05f,o+dy,r,spawnHits,~0,QueryTriggerInteraction.Ignore);
            bool clear=n<spawnHits.Length;
            for(int j=0;j<n;j++)if(spawnHits[j]!=actor&&spawnHits[j].bounds.max.y>f.y+.12f){clear=false;break;}
            if(clear)return f;
        }
        return p;
    }
    public static GameObject Base(Transform root,string label,V where,bool arena){
        var obj=new GameObject(label);
        obj.transform.SetParent(root,false);obj.transform.position=where;
        obj.layer=arena?Solid:0;
        return obj;
    }
    public static void Box(Transform root,string name,V where,V size,bool arena){
        var box=Base(root,name,where,arena).AddComponent<BoxCollider>();
        box.size=size;box.center=V.up*size.y*.5f;
    }
    public static void Post(Transform root,string name,V where,float radius,float high,bool arena){
        var post=Base(root,name,where,arena).AddComponent<CapsuleCollider>();
        post.radius=radius;post.height=Mathf.Max(radius*2,high);post.center=V.up*(high*.5f);
    }
    public static void Market(Transform root,string id,V p,bool arena){
        switch(id){
            case "stall": Box(root,id,p,new V(2.8f,2.15f,1.32f),arena);break;
            case "cart": Box(root,id,p,new V(2.03f,1.02f,.96f),arena);break;
            case "crates": Box(root,id,p,new V(1.16f,1.04f,.88f),arena);break;
            case "sacks": Box(root,id,p,new V(.92f,.68f,.7f),arena);break;
            case "crate_apples": Box(root,id,p,new V(.78f,.62f,.54f),arena);break;
            case "sapling": Post(root,id,p,.17f,1.65f,arena);break;
            case "tree_pink": if(Mathf.Abs(p.x)<15&&Mathf.Abs(p.z)<16)Post(root,id,p,.44f,2.6f,arena);break;
            case "rock_a": Post(root,id,p,.38f,.82f,arena);break;
            case "street_lamp": Post(root,id,p,.18f,2.65f,arena);break;
            case "pot_flowers": Post(root,id,p,.26f,.61f,arena);break;
            case "barrel": Post(root,id,p,.32f,.93f,arena);break;
        }
    }
}