using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;
using System.IO;
using System.Text;
using static UnityEngine.Mathf;
var scene=SceneManager.GetActiveScene();
var village=GameObject.Find("Village_Prototype_01");
if(!Application.isPlaying||!village||village.scene!=scene)return "Play a village first";
var src=village.GetComponentInChildren<CharacterController>();
if(!src)return "Missing active village controller";
var all=village.GetComponentsInChildren<Collider>();
var tmp=new GameObject("Temporary village motion check"){hideFlags=HideFlags.HideAndDontSave,layer=src.gameObject.layer};
var body=tmp.AddComponent<CharacterController>();
body.enabled=false;body.height=src.height;body.radius=src.radius;body.center=src.center;
body.slopeLimit=src.slopeLimit;body.stepOffset=src.stepOffset;body.skinWidth=src.skinWidth;
body.minMoveDistance=src.minMoveDistance;body.detectCollisions=true;
var rows=new StringBuilder();
rows.AppendLine("status\tobject\tcollider\tfps\tmove\tangle\tstart\tstepXYZ\tfinish\tminClearance\tmaxPenetration\tflags\tnote");
var path=Path.GetFullPath("Screenshots/ClippingStaff");
Directory.CreateDirectory(path);
path=Path.Combine(path,scene.path.Split('/')[^2]+"-"+scene.name+"-physics-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".tsv");
int pass=0,fail=0,skip=0;
float r=body.radius,skin=body.skinWidth;
V U=V.up;
float Deep=skin+.026f;
var scratch=new Collider[32];
var hits=new RaycastHit[48];
var rates=new[]{30,60,120};
var speeds=new[]{3f,5.5f,10f,16f,22f,6f};
var actions=new[]{"walk","run","dash","skillStep","knockback","slide"};
string Point(V p)=>p.ToString("F4");
string Who(Collider c)=>c?c.transform.parent?.name+"/"+c.name:"-";
void Log(string state,string label,Collider c,int rate,string action,int bearing,V start,V step,V end,float clearance,float penetration,CollisionFlags flags,string note){
    if(state=="PASS")pass++;else if(state=="SKIP")skip++;else fail++;
    rows.AppendLine($"{state}\t{label}\t{Who(c)}\t{rate}\t{action}\t{bearing}\t{Point(start)}\t{Point(step)}\t{Point(end)}\t{clearance:F5}\t{penetration:F5}\t{flags}\t{note}");
}
float Ground(V pos){
    int n=Physics.RaycastNonAlloc(new Ray(new V(pos.x,10,pos.z),-U),hits,18,~0,QueryTriggerInteraction.Ignore);
    float height=-50;
    for(int i=0;i<n;i++){
        var h=hits[i];var c=h.collider;string k=c.name;
        if(k=="Terrain"||k=="Path"||k=="Paving"||k=="Spawn plinth"||k=="WoodenBridge"&&c.bounds.max.y<.3f)
            height=Max(height,h.point.y);
    }
    return height;
}
string Place(V pos){
    body.enabled=false;
    float y=Ground(pos);
    if(y< -4)return "no terrain below approach";
    pos.y=y+.025f;
    int count=Physics.OverlapCapsuleNonAlloc(pos+U*(r+.042f),pos+U*(body.height-r),r-.022f,scratch,~0,QueryTriggerInteraction.Ignore);
    for(int i=0;i<count;i++){
        var o=scratch[i];if(!o||o==body||o.name=="Terrain"||o.bounds.max.y<y+.13f)continue;
        return "occupied by "+Who(o);
    }
    tmp.transform.position=pos;body.enabled=true;
    SummitMotion.Move(body,-U*.12f);
    return null;
}
void Approach(string label,Collider c,int bearing,V face,V normal,int rate,int action){
    V start=face+normal*(r+.58f);
    string reason=Place(start);
    if(reason!=null){start=face+normal*(r+.07f);reason=Place(start);}
    float speed=speeds[action];
    V delta=(-normal*speed-U*2.5f)/rate;
    if(reason!=null){
        Log("SKIP",label,c,rate,actions[action],bearing,start,delta,start,0,0,0,reason);return;
    }
    start=tmp.transform.position;
    int n=CeilToInt(rate*1.52f/speed);
    int extra=action==5?CeilToInt(rate*.25f):0;
    float clearance=100,deep=0,highest=start.y;
    V at=start,badDelta=delta;
    CollisionFlags flags=0;
    for(int i=0;i<n+extra;i++){
        var step=i<n?delta:(V.Cross(U,normal)*3-normal-U*2.5f)/rate;
        flags|=SummitMotion.Move(body,step);
        V now=tmp.transform.position;highest=Max(highest,now.y);
        V p=new V(now.x,face.y,now.z);
        float dist=(p-c.ClosestPoint(p)).magnitude;
        if(dist<clearance){clearance=dist;at=now;badDelta=step;}
        deep=Max(deep,r-dist);
    }
    V end=tmp.transform.position;
    string result=deep>Deep||end.y<-.55f||label=="Pet"&&highest>.35f?"FAIL":clearance<=r+.072f?"PASS":"SKIP";
    string note=result=="FAIL"?"closest="+Point(at):result=="SKIP"?"target not reached, adjacent contact possible":"";
    Log(result,label,c,rate,actions[action],bearing,start,badDelta,end,clearance,deep,flags,note);
}
Collider Locate(string name,float x,float z,float tolerance,float width=0){
    Collider best=null;float closest=tolerance*tolerance;
    foreach(var c in all){
        if(!c||!c.enabled||c.isTrigger||c.name!=name)continue;
        V p=c.bounds.center;float d=(p.x-x)*(p.x-x)+(p.z-z)*(p.z-z);
        if(d>closest||width>0&&Abs(width-c.bounds.size.x)>.08f)continue;
        closest=d;best=c;
    }
    return best;
}
void Check(string label,Collider c,int slices=8,int mask=-1){
    if(!c){Log("FAIL",label,c,0,"missing",0,V.zero,V.zero,V.zero,0,0,0,"missing target");return;}
    for(int i=0;i<slices;i++){
        if(mask!=-1&&(mask&(1<<i))==0)continue;
        V normal=Quaternion.AngleAxis(360f*i/slices,U)*V.forward;
        V center=c.bounds.center;
        center.y=Clamp(.5f,c.bounds.min.y+.04f,c.bounds.max.y-.04f);
        V face;
        // For box diagonals go directly to the physical corner, instead of
        // simply approaching another point on a long wall.
        if(c is CharacterController actor){
            // A CharacterController can briefly have no raycast shape after
            // spawning. Use its own capsule axis and radius for approach points.
            center=actor.transform.TransformPoint(actor.center);
            face=center+normal*actor.radius;
        }else if(c is BoxCollider box&&slices==8){
            V span=V.Scale(box.size,box.transform.lossyScale)*.5f;
            V pick=new V(Abs(normal.x)<.1f?0:Sign(normal.x)*span.x,0,Abs(normal.z)<.1f?0:Sign(normal.z)*span.z);
            normal=c.transform.TransformDirection(normal);
            face=center+c.transform.TransformDirection(pick);
        }else{
            if(c is CapsuleCollider tube)center.y=c.bounds.center.y;
            if(!c.Raycast(new Ray(center+normal*7,-normal),out var h,9)){
                Log("FAIL",label,c,0,"ray miss",i,center,-normal,center,0,0,0,"missing surface");continue;
            }
            face=h.point;
        }
        foreach(int fps in rates)for(int k=0;k<speeds.Length;k++)
            Approach(label,c,RoundToInt(i*360f/slices),face,normal,fps,k);
    }
}
void Orbit(Collider pool,int fps,int direction){
    V start=V.back*(3.025f+r+.05f);
    var why=Place(start);
    if(why!=null){Log("FAIL","Fountain360",pool,fps,"orbit",direction,start,V.zero,start,0,0,0,why);return;}
    float angle=0,lo=100,hi=0;
    V minAt=start,step=V.zero,worst=V.zero;
    CollisionFlags flags=0;
    for(int i=0;i<fps*7&&angle<360;i++){
        V prev=tmp.transform.position;prev.y=0;
        step=(V.Cross(U,prev.normalized)*(direction*4.5f)-prev.normalized*1.65f-U*2.5f)/fps;
        flags|=SummitMotion.Move(body,step);
        V now=tmp.transform.position;now.y=0;
        angle+=direction*V.SignedAngle(prev,now,U);
        if(now.magnitude<lo){lo=now.magnitude;minAt=now;worst=step;}
        hi=Max(hi,now.magnitude);
    }
    bool good=angle>=360&&lo>=3.021f+r-Deep&&hi<3.025f+r+.20f;
    Log(good?"PASS":"FAIL","Fountain360",pool,fps,"orbit",direction,start,worst,tmp.transform.position,lo,Max(0,3.021f+r-lo),flags,$"angle={angle:F2} radius={lo:F4}..{hi:F4} minimumAt={Point(minAt)}");
}
// Keep actors in place. Select a clear lane on each side of the spawn
// disk before moving; testing the cat itself is a separate eight-way probe.
var occupants=Object.FindObjectsByType<CharacterController>();
float SpawnLane(float sign){
    foreach(float d in new[]{.71f,1.1f,1.50f,1.74f}){
        bool free=true;
        foreach(var actor in occupants){
            if(actor==body)continue;
            V p=actor.transform.position;
            if(Abs(p.z+42)<3+r+actor.radius&&Abs(p.x-sign*d)<r+actor.radius+.08f){free=false;break;}
        }
        if(free)return d*sign;
    }
    return 0;
}
void Crossing(float x,int fps,int dir,bool plinth=false){
    float span=plinth?3f:8f;
    string target=plinth?"Spawn path":"Bridge";
    V start=new V(x,0,(plinth?-42f:28f)-span*dir);
    var why=Place(start);V step=new V(0,-3,6*dir)/fps;
    if(why!=null){Log("FAIL",target,null,fps,"cross",dir,start,step,start,0,0,0,why);return;}
    float low=100,high=-100,maxJump=0;
    CollisionFlags flags=0;
    for(int i=0;i<CeilToInt(2*span*fps/6f);i++){
        var prev=tmp.transform.position;
        flags|=SummitMotion.Move(body,step);
        float y=tmp.transform.position.y;
        low=Min(low,y);high=Max(high,y);maxJump=Max(maxJump,Abs(y-prev.y));
    }
    V end=tmp.transform.position;
    bool valid=dir*(end.z-start.z)>span*2-.5f&&low>-.2f&&high<.35f&&maxJump<.25f&&high>.084f;
    Log(valid?"PASS":"FAIL",target,null,fps,"cross",dir,start,step,end,low,0,flags,$"y={low:F3}..{high:F3} jump={maxJump:F4}");
}
try{
    Physics.SyncTransforms();
    var pool=Locate("Pool rim",0,0,.01f);
    Check("Fountain",pool,16);
    if(pool)foreach(int fps in rates)foreach(int dir in new[]{1,-1})Orbit(pool,fps,dir);
    Check("House",Locate("ResidentialHouse",-27,13,.1f,12.3f));
    Check("Trunk",Locate("Grove0",12,15,.12f));
    Check("Bench",Locate("Bench",6.364f,-6.364f,.12f));
    Check("Lantern",Locate("Lantern",4.564f,-8.446f,.1f,.64f));
    Check("Flowers",Locate("VillagePlaza",8.238f,8.238f,.04f,2));
    Check("Crate",Locate("Crate",-21,7,.01f));
    Check("Fence",Locate("Fence",-34,11,.1f));
    bool first=scene.path.Contains("/Village_01/");
    Check("Fence end A",first?Locate("Fence",-34,-20,.1f):Locate("Fence",-32.9f,-25.3f,.1f));
    Check("Fence end B",first?Locate("Fence",-34,-12,.1f):Locate("Fence",-28.9f,-25.3f,.1f));
    Check("Smithy",Locate("Blacksmith",27,-16,.1f,12.30f));
    Check("Store",Locate("GeneralStore",27,13,.1f,12.30f));
    Check("NPC house",Locate("NPCHouse",-27,-16,.1f,12.30f));
    Check("Barrel",Locate("Barrel",20.2f,first?7:9.5f,.15f));
    Check("Flag",Locate("Banner",2.9f,-42,.1f));
    var cave=village.transform.Find("Landmarks/HiddenCave");
    // The two cave meshes have different back planes. Verify the box against
    // the visible face at three heights before using its distance as the oracle.
    var back=System.Array.Find(cave.GetComponents<BoxCollider>(),b=>b.size.x>4&&b.center.z>4);
    float stop=back.center.z-back.size.z*.5f;
    var rock=cave.GetComponent<MeshCollider>();
    foreach(float y in new[]{.5f,.9f,1.5f}){
        var start=cave.TransformPoint(U*y);
        bool hit=rock.Raycast(new Ray(start,cave.forward),out var contact,10);
        Log(hit&&stop<=contact.distance+.005f&&contact.distance-stop<.06f?"PASS":"FAIL","Cave mesh",back,0,"probe",0,start,cave.forward,contact.point,contact.distance-stop,0,0,$"mesh={contact.distance:F4} wall={stop:F4}");
    }
    foreach(int hz in rates)foreach(int k in new[]{0,2,3,4}){
        var entrance=cave.TransformPoint(new V(0,0,-2.5f));var occupied=Place(entrance);
        if(occupied!=null){ Log("SKIP","Cave",null,hz,actions[k],0,entrance,V.zero,entrance,0,0,0,occupied);continue; }
        var d=(cave.forward*speeds[k]-U*3)/hz;
        CollisionFlags flags=0;
        for(int q=0;q<CeilToInt(9*hz/speeds[k]);q++)flags|=SummitMotion.Move(body,d);
        var local=cave.InverseTransformPoint(tmp.transform.position);
        var status=local.z>=stop-r-.12f&&local.z<=stop-r+Deep&&Abs(local.x)<.4f&&Abs(local.y)<.25f?"PASS":"FAIL";
        Log(status,"Cave",null,hz,actions[k],0,entrance,d,tmp.transform.position,stop-local.z,Max(0,local.z+r-stop),flags,"local="+Point(local));
    }
    if(scene.name=="Village_Wayfarer"){
        var cat=System.Array.Find(UnityEngine.Object.FindObjectsByType<CharacterController>(),c=>c is CharacterController && c.name.Contains("花猫"));
        Check("Pet",cat);
        Check("CacheA",Locate("Bronze Cache",3.96f,-37,.04f));
        Check("CacheB",Locate("Violet Cache",-3.88f,-32,.04f));
    }
    foreach(int k in new[]{1,-1}){
        var water=Locate("River",k*3.5f,28,1.5f,1.02f);
        if(water)foreach(int side in new[]{1,-1}){
            V p=new V(k*3.76f,.38f,water.bounds.center.z+side*water.bounds.extents.z);
            foreach(int fps in rates)for(int move=0;move<speeds.Length;move++)
                Approach("Bank",water,side>0?0:180,p,V.forward*side,fps,move);
        }else Log("FAIL","Bank",null,0,"missing",0,V.zero,V.zero,V.zero,0,0,0,"missing target");
        Check("Boundary X",Locate("Boundaries",49.8f*k,0,.05f),8,1<<(k>0?6:2));
        Check("Boundary Z",Locate("Boundaries",0,49.8f*k,.05f),8,1<<(k>0?4:0));
        // At a bare span between bridge posts.
        var rail=Locate("WoodenBridge",2.96f*k,28,.05f,.22f);
        if(rail)foreach(int fps in rates)for(int move=0;move<speeds.Length;move++)
            Approach("Bridge rail",rail,k>0?270:90,new V(k*2.85f,.55f,26.5f),V.left*k,fps,move);
        else Log("FAIL","Bridge rail",null,0,"missing",0,V.zero,V.zero,V.zero,0,0,0,"missing target");
        foreach(int fps in rates)foreach(float x in new[]{0f,-2.12f,2.12f})Crossing(x,fps,k);
        foreach(float side in new[]{-1f,1f}){
            float lane=SpawnLane(side);
            if(lane==0)Log("SKIP","Spawn path",null,0,"cross",k,V.zero,V.zero,V.zero,0,0,0,"no open lane");
            else foreach(int fps in rates)Crossing(lane,fps,k,true);
        }
    }
    string check=Place(new V(0,0,-42));
    // The real player may still be standing at the spawn. Never move them for the check.
    var spawn=Locate("Spawn plinth",0,-42,.05f);
    if(spawn){
        var solid=new Ray(new V(0,1,-42),-U);bool ok=spawn.Raycast(solid,out var h,1.2f)&&Abs(h.point.y-.115f)<.015f;
        Log(ok?"PASS":"FAIL","Spawn",spawn,0,"support",0,solid.origin,solid.direction,h.point,0,0,0,check??"clear");
    }else Log("FAIL","Spawn",null,0,"missing",0,V.zero,V.zero,V.zero,0,0,0,"missing target");
}finally{
    body.enabled=false;UnityEngine.Object.Destroy(tmp);
    File.WriteAllText(path,rows.ToString());
}
return scene.name+" controller="+src.name+" R="+r+" skin="+skin+" PASS="+pass+" FAIL="+fail+" SKIP="+skip+" "+path;
