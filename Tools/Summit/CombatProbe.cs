using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

var h=UnityEngine.Object.FindAnyObjectByType<DuelHero>();
if(!Application.isPlaying||!h||!h.Hold)return "Run only in isolated arena test mode";
var cc=h.motor.body;
var v=h.v;
var t=h.enemies[0];
var cam=Camera.main;
string section=h.note;
int passed=0,failed=0;
var report=new System.Text.StringBuilder();
void Check(string test,bool ok,string detail=""){
    report.AppendLine((ok?"OK   ":"FAIL ")+test+" "+detail);
    if(ok)passed++;else failed++;
}
void Place(float x,float z){
    cc.enabled=false;
    h.transform.position=new V(x,.03f,z);
    cc.enabled=true;
    h.aim=V.right;h.point=t.transform.position;
    Physics.SyncTransforms();
}
void Equip(int i,float x=-2,float z=-2){
    h.wheel.Close();
    h.bag=false;h.act=null;
    h.v.Reset();
    h.freeze=h.swap=h.rush=h.message=h.shake=h.combo=0;
    h.motor.Step(Vector2.zero,false,false,false,V.forward,1.5f);
    h.shots.Clear();
    System.Array.Clear(h.cooldown,0,h.cooldown.Length);
    h.Equip(i);h.swap=0;
    foreach(var e in h.enemies){e.ResetTarget();e.hits=0;}
    Place(x,z);
}
void Tick(float seconds,float step=.01f,bool press=false){
    int n=Max(1,CeilToInt(seconds/step));
    for(int i=0;i<n;i++){
        h.Advance(seconds/n,press);
        h.shots.Advance(seconds/n);
    }
}
bool OpenCounter(int i){
    h.Guard(true);
    Tick(.085f);
    h.Receive(t.transform.position,15,22,true);
    h.Guard(false);
    return v.counter>0;
}
if(System.Array.Exists(new[]{0,1,2,3},i=>!h.OwnsWeapon(i)))return "Collect all four weapons first";
if(section=="moves"){
    for(int w=0;w<4;w++){
        for(int c=0;c<3;c++){
            Equip(w,w==2?-3.1f:-2);
            h.combo=c==0?0:.55f;h.chain=c-1;
            int fire=h.shots.launched;
            var move=h.w.attacks[c];
            bool ok=h.Begin(-1)&&h.chain==c;
            Tick(h.wind-.003f);
            ok&=t.hits==0&&h.shots.launched==fire;
            Tick(1.3f);
            Check(h.w.name+" "+move.title,ok&&h.act==null&&t.hits==move.count,
                  "hpLoss="+(1500-t.hp)+" hits="+t.hits+"/"+move.count+" projectiles="+(h.shots.launched-fire));
        }
    }
}else if(section.StartsWith("skills")){
    int w=int.Parse(section.Substring(6));
    for(int key=0;key<h.rules.arms[w].skills.Length;key++){
        Equip(w,w==2?-2.85f:-1.86f);
        var move=h.w.skills[key];
        bool counter=(w==0&&key==3||w==3&&key==1);
        bool ok=!counter||OpenCounter(w);
        float mp=v.mp;
        int fire=h.shots.launched;
        ok&=h.Begin(key);
        Tick(h.wind-.003f);ok&=t.hits==0&&fire==h.shots.launched;
        Tick(.021f);
        ok&=h.emitted>0&&h.cooldown[w*4+key]>0&&Mathf.Abs(mp-move.mp-v.mp)<.01f;
        Tick(1.65f);
        int shots=h.shots.launched-fire;
        bool ranged=w==2||move.kind==ArtKind.Moon;
        ok&=h.act==null&&(t.hits>0)&&(!ranged||shots==(w==2?move.count:1));
        Check(h.w.name+" "+move.title,ok,"hpLoss="+(1500-t.hp)+" hits="+t.hits+" projectiles="+shots+" cd="+h.cooldown[w*4+key].ToString("F2"));
    }
}else if(section=="defence"){
    Equip(0);
    Check("frontal guard",OpenCounter(0)&&v.hp==100&&v.st<100,"counter="+v.counter+" st="+v.st);
    Equip(0);h.Guard(true);h.Receive(h.transform.position-V.right,19,16,true);
    Check("rear bypass",v.hp==81,"hp="+v.hp);
    Equip(1);h.Guard(true);Tick(.25f);float before=v.mp;
    h.Receive(t.transform.position,16,25,true);
    Check("spell shield",v.hp==100&&v.mp<before&&v.guard,"mp="+v.mp);
    v.mp=4;h.Receive(t.transform.position,26,25,true);
    Check("spell shield break",v.hp<100&&v.mp==0&&v.broken&&!v.guard,"hp="+v.hp);
    Equip(2);int fire=h.shots.launched;h.Guard(true);bool isAim=v.precision;
    Tick(.28f);h.Guard(false);Tick(.68f);
    Check("aim and release",isAim&&!v.guard&&h.shots.launched==fire+1&&t.hits==1);
    Equip(2,-.96f);fire=h.shots.launched;h.Begin(-1);Tick(.46f);
    Check("close stab",t.hits==1&&fire==h.shots.launched);
    Equip(3);bool good=OpenCounter(3);h.Receive(t.transform.position,50,31,true);
    Check("perfect parry",good&&v.hp==100&&v.immune>0,"window="+v.immune);
    Tick(.3f);h.Receive(t.transform.position,13,10,true);
    Check("parry expires",v.hp==87);
    Equip(3);h.Guard(true);Tick(.34f);h.Receive(t.transform.position,23,31,true);
    Check("late block",v.counter<=0&&v.immune<=0&&v.hp==100);
    Equip(3);h.motor.Step(Vector2.right,false,false,true,V.right,.04f);
    h.Receive(t.transform.position,15,15,true);
    Check("early dodge",h.Evading&&v.hp==100,"progress="+h.motor.Dodge01+" sound="+h.sounds.Last);
    h.motor.Step(Vector2.right,false,false,false,V.right,.16f);
    float recovery=h.motor.Dodge01;h.Receive(t.transform.position,15,15,true);
    Check("dodge recovery",!h.Evading&&v.hp==85,"progress="+recovery);
    Equip(0);h.Begin(0);
    Tick(h.wind+1,.016f,true);bool held=t.hits==0&&h.hold>0&&h.boost>1;
    Tick(.04f);
    Check("charged hit once",held&&t.hits==1&&t.loss>h.w.skills[0].damage,"hpLoss="+t.loss+" multiplier="+h.boost);
}else if(section=="timing"){
    foreach(float dt in new[]{1f/30,1f/60,1f/120}){
        Equip(2,-3.1f);
        int fire=h.shots.launched;
        h.Begin(2);Tick(1.6f,dt);
        Check("burst "+RoundToInt(1/dt)+"Hz",h.shots.launched==fire+7&&t.hits==7&&t.SequenceHits==7&&t.SequenceDamage==1500-t.hp,
              "shots="+(h.shots.launched-fire)+" hits="+t.hits+" hpLoss="+(1500-t.hp));
    }
    Equip(0);h.Begin(-1);h.Buffer(-1);h.Consume(false);
    Check("wind cannot cancel",h.chain==0&&h.emitted==0);
    Tick(h.wind+h.act.live+.14f);h.Consume(false);
    Check("attack buffer",h.act!=null&&h.chain==1&&t.hits==1);
    Equip(3);h.Begin(-1);Tick(h.wind+h.act.live+.002f);
    h.Buffer(-3);bool consumed=h.Consume(false);
    Check("evade through recovery",consumed&&h.act==null);
    Equip(1);h.Begin(0);Tick(.79f);
    bool changed=h.Equip(2);h.swap=0;changed&=h.Equip(1);h.swap=0;
    Check("swap respects cooldown",changed&&!h.Begin(0)&&h.cooldown[4]>0);
    Equip(0);var w=h.wheel;
    for(int n=0;n<4;n++){
        w.Point(new Vector2(Sin(n*PI/2),Cos(n*PI/2))*152);
        Check("wheel "+n,w.selected==n&&w.Owned(n));
    }
    w.Point(Vector2.zero);Check("wheel dead zone",w.center&&h.arm==0);
    var clock=new FocusClock();float old=Time.timeScale,step=Time.fixedDeltaTime;
    clock.Acquire(.15f);bool slow=Approximately(Time.timeScale,old*.15f);
    clock.Restore();
    Check("time restored",slow&&Approximately(Time.timeScale,old)&&Approximately(Time.fixedDeltaTime,step));
}else if(section=="vitals"){
    Equip(2,0,-5.4f);h.aim=V.forward;
    int br=t.Breaks;float prev=v.st=62;
    bool aligned=t.Aligned&&t.Matches(V.back)&&t.Matches(V.back+V.right)&&!t.Matches(V.left)&&!t.Matches(V.forward);
    h.Begin(-1);Tick(.29f);
    Check("front vital",aligned&&t.Breaks==br+1&&h.rush>0&&v.st>prev,"loss="+t.loss+" st="+v.st);
    int critical=t.loss;t.Strike(9,0,V.zero,0,V.back,true);
    Check("no double proc",t.Breaks==br+1&&t.loss==9&&!t.Weak);
    Equip(2,0,.8f);h.aim=V.back;h.Begin(-1);Tick(.33f);
    Check("opposite flank",t.hits==1&&!t.critical&&t.loss<critical,"loss="+t.loss);
    Equip(2,-3,-2);h.aim=V.left;int misses=h.shots.misses;
    h.Begin(-1);Tick(1.1f);
    Check("free aim can hit a different foe",t.hits==0&&h.enemies[2].hits==1&&h.shots.misses==misses);
    Equip(2,-3,-3.35f);h.aim=V.left;misses=h.shots.misses;
    h.Begin(-1);Tick(1.1f);
    Check("empty lane misses",t.hits==0&&System.Array.TrueForAll(h.enemies,e=>e.hits==0)&&h.shots.misses==misses+1);
    Equip(2,-6,-6);h.aim=V.left;int walls=h.shots.walls;
    h.Begin(-1);Tick(.76f);
    Check("cover blocks dart",h.shots.walls==walls+1);
    Equip(0);var e=h.enemies[2];Place(-12.38f,-2);e.Warn();Place(-9.62f,-2);e.Impact();
    Check("sidestep outside locked cone",v.hp==100);
    e.Warn();e.Impact();Check("inside locked cone",v.hp<100);
    Equip(0);e.Warn();e.Strike(1,e.data.posture,V.zero,0,V.back);
    Check("stagger cancels windup",e.wind==0&&e.stun>0);
}else if(section=="feel"){
    Equip(3);h.Begin(-1);
    Tick(h.wind+h.act.live+.03f);
    var cur=h.act;h.QueueWeapon(1);h.ApplyQueuedWeapon();
    Check("queued equip cannot interrupt",h.arm==3&&h.act==cur);
    Tick(.23f);h.ApplyQueuedWeapon();
    Check("equip once after recovery",h.arm==1&&h.act==null&&h.swap>0);
    Equip(0);h.Begin(-1);Tick(h.wind+h.act.live+.13f);
    h.Buffer(-3);h.Buffer(-1);
    bool dodge=h.Consume(false);
    Check("dodge priority over repeat attack",dodge&&h.act==null&&t.hits==1);
    Equip(1);h.Begin(-1);Tick(h.wind+h.act.live+.06f);cur=h.act;
    h.Buffer(3);h.Consume(false);
    Check("empty skill cannot skip recovery",cur!=null&&cur==h.act);
    Equip(3);h.Begin(-1);Tick(h.wind+h.act.live+.07f);cur=h.act;
    h.Buffer(1);h.Consume(false);
    Check("unearned counter cannot cancel",cur!=null&&cur==h.act);
    Equip(0);h.Begin(-1);Tick(h.wind+h.act.live+.13f);cur=h.act;
    v.st=0;h.Buffer(-1);h.Consume(false);
    Check("unpaid attack cannot skip recovery",cur!=null&&cur==h.act);
    Equip(3);h.Begin(-1);Tick(h.wind+h.act.live+.07f);
    h.cooldown[12]=.08f;cur=h.act;
    h.Buffer(0);h.Consume(false);
    Check("skill waits out last cooldown frames",cur!=null&&cur==h.act&&v.mp==100);
    Tick(.1f);h.Consume(false);
    Check("buffer releases one paid skill",h.act==h.w.skills[0]&&h.emitted==0&&v.mp==90&&h.cooldown[12]>0);
    Equip(3);h.Buffer(-3);h.QueueWeapon(1);h.ApplyQueuedWeapon();
    Check("no switch while dodge queued",h.arm==3&&h.Consume(false));
    Equip(2);
    bool prior=h.Equip(-1);
    Check("empty hand safe",prior&&!h.w&&!h.Begin(-1)&&!h.Begin(2));
}else if(section=="boundary"){
    Equip(3);
    h.bag=true;h.inv.Show(ValeJourney.Page.Bag);
    h.Receive(h.transform.position+V.right,999,1,true);
    Check("defeat dismisses inventory",v.hp==0&&!h.bag&&h.inv.page==ValeJourney.Page.World);
    h.ResetFighter();
    Check("revive cancels flinch",v.hp==h.rules.hp&&h.Free&&h.motor.CanDodge&&h.inv.page==ValeJourney.Page.World);
    Equip(1);
    Check("reject undefined staff input",!h.Begin(3)&&!h.Begin(-2)&&h.act==null&&v.mp==100);
    v.mp=2;h.Guard(true);
    Check("shield requires mana",!v.guard&&v.mp==2);
    Equip(0);v.st=1;
    Check("stamina blocks swing",!h.Begin(-1)&&t.hits==0&&v.st==1&&h.act==null);
    Equip(0);v.mp=0;
    Check("no magic, no cooldown",!h.Begin(0)&&h.cooldown[0]==0&&v.st==100);
    Equip(3);Check("no counter on demand",!h.Begin(1)&&v.mp==100);
    h.Guard(true);Tick(.081f);h.Guard(false);h.Guard(true);
    Check("no repeated parry on tap",!v.guard&&v.parryLock>0);
    Equip(2);int impacts=h.fx.realImpacts;
    h.aim=V.back;h.Begin(-1);Tick(1f);
    Check("no false impact on whiff",h.fx.realImpacts==impacts);
    Equip(1,-.8f,-2);int fired=h.shots.launched;
    h.Begin(-1);Tick(.65f);
    Check("point blank spell",fired+1==h.shots.launched&&t.hits==1,"target hits="+t.hits);
    Equip(2);h.aim=V.left;h.Begin(3);Tick(.86f);
    h.shots.Clear();
    Check("return all projectiles",System.Array.TrueForAll(h.shots.pool,p=>!p.live&&!p.col.enabled&&!p.sr.enabled&&!p.streak.enabled&&(!p.pixel||!p.pixel.enabled)));
}else if(section=="switch"){
    Equip(0);h.QueueWeapon(3);h.Buffer(-1);h.ApplyQueuedWeapon();h.Consume(false);
    Check("switch windup stays protected",h.arm==3&&h.swap>0&&h.act==null);
    Tick(.14f);h.Consume(false);
    Check("switch + click uses new weapon",h.arm==3&&h.act==h.w.attacks[0]&&v.st==88,"arm="+h.arm+" stamina="+v.st+" action="+(h.act?.title??"none"));
    Tick(.95f);h.Consume(false);Check("one click, one swing",t.hits==1&&h.act==null,"hits="+t.hits);
    Equip(2);h.QueueWeapon(1);h.Buffer(0);h.ApplyQueuedWeapon();h.Consume(false);
    Tick(.14f);h.Consume(false);
    Check("swap Q uses new cost and cooldown",h.arm==1&&h.act==h.w.skills[0]&&v.mp==82&&h.cooldown[4]>0&&h.cooldown[8]==0,"mana="+v.mp);
    Equip(0);h.Buffer(-1);h.QueueWeapon(3);h.ApplyQueuedWeapon();Tick(.14f);h.Consume(false);
    Check("do not inherit old clicks",h.arm==3&&h.act==null&&v.st==100);
    Equip(3);h.Begin(-1);Tick(h.wind+h.act.live+.07f);
    var cur=h.act;h.QueueWeapon(1);h.Buffer(-1);h.ApplyQueuedWeapon();h.Consume(false);
    Check("hold successor through old recovery",h.arm==3&&h.act==cur,"arm="+h.arm+" action="+(h.act?.title??"none"));
    Tick(.16f);h.ApplyQueuedWeapon();h.Consume(false);
    Tick(.14f);h.Consume(false);
    Check("recovery to staff without old combo",h.arm==1&&h.act==h.w.attacks[0]&&h.chain==0&&v.mp==98,"arm="+h.arm+" mana="+v.mp);
    Equip(0);h.QueueWeapon(1);h.Buffer(0);h.Buffer(-3);h.ApplyQueuedWeapon();
    Check("evade cancels swap and followup",h.Consume(false)&&h.arm==0&&h.act==null);
    Equip(1);h.QueueWeapon(3);h.Buffer(0);h.ClearInput();h.ApplyQueuedWeapon();h.Consume(false);
    Check("menu clears unconfirmed swap",h.arm==1&&h.act==null);
}else if(section=="contact"){
    Equip(2,-2);var s=h.shots;var dart=h.w.alternate;
    V o=t.transform.position+V.up*h.rules.arcHeight;
    s.Fire(dart,o-V.right*.42f,V.right,32);
    s.Advance(1f/60);s.Advance(1f/60);
    Check("dart hits overlapping forward target once",t.hits==1&&System.Array.TrueForAll(s.pool,p=>!p.live),"hits="+t.hits);
    Equip(2,-2);
    s.Fire(dart,o-V.right*.42f,V.left,32);s.Advance(1f/60);
    Check("no rear magnetism on touching target",t.hits==0&&System.Array.Exists(s.pool,p=>p.live));
    Equip(2,-2);s.Fire(dart,o-V.right*.42f,V.right,32);s.Advance(0);
    Check("pause at contact keeps projectile live",t.hits==0&&System.Array.Exists(s.pool,p=>p.live));
    Equip(3,-.74f);var moon=h.w.skills[2];
    s.Fire(moon,h.transform.position+V.up*h.rules.arcHeight,V.right,52);
    s.Advance(1f/60);
    Check("touching moon projectile hits",t.hits==1,"hits="+t.hits);
    Equip(2,-2);s.Fire(dart,h.transform.position+V.up*h.rules.arcHeight,V.right,32);
    s.Advance(.07f);
    Check("high speed sweep hits without self-hit",t.hits==1&&v.hp==100);
    Equip(0,-2);var attacker=h.enemies[6];
    s.Fire(null,h.transform.position+V.up*h.rules.arcHeight+V.right*.28f,V.left,12,attacker);s.Advance(.01f);
    Check("enemy shot at contact resolves",v.hp==88,"hp="+v.hp);
    Equip(0,-2);h.Guard(true);
    s.Fire(null,h.transform.position+V.up*h.rules.arcHeight+V.right*.28f,V.left,12,attacker);s.Advance(.01f);
    Check("guard still works at contact",v.hp==100&&v.st<100,"hp="+v.hp+" stamina="+v.st);
}else if(section=="sight"){
    Equip(2,-3.1f,-2);var s=h.shots;var dart=h.w.alternate;
    bool Aim(V d,out float length,out ArenaFoe victim){
        return s.Trace(h.transform.position+V.up*h.rules.arcHeight,d,h.rules.knifeRadius,dart.reach,false,out length,out victim,out _);
    }
    int launched=s.launched;
    bool hit=Aim(V.right,out float range,out var mark);
    Check("reticle finds first body",hit&&mark==t&&range>2.4f&&range<2.9f,"distance="+range);
    Check("preview has no side effects",t.hits==0&&s.launched==launched&&v.st==100);
    bool other=Aim(V.left,out _,out var second);
    Check("reverse aim swaps target",other&&second==h.enemies[2]&&second!=mark);
    h.Guard(true);h.Guard(false);Tick(.38f);
    Check("real throw agrees with preview",mark.hits==1&&s.launched==launched+1&&v.st==100-dart.st);
    Equip(2,-6,-6);
    bool wall=Aim(V.left,out float len,out var victim);
    Check("reticle clips to cover",wall&&!victim&&len>0&&len<dart.reach,"distance="+len);
    int walls=s.walls;h.aim=V.left;h.Guard(true);h.Guard(false);Tick(.83f);
    Check("released dart stops at cover",s.walls==walls+1&&System.Array.TrueForAll(h.enemies,e=>e.hits==0));
    Equip(2,0,-5);h.aim=V.forward;
    hit=Aim(h.aim,out _,out mark);
    Check("vital colour only on aligned target",hit&&mark==t&&mark.VisibleVital&&mark.Aligned);
    h.Guard(true);h.Guard(false);Tick(.5f);
    Check("aligned release really breaks vital",t.critical&&t.hits==1&&!t.Weak);
    Equip(2,-3,-3.35f);h.aim=V.left;
    Aim(h.aim,out _,out mark);
    Check("no lock on near miss",!mark);
}else if(section=="transitions"){
    Equip(0);h.QueueWeapon(3);h.Buffer(1);h.ApplyQueuedWeapon();Tick(.14f);h.Consume(false);
    Check("swap cannot grant counter",h.arm==3&&h.act==null&&v.mp==100);
    Equip(0);h.cooldown[4]=.8f;h.QueueWeapon(1);h.Buffer(0);h.ApplyQueuedWeapon();Tick(.14f);h.Consume(false);
    Check("swap cannot bypass cooldown",h.arm==1&&h.act==null&&v.mp==100&&h.cooldown[4]>.6f);
    Equip(0);h.QueueWeapon(1);h.Buffer(0);h.QueueWeapon(3);h.ApplyQueuedWeapon();Tick(.14f);h.Consume(false);
    Check("last requested weapon wins",h.arm==3&&h.act==null&&v.mp==100);
    Equip(1);h.QueueWeapon(-1);h.Buffer(-1);h.ApplyQueuedWeapon();Tick(.14f);h.Consume(false);
    Check("disarm consumes followup safely",!h.w&&h.arm<0&&h.act==null);
    Equip(1);h.QueueWeapon(3);h.Buffer(-1);h.Receive(t.transform.position,12,5,true);
    Tick(.48f);h.ApplyQueuedWeapon();h.Consume(false);
    Check("hit interrupts pending switch",h.arm==1&&h.act==null);
    Equip(3);h.QueueWeapon(3);h.Buffer(-1);h.ApplyQueuedWeapon();h.Consume(false);
    Check("same weapon permits normal swing",h.arm==3&&h.act==h.w.attacks[0]&&v.st==88);
    Equip(0);h.QueueWeapon(2);h.Buffer(0);h.Buffer(-3);h.Buffer(1);h.ApplyQueuedWeapon();
    Check("panic dodge outranks every command",h.Consume(false)&&h.arm==0&&h.act==null);
}else if(section=="rig"){
    Equip(0);
    var sr=h.look.body;
    int poses=0;
    for(int who=0;who<18;who++){
        int tracks=who==0?17:who<6?4:who<13?3:7;
        bool ok=true;int count=0;
        for(int a=0;a<tracks;a++)for(int d=0;d<8;d++)for(int f=0;f<8;f++){
            V socket=h.cast.Pose(sr,who,d,a,f);
            ok&=sr.sprite&&sr.sprite.texture.filterMode==FilterMode.Point&&!sr.flipX;
            ok&=sr.sprite.name.EndsWith("_"+(a*64+((12-d)%8)*8+f));
            if(who==0)ok&=socket.y>0&&socket.y<2.45f&&Abs(socket.x)<1.38f;
            count++;
        }
        poses+=count;Check("rig "+who,ok,"views/frames="+count);
    }
    report.AppendLine("View samples: "+poses+", materials="+h.sounds.Loaded+" sounds; "+h.fx.pixels.SheetCount+" FX");
}else return "Unknown test";
Equip(0);
return report.ToString()+"Passed "+passed+", failed "+failed+", pool drops "+h.fx.pixels.Dropped;


