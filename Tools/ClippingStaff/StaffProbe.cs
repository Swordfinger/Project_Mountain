using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using System.Linq;

var h=Object.FindAnyObjectByType<DuelHero>();
if(!Application.isPlaying||!h||!h.Hold||!h.OwnsWeapon(1))return "Requires isolated arena and equipped test kit";
var w=h.rules.arms[1];
var model=Object.Instantiate(w);
model.hideFlags=HideFlags.DontSave;
var b=h.staff;var m=h.motor;var body=m.body;
var cam=Camera.main;float zoom=cam.orthographicSize;var camPos=cam.transform.position;
var report=new System.Text.StringBuilder();int pass=0,fail=0;
V X=V.right,U=V.up,Z=V.forward;
void Check(string label,bool ok,string details=""){
    report.AppendLine((ok?"PASS ":"FAIL ")+label+" "+details);
    if(ok)pass++;else fail++;
}
void Warp(CharacterController c,V p){
    c.enabled=false;c.transform.position=p;c.enabled=true;
}
void Place(int i,V p){
    var e=h.enemies[i];Warp(e.GetComponent<CharacterController>(),p);e.hits=0;
}
void Set(float x=-6,float z=0){
    h.act=null;h.v.Reset();h.swap=0;h.ResetFighter();h.Equip(1);
    h.swap=0;h.w=model;
    System.Array.Clear(h.cooldown,0,h.cooldown.Length);
    Warp(body,new V(x,.03f,z));h.aim=X;h.point=h.transform.position+X*10;
    h.shake=h.freeze=0;
    Physics.SyncTransforms();
}
V Actual()=>h.pose.hand.TransformPoint(model.crystalOffset);
string Dump()=>$"origin={b.LastOrigin:F5} target={b.LastTarget:F5} end={b.LastEnd:F5} length={b.Length:F5} hit={b.Victims} blocked={b.Blocked}";
void OnAxis(float distance){
    // Produce exact world distances from the gem, using a virtual pointer
    // projected through the live camera, not an actor-centred distance.
    h.pose.SampleStaff(cam);
    for(int i=0;i<12;i++){
        h.point=Actual()+X*distance-U*h.rules.arcHeight;
        h.pose.SampleStaff(cam);
    }
    var p=cam.WorldToScreenPoint(Actual()+X*distance);
    Check("aim ray "+distance,b.Aim(cam,p)&&V.Distance(b.Target,Actual()+X*distance)<.01f,p.ToString("F2"));
}
try{
    cam.orthographicSize=20;
    cam.transform.position=V.zero-cam.transform.forward*34;
    for(int i=0;i<h.enemies.Length;i++){var e=h.enemies[i];e.ResetTarget();Place(i,new V(-12+3*i,.03f,14));}
    Physics.SyncTransforms();
    for(int i=0;i<8;i++){
        Set(0,0);
        V dir=Quaternion.Euler(0,i*45,0)*X;
        h.aim=dir;h.point=h.transform.position+dir*8;
        int before=h.shots.launched;bool ok=h.Begin(-1);
        h.Advance(h.wind-.001f);
        ok&=h.shots.launched==before;
        if(i%2==1)m.Step(new Vector2(1,.5f),true,false,false,dir,.08f);
        h.Advance(.002f);
        var s=h.shots.pool.FirstOrDefault(v=>v.live);
        Check("bolt "+(i*45)+(i%2==1?" moving":" still"),ok&&s!=null&&V.Distance(s.p,Actual())<.001f&&
            V.Distance(s.p,b.Origin)<.001f&&V.Dot(s.dir,(b.LastTarget-s.p).normalized)>.9999f&&s.tint==model.CrystalColor,Dump());
        h.shots.Advance(.33f);
        Check("no self hit "+i,h.v.hp==100);
    }
    foreach(float scale in new[]{.72f,1f,1.34f}){
        Set();model.staffScale=scale;h.combo=.6f;h.chain=0;int n=h.shots.launched;
        h.Begin(-1);h.Advance(h.wind+.001f);
        bool first=h.shots.launched==n+1&&V.Distance(Actual(),b.LastOrigin)<.001f;
        V old=b.LastOrigin;
        SummitMotion.Move(body,Z*.23f);h.Advance(h.act.delay);
        Check("double bolt scale "+scale,first&&h.shots.launched==n+2&&V.Distance(Actual(),b.LastOrigin)<.001f&&
            V.Distance(old,b.LastOrigin)>.15f&&Abs(V.Distance(h.pose.hand.position,b.Origin)-model.crystalOffset.magnitude*scale)<.001f,Dump());
    }
    model.staffScale=1;model.skills[1].reach=12;
    foreach(float distance in new[]{2f,6,12,18,30}){
        Set();int n=b.Releases;
        bool ok=h.Begin(1);h.Advance(h.wind-.002f);
        Check("wind mana and cooldown "+distance,ok&&b.Releases==n&&h.v.mp==100&&h.cooldown[5]==0);
        OnAxis(distance);h.Advance(.003f);b.Draw(cam);
        float length=Min(distance,12);
        Check("range "+distance,b.Visible&&!b.Blocked&&b.Releases==n+1&&Abs(b.Length-length)<.01f&&
            V.Distance(b.LastEnd,b.LastOrigin+X*length)<.01f&&V.Distance(b.LastOrigin,Actual())<.001f&&
            Abs(h.v.mp-75)<.001f&&Abs(h.cooldown[5]-5)<.001f,Dump());
    }
    Set();model.skills[1].reach=w.skills[1].reach;h.Begin(1);OnAxis(30);h.Advance(h.wind+.001f);
    Check("configured range",Abs(b.Length-16)<.01f,Dump());
    Set();h.Begin(1);OnAxis(12);V o=Actual()-U*h.rules.arcHeight;
    Place(0,o+X*2);Place(1,o+X*4+Z*.82f);Place(2,o+X*6+Z*.84f);
    Place(3,o+X*12.04f);Place(4,o+X*8);Place(5,o-X*3);Place(6,o+X*16.02f);
    Physics.SyncTransforms();
    var extra=h.enemies[0].gameObject.AddComponent<SphereCollider>();extra.center=U;extra.radius=.5f;
    h.Advance(h.wind+.001f);b.Draw(cam);
    var hits=h.enemies.Select(e=>e.hits).ToArray();
    Check("width edge 0.82/0.84; cut at 12; penetrate; secondary collider",hits.SequenceEqual(new[]{1,1,0,0,1,0,0})&&b.Victims==3&&h.v.hp==100&&h.enemies[0].loss==139,string.Join(",",hits)+" "+Dump());
    extra.enabled=false;Object.Destroy(extra);
    var start=b.LastOrigin;var end=b.LastEnd;
    h.point=Z*21;h.aim=Z;SummitMotion.Move(body,Z*.18f);
    h.Advance(.13f);b.Draw(cam);
    Check("lock once, no repeat",b.LastOrigin==start&&b.LastEnd==end&&h.enemies.Select(e=>e.hits).SequenceEqual(hits));
    h.Advance(.4f);b.Draw(cam);
    Check("tail expires",!b.Active&&!b.Visible&&h.enemies.Select(e=>e.hits).SequenceEqual(hits));
    float cooldown=h.cooldown[5];bool swap=h.Equip(2);h.swap=0;swap&=h.Equip(1);h.swap=0;
    Check("swap retains cooldown",swap&&h.cooldown[5]==cooldown&&cooldown>4&&!h.Begin(1)&&!b.Active);
    Set(-1,6);h.aim=-X;h.point=new V(-14,.03f,6);Place(0,new V(-10,.03f,6));Physics.SyncTransforms();
    h.Begin(1);h.Advance(h.wind+.001f);
    float lip=Abs((b.LastEnd-b.LastOrigin).normalized.z)*model.beamWidth*.5f;
    Check("Basalt oblique leading edge",b.Blocked&&Abs(b.LastEnd.x-lip+7.325f)<.01f&&Abs(b.Contact.x+7.325f)<.01f&&h.enemies[0].hits==0,Dump()+" contact="+b.Contact.ToString("F5"));
    Set(-1,6);h.aim=-X;h.point=new V(-14,.03f,6);h.Begin(1);
    for(int i=0;i<8;i++){h.pose.SampleStaff(cam);h.point=b.Origin-X*10-U*h.rules.arcHeight;}
    h.Advance(h.wind+.001f);
    Check("Basalt perpendicular",b.Blocked&&Abs(b.LastEnd.x+7.325f)<.01f&&h.enemies[0].hits==0,Dump());
    Set(-1,6);h.aim=-X;h.point=new V(-14,.03f,6);int walls=h.shots.walls;
    h.Begin(-1);h.Advance(h.wind+.001f);h.shots.Advance(.9f);
    Check("bolt versus wall",h.shots.walls==walls+1&&h.enemies[0].hits==0);
    Set(-6.86f,6);h.aim=-X;h.point=new V(-14,.03f,6);int prior=b.Releases;
    h.Begin(1);h.Advance(h.wind+.001f);
    Check("gem across wall",b.Releases==prior&&!b.Active&&h.v.mp==100&&h.cooldown[5]==0,h.note);
    Set();h.v.mp=24;Check("mana gate",!h.Begin(1)&&h.cooldown[5]==0);
    Set();h.Begin(1);h.Advance(.17f);int begun=b.Releases;h.Receive(h.transform.position+X,8,12,true);h.Advance(.36f);
    Check("interrupt before release",h.act==null&&b.Releases==begun&&h.v.mp==100&&h.cooldown[5]==0&&!b.Visible);
    Set();h.Begin(1);h.Advance(h.wind+.001f);b.Draw(cam);h.Receive(h.transform.position+X,8,12,true);
    Check("interrupt after release",!b.Active&&!b.Visible&&h.act==null&&h.cooldown[5]>0);
    Set();h.Begin(1);h.Advance(h.wind+.001f);b.Draw(cam);h.Receive(h.transform.position+X,999,12,true);
    Check("death hides beam",!b.Active&&!b.Visible&&h.v.hp==0);
    Set();h.point=new V(float.NaN,0,0);Check("NaN rejected",!h.Begin(1));
    Set();h.Begin(1);h.pose.SampleStaff(cam);h.point=b.Origin-U*h.rules.arcHeight;
    Check("zero direction refused",!b.Release(h.act,139)&&h.v.mp==100&&!b.Active);
    Set();Check("outside and HUD",!b.Aim(cam,new Vector2(-1,-1))&&!b.Aim(cam,cam.pixelRect.center+new Vector2(-360,210)*Min(cam.pixelWidth/960f,cam.pixelHeight/540f)));
    Place(0,new V(-1,.03f,2));Physics.SyncTransforms();
    Check("enemy aim",b.Aim(cam,cam.WorldToScreenPoint(h.enemies[0].transform.position+U))&&V.Distance(h.point,h.enemies[0].transform.position)<.001f);
    Set();h.Begin(1);h.Advance(.12f);h.aim=h.locked=Z;h.point=h.transform.position+Z*11;h.Advance(.23f);
    Check("turn in windup",V.Distance(b.LastTarget,h.point+U*h.rules.arcHeight)<.001f&&V.Distance(b.Origin,b.LastOrigin)<.001f,Dump());
    Set();h.Begin(1);OnAxis(30);h.Advance(h.wind+.01f);b.Draw(cam);
    Check("beyond real range",h.enemies[6].hits==0&&b.Length<=w.skills[1].reach+.001f);
    for(int i=0;i<20;i++)b.Draw(cam);
    long bytes=System.GC.GetAllocatedBytesForCurrentThread();
    for(int i=0;i<300;i++)b.Draw(cam);
    long alloc=System.GC.GetAllocatedBytesForCurrentThread()-bytes;
    Check("300 mesh refreshes managed bytes",alloc==0,alloc.ToString());
    int meshes=Resources.FindObjectsOfTypeAll<Mesh>().Length,materials=Resources.FindObjectsOfTypeAll<Material>().Length;
    int colliders=Object.FindObjectsByType<Collider>().Length;
    bool stable=true;
    foreach(var c in new[]{Color.blue,Color.red,Color.magenta,Color.green,Color.yellow,Color.white}){
        model.tint=c;Set();h.Begin(1);h.Advance(h.wind+.01f);b.Draw(cam);
        Check("crystal "+ColorUtility.ToHtmlStringRGB(c),b.Crystal==c&&b.Visible&&w.CrystalColor!=c);
        h.Advance(.6f);stable&=!b.Visible;
    }
    Check("mesh/material/collider count stable",stable&&Resources.FindObjectsOfTypeAll<Mesh>().Length==meshes&&
        Resources.FindObjectsOfTypeAll<Material>().Length==materials&&Object.FindObjectsByType<Collider>().Length==colliders,
        $"mesh={meshes} materials={materials} colliders={colliders}");
}finally{
    cam.orthographicSize=zoom;cam.transform.position=camPos;
    h.w=w;h.act=null;h.ResetFighter();h.staff.Stop();h.shots.Clear();
    foreach(var e in h.enemies){e.ResetTarget();e.hits=0;}
    Object.Destroy(model);
}
return report.ToString()+$"Staff checks {pass} passed, {fail} failed";
