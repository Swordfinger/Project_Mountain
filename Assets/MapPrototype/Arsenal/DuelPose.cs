using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
[DefaultExecutionOrder(220)]
public class DuelPose:MonoBehaviour {
 public DuelHero h;
 public float Charge01=>h.arm==1&&h.act!=null&&h.emitted==0?Clamp01(h.age/Max(h.wind,.001f)):0;
 public Transform hand,off,tip,back,sheath,anchor;
 public Transform CrystalEmissionPoint=>tip;
 // Manual fixed-timestep tests and normal LateUpdate share the same pose solver.
 public void SampleStaff(Camera cam){
    int heading=(RoundToInt(V.SignedAngle(V.ProjectOnPlane(cam.transform.forward,V.up),h.locked,V.up)/45)+8)%8;
    var socket=h.cast.Pose(h.look.body,0,heading,8,2);
    staffFeet=transform.position;
    h.look.FitGround();
    h.look.body.transform.rotation=cam.transform.rotation;
    V grip=h.look.body.transform.TransformPoint(socket);
    Present(cam,grip,cam.transform.rotation,1);
 }
 void Present(Camera cam,V wrist,Quaternion rest,float prep){
    var staff=h.staff;
    V target=staff.Active?staff.LastTarget+(transform.position-staffFeet):
        h.act!=null&&h.act.kind==ArtKind.Beam?staff.Target:h.goal+V.up*h.rules.arcHeight;
    StaffCast.Present(hand,wrist,rest,tip,h.w,cam.transform,target,transform.position.y+h.rules.arcHeight,
        prep,h.w.staffScale*Clamp01(1-h.swap/Min(h.rules.swap,.13f)));
 }
 V staffFeet;
 SpriteRenderer blade,glow,spare,bubble,halo,grip,other,line;
 SpriteRenderer barrier,charge,edge;
 public ArenaFoe SightTarget {get;private set;}
 public V SightEnd {get;private set;}
 public bool SightBlocked {get;private set;}
 public bool SightWeak=>SightTarget&&SightTarget.VisibleVital&&SightTarget.Aligned;
 int prev=-1;
 float draw,brace,ghostClock,downTime;
 bool wasShield;
 // Summit tracks 0 through 8 are common locomotion, hurt, guard, basic attacks and casting.
 int StrikePose(Strike a){
    if(h.arm==0){
        if(h.chain==1&&a.kind==ArtKind.Cut)return 16;
        return a.kind==ArtKind.Cut||a.kind==ArtKind.Spin?13:7;
    }
    if(h.arm==1)return 8;
    if(h.arm==2){
        if(h.stabbing)return 11;
        if(a.count>1&&a.kind!=ArtKind.Fan)return (Mathf.Max(0,h.emitted-1)%2)==0?9:10;
        return h.chain==1&&a.kind==ArtKind.Knife?10:9;
    }
    if(a.kind==ArtKind.Draw)return 12;
    return (a.kind==ArtKind.Cross&&h.emitted>=2||h.chain==1&&a.kind==ArtKind.Cut)?16:6;
 }
 public void Ghost(){h.fx.Emit(h.look.body.sprite,h.look.transform.position,V.zero,h.look.body.flipX?-1:1,1,new Color(.55f,.66f,1,.52f),.29f);}
 void Start(){
    var f=h.fx;var r=h.rules;
    tip.name="CrystalEmissionPoint";
    blade=f.Make("Held",null,hand);spare=f.Make("Scabbard",null,sheath);
    glow=f.Make("Heart",r.orb,tip);bubble=f.Make("Hex shield",r.hex,anchor);halo=f.Make("Mana rim",r.ring,anchor);
    line=f.Make("Aim",r.trail,anchor);grip=f.Make("Grip",r.glove,hand);other=f.Make("Glove",r.glove,off);
    grip.sortingOrder=other.sortingOrder=4;
    var depth=SummitDepth.For(this);
    depth.Link(blade,transform,true);depth.Link(grip,transform);depth.Link(other,transform);depth.Link(spare,transform);
 }
 void LateUpdate(){
    var m=h.motor;var r=h.rules;var a=h.act;var f=h.fx;var l=h.look;var v=h.v;
    var cam=Camera.main;V p=transform.position;V d=a!=null?h.locked:h.aim;
    if(h.shake>0&&Time.deltaTime>0){h.shake-=Time.deltaTime;cam.transform.position+=cam.transform.right*Sin(Time.time*123)*r.shake*h.impulse*Clamp01(h.shake*6);}
    bool tail=h.staff.Active;
    bool due=!h.Hold&&h.arm==1&&a!=null&&h.emitted<a.count&&h.age>=h.wind+a.delay*h.emitted;
    if(due&&a.kind==ArtKind.Beam){
        var mouse=UnityEngine.InputSystem.Mouse.current;
        if(mouse==null||!h.staff.Aim(cam,mouse.position.ReadValue())){
            h.act=null;h.Tell("请重新瞄准");return;
        }
    }
    if(tail)d=h.locked;
    int id=h.arm;float side=V.Dot(cam.transform.right,d)>=0?1:-1;
    bool armed=h.w&&v.hp>0;bool busy=a!=null;
    if(prev!=id){prev=id;blade.sprite=armed?h.cast.Weapon(id):null;draw=0;}
    if(h.swap>0&&!armed&&ghostClock<=0){Ghost();ghostClock=.048f;}
    int dir=(RoundToInt(V.SignedAngle(V.ProjectOnPlane(cam.transform.forward,V.up),d,V.up)/45)+8)%8;
    bool rolling=m.state==ValeMotor.Mode.Dodge;
    bool hurt=v.broken||v.hp<=0||v.lockTime>0;
    downTime=v.hp<=0?downTime+Time.deltaTime:0;
    int mode=v.hp<=0?15:hurt?4:rolling?3:v.guard?(id==3?14:5):busy?StrikePose(a):Min((int)m.state,2);
    int heading=rolling||(!busy&&!v.guard&&m.Velocity.sqrMagnitude>.01f)?l.direction:dir;
    int frame=mode==0?SummitCast.Blink(Time.time):mode==3?RoundToInt(7*m.Dodge01):
        mode==15?Min(7,(int)(downTime*16)):mode==4?RoundToInt(Clamp01(1-v.lockTime/(v.broken?r.shatter:r.hit))*7):
        mode==14?v.deflected?5:Min(3,(int)(v.blockAge*30)):mode==5?v.recoil>0?5:2:l.frame;
    if(v.precision&&!hurt){
        // Use the same planted foot and extended wrist as the release frame.
        mode=9;frame=3;
    }
    if(busy&&!hurt){
        float t=h.age;
        float step=t<h.wind?2*Clamp01(t/h.wind):t<h.wind+a.live?
            2+3*Clamp01((t-h.wind)/a.live):5+2*Clamp01((t-h.wind-a.live)/h.Recovery(a));
        if(id==2&&a.count>1&&a.delay>0&&!h.stabbing&&h.emitted>0&&t<h.wind+a.live){
            float beatTime=t-h.wind-(h.emitted-1)*a.delay;
            step=3+2*Clamp01(beatTime/a.delay);
        }
        frame=RoundToInt(step);
        if(id==2&&h.slot==-2)frame=t<=h.wind?3:Max(3,frame);
    }
    if(tail||due||busy&&id==1&&h.emitted>0&&h.emitted<a.count){
        mode=8;frame=2;heading=dir;
    }
    V socket=h.cast.Pose(l.body,0,heading,mode,frame);
    if(v.hitFlash>0)l.body.color=new Color(1,.56f,.38f);
    brace=MoveTowards(brace,v.guard?1:0,Time.deltaTime*14);
    float lead=busy?Clamp01(h.age/h.wind):0,progress=h.Progress,relax=busy?Clamp01(1-(h.age-h.wind-a.live)/h.Recovery(a)):0;
    float prep=SmoothStep(0,1,lead)*SmoothStep(0,1,relax);progress=SmoothStep(0,1,progress);
    int flip=h.chain==1?-1:1;
    float beat=Round(Sin(Time.time*4)*2)*.012f;
    float lean=busy?Lerp(6,-7,progress)*prep:v.guard?3-v.recoil*30:v.lockTime>0?-8:0;
    if(tail||due||busy&&id==1&&h.emitted>0&&h.age<=h.wind+.03f){lean=0;beat=0;}
    l.body.transform.rotation=cam.transform.rotation*Quaternion.Euler(0,0,lean*side);
    l.body.transform.position+=new V(-lean*.01f*side,beat-(v.broken?.28f:0),0);
    if(v.hp<=0)l.body.transform.rotation=cam.transform.rotation;
    anchor.position=p+V.up;anchor.rotation=cam.transform.rotation;
    bool shield=v.guard&&id==1;
    if(shield!=wasShield){
        f.Emit(f.palette.marks[7],p+V.up,V.zero,3.3f,3.3f,DuelFX.ice,.32f);
        if(shield)f.Emit(f.palette.marks[2],p+V.up*.08f,V.zero,3,3,DuelFX.ice,.42f,0,true,45);
        wasShield=shield;
    }
    bubble.enabled=halo.enabled=shield;
    f.pixels.Loop(ref barrier,shield?"divine-shield":null,p+V.up*.96f,1.24f,.87f,default,0,22);
    bool winding=busy&&h.age<h.wind;
    
    if(shield){
        bubble.transform.localScale=V.one*3.22f;halo.transform.localScale=V.one*3.28f;
        bubble.transform.localRotation=Quaternion.Euler(0,0,Time.time*12);
        bubble.color=new Color(.14f,.54f,1.6f,v.recoil>0?.52f:.22f);halo.color=new Color(.38f,.74f,1,.38f);
        if(v.recoil>.12f&&ghostClock<=0)f.Emit(r.flake,anchor.position,V.zero,2.5f,2.5f,Color.white,.14f,24);
    }
    line.enabled=v.precision&&armed;
    SightTarget=null;SightBlocked=false;
    if(line.enabled){
        V from=p+V.up*r.arcHeight;
        bool hit=h.shots.Trace(from,d,r.knifeRadius,h.w.alternate.reach,false,
            out float reach,out var contact,out _);
        SightTarget=contact;
        SightBlocked=hit&&!contact;
        SightEnd=from+d*reach;
        line.transform.SetPositionAndRotation(from+d*(reach*.5f),Quaternion.LookRotation(V.down,d)*Quaternion.Euler(0,0,90));
        line.transform.localScale=new V(reach,.21f,1);
        line.color=SightWeak?new Color(.44f,1,.77f,.9f):
            SightBlocked?new Color(1,.51f,.35f,.68f):new Color(1,.85f,.4f,.8f);
    }
    spare.enabled=armed&&(id==3||id==2);
    blade.enabled=grip.enabled=armed;other.enabled=armed&&id==0;glow.enabled=armed&&(id==1||id==0&&busy&&h.slot==0);
    var tr=f.palette.bladeTrail;
    bool cutting=armed&&busy&&(id==0||id==3)&&h.age>=h.wind&&h.age<h.wind+a.live;
    if(!cutting)tr.emitting=false;
    if(!armed||id!=3)draw=0;
    if(!armed){
        ghostClock-=Time.deltaTime;
        if(m.state==ValeMotor.Mode.Dodge&&ghostClock<=0){Ghost();ghostClock=.048f;}
        if(charge)charge.enabled=false;
        if(edge)edge.enabled=false;
        return;
    }
    if(id==2||id==3){
        if(id==2){spare.sprite=h.cast.Weapon(2);spare.sortingOrder=-1;}
        sheath.SetPositionAndRotation(l.transform.position+cam.transform.rotation*new V(id==3?side*.11f:-side*.32f,.82f,-.09f),cam.transform.rotation*Quaternion.Euler(0,0,side*(id==3?116:139)));
        sheath.localScale=V.one*(id==2?.72f:1);
    }
    float q=busy&&(a.kind==ArtKind.Spin||a.kind==ArtKind.Fan)?progress*360:flip*Lerp(-62,65,progress);
    if(busy&&a.kind==ArtKind.Moon)q=Sin(progress*PI*5)*70;
    V swing=Quaternion.AngleAxis(q,V.up)*d;
    V wrist=l.body.transform.TransformPoint(socket);
    float handSide=socket.x<0?-1:1;
    Quaternion rest=cam.transform.rotation*Quaternion.Euler(0,0,-handSide*(rolling?115:id==0?32:id==1?13:49));
    V target=swing;
    if(busy&&(a.kind==ArtKind.Slam||a.kind==ArtKind.Crack))target=V.Slerp(V.up+cam.transform.right*side*.44f,d-V.up*.32f,progress);
    if(busy&&a.kind==ArtKind.Lift)target=V.Slerp(d-V.up*.45f,V.up,progress);
    if(id==1||id==2)target=(busy&&a.kind==ArtKind.Fan?swing:d)+V.up*(id==1?.62f:.12f);
    if(id==2&&busy){
        if(!h.stabbing&&winding&&h.slot!=-2)target=-d+V.up*.54f;
        if(h.slot==-2&&winding)prep=1;
        blade.enabled=h.stabbing||h.emitted==0||h.age>h.wind+a.live;
    }
    if(id==3){
        // Hold the actual hilt until the draw frame. The closed scabbard includes its own grip.
        bool sheathed=busy&&a.kind==ArtKind.Draw&&h.age<h.wind;
        float drawSpeed=busy?19:12;
        draw=sheathed?0:MoveTowards(draw,busy||v.guard?1:0,Time.deltaTime*drawSpeed);
        if(busy&&h.age>=h.wind)draw=1;
        blade.enabled=draw>.02f;
        spare.sprite=h.cast.Sheath(!blade.enabled);
        wrist=V.Lerp(sheath.position-sheath.up*.16f,wrist,draw);
        rest=Quaternion.Slerp(sheath.rotation,rest,draw);
        prep*=draw;
        spare.sortingOrder=draw<.1f?1:-1;
    }
    // Keep the blade on the camera-facing plane and orient along projected swing.
    V flat=V.ProjectOnPlane(target,cam.transform.forward);
    var attackPose=flat.sqrMagnitude<.001f?rest:Quaternion.LookRotation(cam.transform.forward,flat);
    // For front and rear views the wrist is a steadier reference than the
    // sign of a nearly vertical cursor. Keep knives on the projected aim axis.
    bool straight=heading==0||heading==4;
    float tilt=(straight?handSide:side)*((straight?27:14)+v.recoil*40);
    var guardPose=v.precision?attackPose:cam.transform.rotation*Quaternion.Euler(0,0,-tilt);
    hand.SetPositionAndRotation(wrist,busy?Quaternion.Slerp(rest,attackPose,prep):Quaternion.Slerp(rest,guardPose,brace));
    hand.localScale=V.one*Clamp01(1-h.swap/Min(r.swap,.13f));
    if(id==1){
        if(!tail)staffFeet=p;
        Present(cam,wrist,busy||tail?rest:hand.rotation,tail||due?1:prep);
        if(due)h.Dispatch(a);
        h.staff.Draw(cam);
    }
    bool behind=heading==0||heading==1||heading==7;
    blade.sortingOrder=(behind&&!busy||winding&&id==0&&socket.y>1.02f||id==1&&(tail||busy)&&socket.y>1.03f)?-1:2;
    grip.enabled=blade.enabled&&(blade.sortingOrder>0||id==1&&busy)&&!rolling;
    other.enabled=grip.enabled&&id==0&&(busy||v.guard);
    grip.transform.rotation=cam.transform.rotation;
    off.position=hand.position-hand.up*.27f;off.rotation=cam.transform.rotation;
    if(id!=1)tip.localPosition=V.up*(id==0?2.31f:id==2?.76f:1.7f);
    glow.transform.rotation=cam.transform.rotation;
    glow.transform.localScale=V.one*(.67f+.17f*Sin(Time.time*5)+prep);
    glow.color=id==1?h.w.CrystalColor*(1+Charge01*.85f):DuelFX.amber;
    bool power=winding&&id==0&&h.slot==0;
    f.pixels.Loop(ref charge,power?"blade-charge":null,
        tip.position,power?.38f+.34f*Clamp01(h.hold/r.chargeCap):.57f,.93f,default,power?0:15,power?27:22);
    bool shine=blade.enabled&&(id==2&&v.precision||id==3&&v.guard||power&&h.hold>r.chargeCap*.8f);
    f.pixels.Loop(ref edge,shine?"edge-glint":null,tip.position,.51f,.91f,default,0,18);
    if(edge&&edge.enabled)edge.sortingOrder=blade.sortingOrder<0?-1:5;
    if(cutting){
        tr.transform.position=hand.position+hand.up*(id==0?2.42f:1.61f);
        if(!tr.emitting){
            tr.Clear();tr.widthMultiplier=id==0?.46f:.29f;tr.startColor=id==0?new Color(1,.74f,.26f,.94f):new Color(.55f,.95f,1,.9f);
            tr.endColor=id==0?new Color(1,.24f,.025f,0):new Color(.18f,.32f,.96f,0);tr.emitting=true;
        }
    }
    ghostClock-=Time.deltaTime;
    if(v.guard&&v.recoil>0&&id!=1&&ghostClock<=0)f.Emit(r.moon,p+V.up+d*.43f,V.zero,1.64f,1.62f,DuelFX.ice,.13f,side*90);
    if(h.stabbing&&busy)blade.enabled=true;
    if(ghostClock<=0){ghostClock=.048f;if(m.state==ValeMotor.Mode.Dodge||busy&&a.kind==ArtKind.Back&&cutting==false&&h.Progress>0&&h.Progress<1)Ghost();}
 }
}
