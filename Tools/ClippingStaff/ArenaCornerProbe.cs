using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;
using System.IO;
using System.Text;
using static UnityEngine.Mathf;
var scene=SceneManager.GetActiveScene();
if(!Application.isPlaying||scene.name!="CombatTestArena")return "Play CombatTestArena first";
var hero=UnityEngine.Object.FindAnyObjectByType<DuelHero>();
if(!hero||hero.gameObject.scene!=scene||!hero.motor||!hero.motor.body)return "Missing active arena controller";
Physics.SyncTransforms();
var all=UnityEngine.Object.FindObjectsByType<Collider>();
var path=Path.GetFullPath("Screenshots/ClippingStaff");
Directory.CreateDirectory(path);
path=Path.Combine(path,scene.name+"-corners-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".tsv");
var rows=new StringBuilder();
rows.AppendLine("status\tactor\tobject\tlayer\tobjectCenter\tangle\tmove\tfps\tstart\tstepXYZ\tfinish\tclearance\tpenetration\tflags\tnote");
var temp=new GameObject("Temporary arena motion check");
// HideAndDontSave moves objects to an internal scene, bypassing court rules.
if(temp.scene!=scene)SceneManager.MoveGameObjectToScene(temp,scene);
var body=temp.AddComponent<CharacterController>();
body.enabled=false;
var scratch=new Collider[32];
V up=V.up;
float r=.3f;
int profile=0;
var bumps=new RaycastHit[32];
CollisionFlags Sim(V step){
    if(profile<2)return SummitMotion.Move(body,step);
    // Compare against restricting the capsule to the flat court. Project
    // the proposed displacement onto the tangent, including inside corners.
    int n=Max(1,CeilToInt(step.magnitude/.13f));
    V delta=step/n;
    CollisionFlags flags=0;
    for(int j=0;j<n;j++){
        V at=body.transform.position+body.center;
        V axis=up*(body.height*.5f-r);
        V slide=new V(delta.x,0,delta.z);
        for(int iteration=0;iteration<2;iteration++){
            float len=slide.magnitude;
            if(len<.0001f)break;
            int count=Physics.CapsuleCastNonAlloc(at-axis,at+axis,r,slide/len,bumps,len+.006f,~0,QueryTriggerInteraction.Ignore);
            float first=len+.006f;
            V normal=V.zero;
            for(int t=0;t<count;t++){
                var h=bumps[t];
                if(h.collider==body||h.distance>first||h.normal.y>.99f)continue;
                V plane=new V(h.normal.x,0,h.normal.z).normalized;
                if(V.Dot(plane,slide)>=-.00001f)continue;
                normal=plane;first=h.distance;
            }
            if(normal.sqrMagnitude<.1f)break;
            V allowed=slide/len*Max(0,first-.006f);
            slide=allowed+V.ProjectOnPlane(slide-allowed,normal);
        }
        flags|=SummitMotion.Move(body,slide+up*delta.y);
    }
    return flags;
}
int pass=0,fail=0,skip=0,seen=0,targets=0;
string role="arena";

string P(V p)=>p.ToString("F4");
void Log(string result,Collider c,string move,int fps,int bearing,V start,V delta,V end,float nearest,float penetration,CollisionFlags flags,string note){
    if(result=="PASS")pass++;else if(result=="FAIL")fail++;else if(result=="SKIP")skip++;
    rows.AppendLine($"{result}\t{role}\t{(c?c.name:"-")}\t{(c?c.gameObject.layer:-1)}\t{(c?P(c.bounds.center):"-")}\t{bearing}\t{move}\t{fps}\t{P(start)}\t{P(delta)}\t{P(end)}\t{nearest:F5}\t{penetration:F5}\t{flags}\t{note}");
}
void Info(Collider c,string result,string note)=>Log(result,c,"profile",0,0,V.zero,V.zero,V.zero,0,0,0,note);
var source=hero.motor.body;
void Copy(CharacterController src,string kind){
    body.enabled=false;role=kind;
    temp.layer=src.gameObject.layer;
    body.height=src.height;body.radius=r=src.radius;body.center=src.center;
    body.stepOffset=src.stepOffset;body.slopeLimit=src.slopeLimit;
    body.skinWidth=src.skinWidth;body.minMoveDistance=src.minMoveDistance;body.detectCollisions=true;
    Info(src,Physics.GetIgnoreLayerCollision(temp.layer,SummitMotion.Solid)?"FAIL":"INFO",$"r={r} h={body.height} skin={body.skinWidth} step={body.stepOffset} layer={temp.layer}");
}
string Place(V start){
    body.enabled=false;
    V axis=up*(body.height*.5f-r);
    int n=Physics.OverlapCapsuleNonAlloc(start+body.center+axis,start+body.center-axis,r-.015f,scratch,~0,QueryTriggerInteraction.Ignore);
    for(int i=0;i<n;i++){
        var c=scratch[i];
        if(!c||c==body||c.name=="Grout")continue;
        return "occupied by "+c.name+" at "+P(c.bounds.center);
    }
    temp.transform.position=start;
    body.enabled=true;
    SummitMotion.Move(body,-up*.12f);
    return null;
}
var arms=hero.rules.arms;
var draw=arms[3].skills[0];
var back=arms[2].skills[1];
float push=0;
foreach(var w in arms)foreach(var s in w.skills)push=Max(push,8*s.knock);
var actions=new[]{"sprint","dash","draw","knifeBack","knockback","charge","wallSlide","hitch"};
var lengths=new[]{1.72f,arms[2].roll,Abs(draw.step),Abs(back.step),push,2.5f,1.75f,4.5f};
var times=new[]{1.72f/hero.motor.run,hero.motor.duration,draw.live,back.live,.45f,.13f,.35f,0f};
var rates=new[]{30,60,120};
void Hit(Collider c,V face,V normal,int angle,int fps,int k,string occupied){
    float len=lengths[k],duration=times[k],dt=1f/fps;
    int frames=k==7?1:Max(1,CeilToInt(duration*fps));
    V start=face+normal*(r+.42f);start.y=.05f;
    string why=occupied??Place(start);
    V step=-normal*(k==4?len*dt:k==7?len:len*Min(1,dt/duration));
    if(why!=null){
        Log("SKIP",c,actions[k],fps,angle,start,step,start,0,0,0,why);return;
    }
    start=temp.transform.position;
    V closest=start,record=step;
    CollisionFlags flags=0;
    float min=100,deep=0,hi=start.y,lo=start.y;
    bool through=false;
    for(int i=0;i<frames;i++){
        float d=k==4?len*Exp(-8*i*dt)*dt:k==7?len:len*(Min(1,(i+1)*dt/duration)-Min(1,i*dt/duration));
        step=-normal*d;
        if(k==0||k==1||k==6)step-=up*2*dt;
        if(k==6&&i>frames/2)step+=V.Cross(normal,up)*3*dt;
        flags|=Sim(step);
        V p=temp.transform.position;
        hi=Max(hi,p.y);lo=Min(lo,p.y);
        V sample=p+up*Clamp(c.bounds.center.y-p.y,r,body.height-r);
        float clearance=V.Distance(sample,c.ClosestPoint(sample));
        if(clearance<min){min=clearance;closest=p;record=step;}
        deep=Max(deep,r-clearance);
        // If an actor crosses the near plane and stays inside the tested lane,
        // a large single-frame delta may have tunneled completely past the target.
        if(V.Dot(p-face,normal)<-.06f&&Abs(V.Dot(p-face,V.Cross(normal,up)))<.15f){
            through=true;closest=p;record=step;break;
        }
    }
    var end=temp.transform.position;
    bool broken=through||deep>body.skinWidth+.036f||hi>.25f||lo<-.24f;
    string result=broken?"FAIL":min<=r+.075f?"PASS":"SKIP";
    string note=broken?$"closest={P(closest)} crossed={through} y={lo:F3}..{hi:F3}":result=="SKIP"?"obstructed before target":$"y={lo:F3}..{hi:F3}";
    Log(result,c,actions[k],fps,angle,start,record,end,min,deep,flags,note);
}

try{
    var msg=new StringBuilder();
    var lights=UnityEngine.Object.FindObjectsByType<Light>();
    foreach(var light in lights){
        if(light.name!="Lantern"||!light.transform.parent||!light.transform.parent.name.StartsWith("Moon Court •"))continue;
        var p=light.transform.position;
        var blockers=Physics.OverlapSphere(new V(p.x,.9f,p.z),.05f,1<<SummitMotion.Solid,QueryTriggerInteraction.Ignore);
        bool valid=false;
        foreach(var blocker in blockers)if(blocker.name=="Lantern"&&blocker is BoxCollider&&blocker.bounds.Contains(p)){
            valid=true;Info(blocker,"PASS","lamp proxy "+P(p));seen++;break;
        }
        if(!valid)Info(null,"FAIL","missing proxy at "+P(p));
    }
    if(seen!=4)Info(null,"FAIL","expected four lamp proxies");
    var socket=hero.pose.tip;
    if(hero.w&&hero.arm==1&&socket){
        V target=hero.pose.hand.TransformPoint(hero.w.crystalOffset);
        Info(null,V.Distance(target,socket.position)<.004f?"PASS":"FAIL","staff expected="+P(target)+" socket="+P(socket.position));
    }else Info(null,"SKIP","staff not currently wielded; use cast test for active socket and emission");
    var boss=hero.enemies[5].GetComponent<CharacterController>();
    foreach(var c in all)if(c is CharacterController cc&&cc.gameObject.layer==2)Info(cc,"INFO","Walker position "+P(cc.transform.position));
    for(profile=0;profile<3;profile++){
        int p0=pass,f0=fail,s0=skip;
        Copy(boss,new[]{"live","step26","step0+sweep"}[profile]);
        if(profile>0)body.stepOffset=profile==1?.26f:0;
        foreach(var c in all){
            if(!c||!c.enabled||c.isTrigger||c.name!="crate_apples"&&c.name!="street_lamp")continue;
            targets++;
            V center=c.bounds.center,h=c.bounds.extents;
            foreach(int angle in (c.name=="crate_apples"?new[]{45,135}:new[]{180})){
                V normal=Quaternion.AngleAxis(angle,up)*V.forward,tangent=V.Cross(normal,up);
                V face=c is BoxCollider?center+new V(Sign(normal.x)*h.x,0,Sign(normal.z)*h.z):center+normal*h.x;
                foreach(float shift in new[]{0f,-.12f,.12f}){
                    foreach(int fps in rates)for(int k=0;k<actions.Length;k++){
                        if(k==7&&fps!=30)continue;
                        Hit(c,face+tangent*shift,normal,angle,fps,k,null);
                    }
                }
            }
        }
        msg.Append($"{role} PASS={pass-p0} FAIL={fail-f0} SKIP={skip-s0} | ");
    }
    if(targets<6)Info(null,"FAIL","missing one or more corner targets");
    return msg.ToString()+"lamps="+seen+" "+path;
}finally{
    body.enabled=false;
    UnityEngine.Object.Destroy(temp);
    File.WriteAllText(path,rows.ToString());
}
