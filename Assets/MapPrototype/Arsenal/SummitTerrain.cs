using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

// Collision profiles for the two VillageBuilder revisions and their playable derivatives.
// All dimensions are in the module's own space. No collider is added to the observer,
// player, effects, signs, pickups or ground foliage. Install once, after scene load.
public static class SummitTerrain {
    public const float FountainRadius=3.025f;
    public static void Install(Scene scene){
        if(!Application.isPlaying||!scene.IsValid()||!scene.isLoaded)return;
        foreach(var root in scene.GetRootGameObjects()){
            if(root.name!="Village_Prototype_01"||!root.transform.Find("Landmarks/Fountain")||
               !root.transform.Find("Environment/River")||root.GetComponent<VillageCollisionGeometry>())continue;
            var surfaces=root.AddComponent<VillageCollisionGeometry>();
            // The builder combines several independently solid parts into each mesh.
            // Mesh names stay stable across cloned and renamed Prefab instances.
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
                if(!f.sharedMesh)continue;
                var g=f.gameObject;
                switch(f.sharedMesh.name){
                    case "Spring":Fountain(surfaces,g);break;
                    case "Mosaic":Plaza(surfaces,g);break;
                    case "SpawnStone":{
                        var mid=f.sharedMesh.bounds.center;
                        surfaces.Disc(g,"Spawn plinth",2,-.08f,.115f);
                        g.transform.Find("Spawn plinth").localPosition+=new V(mid.x,0,mid.z);
                        break;
                    }
                    case "HighRoad":case "Crossroads":case "Trails":Roads(f);break;
                    case "Current":Banks(g);break;
                    case "Bridge":Bridge(g);break;
                    case "Grotto":
                        // The first builder revision applied the entrance yaw to X.
                        // Match VillageBuilder and VillageWalker only for this legacy instance.
                        if(scene.path=="Assets/MapPrototype/Village_01/Village_Prototype_01.unity"&&
                           g.name=="HiddenCave"&&Quaternion.Angle(g.transform.localRotation,Quaternion.Euler(124,0,0))<.05f)
                            g.transform.localRotation=Quaternion.Euler(0,124,0);
                        goto case "Boulders";
                    case "Boulders":
                    case "Shore":
                    case "Meadow":
                        // Keep the terrain triangles and the existing compound cave walls.
                        // Grotto also includes the outer boulder faces, arch and walkable floor.
                        if(!g.TryGetComponent<MeshCollider>(out var rock))rock=g.AddComponent<MeshCollider>();
                        if(rock.sharedMesh!=f.sharedMesh)rock.sharedMesh=f.sharedMesh;
                        rock.enabled=true;
                        break;
                    default:FitModule(g,f.sharedMesh.name);break;
                }
            }
            foreach(var site in root.GetComponentsInChildren<ValeSite>(true)){
                if(!site.lid)continue;
                // Cover straps and feet. The opening lid and floating marker stay non-solid.
                FitBox(site.gameObject,new V(0,.58f,-.015f),new V(1.54f,1.16f,1.13f));
            }
            foreach(var body in root.GetComponentsInChildren<CharacterController>(true)){
                if(!body.GetComponent<VillageWalker>()&&!body.GetComponent<ValeMotor>()&&!body.GetComponent<ElderMotor>())continue;
                // The doorstep is 32 cm. Keep the allowance below planter and seat height.
                body.stepOffset=Mathf.Max(.34f,body.stepOffset);
                body.skinWidth=Mathf.Min(body.skinWidth,body.radius*.1f+.004f);
                body.minMoveDistance=0;
            }
            Physics.SyncTransforms();
        }
    }
    static BoxCollider Box(GameObject g,V center,V size,BoxCollider box=null){
        if(!box)box=g.AddComponent<BoxCollider>();
        box.center=center;box.size=size;box.enabled=true;
        return box;
    }
    static void FitBox(GameObject g,V center,V size){
        var box=g.GetComponent<BoxCollider>();
        if(box&&box.isTrigger)return;
        Box(g,center,size,box);
    }
    static void Post(GameObject g,float x,float z,float radius,float bottom,float top){
        var c=g.AddComponent<CapsuleCollider>();
        c.direction=1;c.center=new V(x,(top+bottom)*.5f,z);
        c.radius=radius;c.height=Mathf.Max(radius*2,top-bottom);
    }
    static void Fountain(VillageCollisionGeometry surfaces,GameObject g){
        // A single large capsule narrows at its ends and extends above the lip.
        // Retain it as the central column. The 64-sided convex basin covers the
        // whole pool. Its minimum apothem is 3.021 m, outside the 3 m stone foot.
        if(!g.TryGetComponent<CapsuleCollider>(out var c))c=g.AddComponent<CapsuleCollider>();
        c.direction=1;c.radius=.51f;c.center=V.up*2.66f;c.height=4.26f;
        c.isTrigger=false;c.enabled=true;
        surfaces.Disc(g,"Pool rim",FountainRadius,-.15f,1.17f);
        surfaces.Disc(g,"Middle bowl",1.65f,2.17f,2.73f);
        surfaces.Disc(g,"Top bowl",.98f,3.73f,4.29f);
    }
    static void Plaza(VillageCollisionGeometry surfaces,GameObject g){
        surfaces.Disc(g,"Paving",11,-.06f,.073f);
        for(int i=0;i<4;i++){
            float a=Mathf.PI*(.25f+i*.5f);
            V p=new V(Mathf.Sin(a),0,Mathf.Cos(a))*11.65f;
            Box(g,p+V.up*.38f,new V(2,.76f,.68f));
            Post(g,p.x+1.34f,p.z,.30f,-.1f,1.2f);
        }
    }
    static void Roads(MeshFilter f){
        // One floor per run of pavers, never one collider per brick.
        void Run(float x,float z,float x1,float z1,float width,float lift){
            var d=new V(x1-x,0,z1-z);
            var t=VillageCollisionGeometry.Part(f.gameObject,"Path");
            t.localRotation=Quaternion.LookRotation(d);
            t.localPosition=new V(x,lift-.03f,z)+d*.5f;
            Box(t.gameObject,V.zero,new V(width,.12f,d.magnitude));
        }
        switch(f.sharedMesh.name){
            case "HighRoad":
                Run(0,-49,0,-10,6,0);Run(0,10,0,22,6,0);Run(0,34,0,50,6,0);break;
            case "Crossroads":
                for(int k=-1;k<=1;k+=2){
                    Run(10*k,0,34*k,0,6,0);Run(27*k,3,27*k,8.5f,4,.002f);
                }
                break;
            case "Trails":
                Run(1,-13,35,-36,3.6f,.013f);
                for(int k=-1;k<=1;k+=2){
                    Run(17*k,-3,17*k,-24,3,.004f);
                    Run(15.5f*k,-22.5f,29*k,-22.5f,3,.009f);
                }
                break;
        }
    }
    static void Banks(GameObject g){
        // VillageBuilder.Current lays down 1 m strips. Use both endpoints of
        // each strip to cover the full 4.18 m half-width on bends; do not
        // cross the 6 m gap under the bridge or overwrite any trigger.
        float Mid(float x)=>28+1.65f*Mathf.Sin(x*.17f)*Mathf.Clamp01(Mathf.Abs(x)/10);
        foreach(var c in g.GetComponents<BoxCollider>()){
            if(c.isTrigger||Mathf.Abs(c.center.x)<3||Mathf.Abs(c.size.x-1.02f)>.01f)continue;
            float x=c.center.x,left=Mid(x-.5f),right=Mid(x+.5f);
            Box(g,new V(x,1,(left+right)*.5f),new V(1.02f,6,8.36f+Mathf.Abs(left-right)),c);
        }
    }
    static void Bridge(GameObject g){
        // Retain the continuous deck, including its 7.5 cm overlap at each bank.
        foreach(var c in g.GetComponents<BoxCollider>()){
            if(c.isTrigger)continue;
            if(c.size.x>6)Box(g,new V(0,-.04f,28),new V(6.4f,.31f,12.15f),c);
            else if(Mathf.Abs(Mathf.Abs(c.center.x)-2.96f)<.01f)
                Box(g,new V(c.center.x,.71f,28),new V(.22f,1.5f,12),c);
        }
        // Lanterns cover the end posts already.
        for(int k=-1;k<=1;k+=2)for(int j=1;j<=3;j++)
            Post(g,2.96f*k,22+3*j,.29f,-.20f,1.74f);
    }
    static void FitModule(GameObject g,string mesh){
        switch(mesh){
            case "Bench":FitBox(g,new V(0,.665f,.015f),new V(2.8f,1.33f,.79f));break;
            case "Fence":FitBox(g,V.up*.64f,new V(2.18f,1.28f,.2f));break;
            case "Crate":FitBox(g,new V(0,.55f,-.005f),new V(1.16f,1.16f,1.19f));break;
            case "Barrel":
                var old=g.GetComponent<BoxCollider>();
                if(old&&!old.isTrigger){old.enabled=false;Object.Destroy(old);}
                Post(g,0,0,.57f,-.15f,1.4f);break;
            case "Lantern":
                FitBox(g,V.up*1.65f,new V(.2f,2.35f,.2f));
                Post(g,0,0,.32f,-.12f,.8f);break;
            case "Banner":FitBox(g,V.up*2.15f,new V(.28f,4.30f,.28f));break;
            case "Grove0":case "Grove1":case "Grove2":case "Grove3":
                // A round lower trunk follows the random yaw and uniform scale.
                // Leave branches and canopy passable; use the slimmer square at the crown.
                FitBox(g,V.up*3.4f,new V(.42f,2.8f,.42f));
                Post(g,0,0,.49f,-.52f,2.6f);break;
            case "GeneralStore":case "Blacksmith":case "ResidentialHouse":case "NPCHouse":
                House(g,mesh);break;
        }
    }
    static void House(GameObject g,string mesh){
        var existing=g.GetComponents<BoxCollider>();
        BoxCollider wall=null;
        foreach(var box in existing)
            if(!box.isTrigger&&box.size.x>=11.9f&&box.size.z>=8.9f)wall=box;
        Box(g,V.up*2.8f,new V(12.3f,5.6f,9.30f),wall);
        // Closed door, raised stone threshold and window ledges. Do not fill
        // the walkable lane below a shop canopy or the approach to its door.
        Box(g,new V(0,1.93f,-4.76f),new V(2.54f,3.86f,.28f));
        Box(g,new V(0,.16f,-5.06f),new V(3,.32f,1.1f));
        bool retail=mesh=="GeneralStore"||mesh=="Blacksmith";
        for(int k=-1;k<=1;k+=2){
            if(retail){
                Box(g,new V(k*3.76f,1.85f,-4.75f),new V(2.45f,.21f,.35f));
                Box(g,new V(k*5,1.93f,-7.55f),new V(.27f,3.86f,.27f));
            }else Box(g,new V(k*3.76f,2,-4.97f),new V(2.45f,.51f,.75f));
        }
        if(!retail)return;
        // Sizing is local to the source mesh. Reuse original scene overrides.
        void Counter(V center,V size){
            BoxCollider slot=null;
            foreach(var c in existing)
                if(!c.isTrigger&&Mathf.Abs(c.center.x-center.x)<.02f&&Mathf.Abs(c.center.z-center.z)<.3f)slot=c;
            Box(g,center,size,slot);
        }
        if(mesh=="GeneralStore"){
            Counter(new V(-3,.70f,-6.52f),new V(3.6f,1.4f,1.28f));
        }else{
            Counter(new V(3,1.45f,-5.8f),new V(3,2.9f,2.68f));
            Counter(new V(-3,1.2f,-7),new V(1.73f,1.19f,.86f));
            Post(g,-3,-7,.68f,-.23f,1.14f);
            for(int j=0;j<4;j++){
                Post(g,6.7f,-4+j,.46f,-.18f,1+j*.19f);
                Box(g,new V(-4+j*.58f,1.4f,-5.22f),new V(.14f,2.4f,.16f));
            }
        }
    }
}

