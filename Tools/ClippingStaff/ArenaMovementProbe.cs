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
path=Path.Combine(path,scene.name+"-motion-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".tsv");
var rows=new StringBuilder();
rows.AppendLine("status\tactor\tobject\tlayer\tobjectCenter\tangle\tmove\tfps\tstart\tstepXYZ\tfinish\tclearance\tpenetration\tflags\tnote");
var temp=new GameObject("Temporary arena motion check");
// HideAndDontSave moves objects to an internal scene, bypassing court rules.
if(temp.scene!=scene)SceneManager.MoveGameObjectToScene(temp,scene);
var body=temp.AddComponent<CharacterController>();
body.enabled=false;
var scratch=new Collider[32];
int pass=0,fail=0,skip=0,seen=0,targets=0;
string role="arena";
V up=V.up;
float r=.3f;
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
        flags|=SummitMotion.Move(body,step);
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
    string note=broken?$"closest={P(closest)} crossed={through} y={lo:F3}..{hi:F3}":result=="SKIP"?"obstructed before target":"";
    Log(result,c,actions[k],fps,angle,start,record,end,min,deep,flags,note);
}
void Test(Collider c){
    V center=c.bounds.center,h=c.bounds.extents;
    bool boundary=h.x>10||h.z>10;
    for(int i=0;i<8;i++){
        V normal=Quaternion.AngleAxis(i*45,up)*V.forward;
        if(boundary&&V.Dot(normal,center.normalized)>-.98f)continue;
        V face;
        if(c is BoxCollider)face=center+new V(Abs(normal.x)<.1f?0:Sign(normal.x)*h.x,0,Abs(normal.z)<.1f?0:Sign(normal.z)*h.z);
        else face=center+normal*h.x;
        V s=face+normal*(r+.42f);s.y=.05f;
        var why=Place(s);
        foreach(int fps in rates)for(int k=0;k<actions.Length;k++){
            if(k==7&&fps!=30)continue;
            Hit(c,face,normal,i*45,fps,k,why);
        }
    }
}
void Corner(int sx,int sz,int fps){
    V goal=new V(19.5f*sx,0,17.5f*sz);
    V dir=new V(sx,0,sz).normalized;
    V p=goal-dir*3+up*.05f,delta=(dir*22-2*up)/fps;
    var why=Place(p);
    if(why!=null){Log("SKIP",null,"corner",fps,0,p,delta,p,0,0,0,why);return;}
    CollisionFlags flags=0;
    for(int i=0;i<CeilToInt(fps*.33f);i++)flags|=SummitMotion.Move(body,delta);
    V end=temp.transform.position;
    float dist=Min(19.5f-Abs(end.x),17.5f-Abs(end.z));
    string result=dist<r-body.skinWidth-.035f||end.y<-.24f?"FAIL":V.Distance(end,goal)<r*1.5f+.1f?"PASS":"SKIP";
    Log(result,null,"corner",fps,0,p,delta,end,dist,Max(0,r-dist),flags,"target="+P(goal));
}
try{
    var names=new[]{"stall","cart","crates","sacks","sapling","tree_pink","rock_a","pot_flowers","crate_apples","barrel","street_lamp","rest base","display base","Lantern","Basalt"};
    var counts=new int[names.Length];
    var selected=new System.Collections.Generic.List<Collider>();
    CharacterController walker=null,pet=null;
    int triggers=0;
    foreach(var c in all){
        if(!c||!c.enabled||c.gameObject.scene!=scene)continue;
        seen++;
        if(c.isTrigger){triggers++;continue;}
        if(c is CharacterController cc){
            if(c.gameObject.layer==2){if(cc.height<1)pet=cc;else walker=cc;}
            continue;
        }
        int idx=System.Array.IndexOf(names,c.name);
        if(idx<0||c.bounds.min.y>1.2f)continue;
        counts[idx]++;targets++;
        Info(c,c.gameObject.layer!=SummitMotion.Solid?"WARN":"INFO",c.GetType().Name+" size="+P(c.bounds.size));
        selected.Add(c);
    }
    for(int i=0;i<names.Length;i++)if(counts[i]==0)Info(null,"FAIL","missing: "+names[i]);
    Info(null,"INFO","active triggers="+triggers+" dash="+lengths[1]+" draw="+lengths[2]+" back="+lengths[3]+" knock="+push);
    for(int a=0;a<5;a++){
        var src=a==0?source:a==1?hero.enemies[2].GetComponent<CharacterController>():a==2?hero.enemies[5].GetComponent<CharacterController>():a==3?walker:pet;
        if(!src){Info(null,"FAIL","missing controller profile "+a);continue;}
        Copy(src,new[]{"hero","swordsman","boss","local","pet"}[a]);
        foreach(var c in selected){
            if(a>=3&&c.name!="Basalt"&&c.name!="stall"&&c.name!="barrel"&&c.name!="display base")continue;
            Test(c);
        }
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})foreach(int rate in rates)Corner(sx,sz,rate);
    }
}finally{
    body.enabled=false;
    UnityEngine.Object.Destroy(temp);
    File.WriteAllText(path,rows.ToString());
}
return scene.name+" activeColliders="+seen+" targets="+targets+" PASS="+pass+" FAIL="+fail+" SKIP="+skip+" "+path;
