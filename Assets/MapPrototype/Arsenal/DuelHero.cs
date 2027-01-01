using UnityEngine;
using UnityEngine.InputSystem;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
[DefaultExecutionOrder(15)]
public class DuelHero:MonoBehaviour {
    public readonly System.Collections.Generic.HashSet<ArenaFoe> wave=new();
    [System.NonSerialized] public SummitCast cast;
    [System.NonSerialized] public MoonCourt court;
    bool grazed;
    public bool Evading=>motor.state==ValeMotor.Mode.Dodge&&motor.Dodge01<rules.dodgeWindow;
    public DuelRules rules;
    public ArenaFoe[] enemies;
    public Transform[] racks;
    public GameObject[] drops;
    public Transform shrine;
    public ValeJourney inv;
    public ValeLook look;
    public DuelFX fx;
    public MissilePool shots;
    public DuelPose pose;
    [System.NonSerialized] public StaffCast staff;
    [System.NonSerialized] public DuelVitals v;
    public ValeMotor motor;
    public WeaponDefinition w;
    [System.NonSerialized] public Strike act;
    public int arm=-1,chain,slot=-1,emitted;
    public float age,wind,combo,swap,hold,boost=1;
    public bool bag,debug,Hold,stabbing;
    public float[] cooldown=new float[16];
    public V aim=V.back,locked,point,goal;
    public string note="";
    public float message,shake,freeze;
    public string Phase=>v.hp<=0?"倒地":v.broken?"破防":v.lockTime>0?"受击":swap>0?"换装":act!=null?(age<wind?"前摇":age<wind+act.live?"有效":"后摇"):v.guard?(v.precision?"精瞄":arm==1?"法盾":"格挡"):motor.state.ToString();
    public bool Free=>v.hp>0&&act==null&&swap<=0&&v.lockTime<=0&&motor.state!=ValeMotor.Mode.Dodge;
    public float Progress=>act==null?0:Clamp01((age-wind)/act.live);
    public string Hint {
        get{
            if(v.hp<=0)return "T  重返演武场";
            int pick=InteractionTarget();
            if(pick==Shrine)return "E  恢复生命、耐力与法力";
            if(pick>=0)return "E  拾取 "+rules.arms[pick].item.title;
            return cast?cast.Prompt():"";
        }
    }
    [System.NonSerialized] public DuelAudio sounds;
    public float rush;
    public void RewardVital(){
        rush=rules.vitalHasteDuration;v.st=Min(rules.st,v.st+rules.vitalStamina);
        Tell("破绽击破   ·   移速 +"+RoundToInt((rules.vitalSpeed-1)*100)+"%   恢复耐力");
    }
    public float WindFor(Strike a,int weapon=-1)=>a.wind*(a.kind==ArtKind.Cut&&(weapon<0?arm:weapon)==0?.60f:a.wind>=.18f?.72f:.88f);
    public float Recovery(Strike a,int weapon=-1){int id=weapon<0?arm:weapon;return Min(a.end,id==0?.32f:id==2?.11f:.2f);}
    const int Empty=-9,Evade=-3;
    int pending=Empty;
    float expires;
    bool pendingGuard;
    float wheelUntil=-1,guardUntil=-1,equipUntil=-1;
    int queuedWeapon=Empty;
    bool WaitingDodge=>pending==Evade&&Time.unscaledTime<=expires;
    void ExpireSwitch(){
        if(queuedWeapon!=Empty&&Time.unscaledTime>equipUntil)Flush();
    }
    public void QueueWeapon(int id){
        if(WaitingDodge||id< -1||id>=rules.arms.Length)return;
        if(id>=0&&!OwnsWeapon(id)){Tell("先到展台按 E 拾取");return;}
        if(id==arm&&queuedWeapon==Empty)return;
        // A number key starts a new input sequence. An old combo cannot leak into it.
        Flush();
        if(id==arm)return;
        queuedWeapon=id;equipUntil=Time.unscaledTime+rules.equipBuffer;
    }
    public void ApplyQueuedWeapon(){
        ExpireSwitch();
        if(queuedWeapon==Empty||WaitingDodge)return;
        if(!Free||v.guard||bag||inv.Locked||wheel.open)return;
        int id=queuedWeapon;
        int after=Time.unscaledTime<=expires?pending:Empty;
        bool defend=pendingGuard;
        queuedWeapon=Empty;
        if(!Equip(id)||id<0)return;
        // Only one fresh command entered after the number key survives the swap.
        // The real cost, cooldown and parry requirements are checked by Begin.
        if(after>=-1)Buffer(after);
        else if(defend){
            pendingGuard=true;
            if(id==3&&v.parryLock<=0)guardUntil=Time.unscaledTime+swap+rules.parryTap;
        }
    }
    Vector2 evadeVector;
    public void ClearInput()=>Flush();
    void Flush(){
        pending=queuedWeapon=Empty;pendingGuard=false;
        guardUntil=equipUntil=wheelUntil=-1;
    }
    public void Buffer(int key){
        if(key!=Evade&&WaitingDodge)return;
        if(key==Evade){queuedWeapon=Empty;wheelUntil=guardUntil=-1;}
        pending=key;
        expires=Time.unscaledTime+(key==-1&&slot==-1&&act!=null?rules.comboBuffer:rules.actionBuffer);
    }
    void Capture(Keyboard k,Mouse mouse,Vector2 move,bool overUI){
        ExpireSwitch();
        if(k.digit1Key.wasPressedThisFrame)QueueWeapon(0);
        if(k.digit2Key.wasPressedThisFrame)QueueWeapon(1);
        if(k.digit3Key.wasPressedThisFrame)QueueWeapon(2);
        if(k.digit4Key.wasPressedThisFrame)QueueWeapon(3);
        if(k.xKey.wasPressedThisFrame)QueueWeapon(-1);
        if(!overUI&&mouse.leftButton.wasPressedThisFrame)Buffer(-1);
        if(k.qKey.wasPressedThisFrame)Buffer(0);
        if(k.gKey.wasPressedThisFrame)Buffer(1);
        if(k.fKey.wasPressedThisFrame)Buffer(2);
        if(k.cKey.wasPressedThisFrame)Buffer(3);
        if(k.spaceKey.wasPressedThisFrame){Buffer(Evade);evadeVector=move;}
        if(mouse.rightButton.wasPressedThisFrame&&!WaitingDodge){
            pendingGuard=true;
            // Preserve one very short katana press across a single low-FPS frame.
            if(arm==3&&v.parryLock<=0)guardUntil=Time.unscaledTime+rules.parryTap;
        }
    }
    // Only cancel recovery after the last scheduled hit and the active window.
    public bool Consume(bool guarding){
        ExpireSwitch();
        if(Time.unscaledTime>expires)pending=Empty;
        // Let the old move finish. Never interpret the next weapon's attack on it.
        if(queuedWeapon!=Empty&&!v.guard)return false;
        guarding|=arm==3&&Time.unscaledTime<=guardUntil;
        if(!guarding){
            pendingGuard=false;
            if(v.guard&&pending==Evade&&motor.CanDodge)v.Lower(w);
            else if(v.guard)Guard(false);
        }
        if(queuedWeapon!=Empty)return false;
        bool wantsGuard=guarding&&pendingGuard&&!v.guard;
        if(act!=null&&emitted==act.count&&age>=wind+act.live){
            bool defend=wantsGuard&&v.parryLock<=0&&w&&(arm!=1||v.mp>=w.shieldOpen)||pending==Evade&&motor.CanDodge;
            float delay=defend?0:arm==0?.12f:.052f;
            bool successor=pending>=-1&&CanChain(pending);
            if((defend||successor)&&age>=wind+act.live+delay){
                combo=slot==-1?rules.combo:0;
                act=null;
            }
        }
        if(!Free)return false;
        if(pending==Evade&&motor.CanDodge){
            if(v.guard)v.Lower(w);
            Flush();return true;
        }
        if(wantsGuard&&v.parryLock<=0){
            Guard(true);pendingGuard=false;
        }
        if(pending>=-1){
            int key=pending;
            if(key>=0&&w&&key<w.skills.Length&&cooldown[arm*4+key]>0&&cooldown[arm*4+key]<.16f)return false;
            pending=Empty;
            Begin(key);
        }
        return false;
    }
    void Awake(){sounds=gameObject.AddComponent<DuelAudio>();fx.hero=this;fx.pixels=PixelBursts.On(this);var hall=transform.parent?.Find("Training grounds");court=MoonCourt.Dress(this,hall);CourtBatch.Build(hall);v=new DuelVitals(rules);motor=inv.motor;shots.Init(this);pose=GetComponent<DuelPose>();cast=gameObject.AddComponent<SummitCast>();staff=new StaffCast(this);}
    [System.NonSerialized] public EquipmentWheel wheel;
    void OnDisable(){wheel?.Close();Cancel();}
    void OnDestroy()=>staff?.Dispose();
    void OnApplicationFocus(bool focused){if(!focused){Flush();wheel?.Close();}}
    float baseRoll,baseRollLock;
    void Start(){baseRoll=motor.distance;baseRollLock=motor.cooldown;wheel=new EquipmentWheel(this);Cancel();inv.enabled=false;motor.enabled=false;motor.body.minMoveDistance=0;motor.acceleration=75;
        Camera.main.GetComponent<ElderFollow>().smoothTime=.085f;inv.sites=new ValeSite[0];}
    public void Tell(string text){note=text;message=1.3f;}
    public float impulse=1;
    public void StopHit(bool heavy=false){
        freeze=Max(freeze,heavy?.041f:.016f);
        impulse=heavy?1:.37f;shake=heavy?.23f:.132f;
    }
    const int Shrine=-2,Visitor=-1;
    // Select exactly the same target for the hint and the E action.
    int InteractionTarget(){
        int pick=Visitor;float best=rules.interact;
        if(cast&&cast.Nearby(out float distanceToGuest)>=0)best=Min(best,distanceToGuest);
        float rest=V.Distance(transform.position,shrine.position);
        if(rest<best){pick=Shrine;best=rest;}
        for(int i=0;i<4;i++)if(drops[i].activeSelf){
            float distance=V.Distance(transform.position,racks[i].position);
            if(distance<best){pick=i;best=distance;}
        }
        return pick;
    }
    public bool Pickup(int i){
        if(!Free||v.guard||!drops[i].activeSelf||V.Distance(transform.position,racks[i].position)>rules.interact)return false;
        fx.pixels.Play("collect-burst",racks[i].position,.94f,.65f);drops[i].SetActive(false);inv.bag.Add(i+5);inv.revision++;Tell("获得 "+rules.arms[i].item.title);return Equip(i);
    }
    public bool OwnsWeapon(int id)=>id>=0&&id<rules.arms.Length&&inv.bag.Contains(id+5);
    public bool Equip(int id){
        if(!Free||v.guard||id==arm)return false;
        if(id>=0&&!OwnsWeapon(id)){Tell("先到展台按 E 拾取");return false;}
        inv.slots[0]=id<0?-1:id+5;inv.revision++;
        fx.pixels.Play("collect-burst",transform.position,.67f,.39f,.78f,follow:transform);
        sounds.Play("equip",.35f,1,.06f,true);Flush();
        staff.Stop();arm=id;w=arm>=0?rules.arms[id]:null;swap=Min(rules.swap,.13f);combo=v.counter=0;chain=0;
        return true;
    }
    public void Receive(V source,int damage,float strength,bool counterable){
        if(v.hp<=0)return;
        V dir=V.ProjectOnPlane(source-transform.position,V.up).normalized;
        if(Evading){
            if(!grazed){
                grazed=true;
                v.last="擦身闪避";Tell(v.last);
                sounds.Play("graze",.32f,1.27f,.09f,true);
                fx.pixels.Play("evade-wisp",transform.position,.77f,.35f,.86f);
                pose.Ghost();
            }
            return;
        }
        bool slip=act!=null&&act.kind==ArtKind.Slip&&age<rules.slipWindow;
        float before=v.hp;string outcome=v.Resolve(w,V.Dot(dir,aim),damage,strength,counterable,slip);
        V p=transform.position+V.up+dir*.62f;
        if(outcome=="无敌")return;
        if(outcome=="精准见切"||outcome=="无影返")sounds.Play("break",.43f,1.22f,.08f,true);
        else if(v.broken)sounds.Play("ice",.42f,.72f,.08f,true);
        else if(v.hp<before)sounds.Play("wound",.45f,.93f,.08f,true);
        else sounds.Play("guard",.42f,arm==1?1.22f:1,.06f,true);
        if(outcome=="精准见切"){
            Tell("精准见切   ·   Q / G");pose.Ghost();StopHit();
        }
        if(outcome=="精准见切"||outcome=="无影返")fx.pixels.Play("parry",p,1,.49f,1,dir,0,30);
        else if(outcome=="护盾吸收"||outcome=="正面格挡")fx.pixels.Play("shield-block",p,.81f,.38f,1,dir,15,22);
        else if(!v.broken)fx.pixels.Play("hit-spark",p,.9f,.32f,1,-dir,0,20);
        shake=.11f;
        if(v.broken)Shatter();
        if(v.hp<before||v.broken){Cancel();motor.Flinch();}
        if(v.lockTime>0||v.hp<=0)wheel?.Close();
        if(v.hp<=0){CloseMenus();fx.pixels.Play("poof",transform.position,.86f,.58f);shots.Clear();v.guard=false;Tell("倒地   T  重返演武场");}
    }
    void Shatter(){fx.pixels.Play(arm==1?"snowflake-burst":"crit-hit",transform.position,1.09f,.58f);Tell(v.last);}
    void Cancel(){staff?.Stop();Flush();act=null;combo=0;hold=0;boost=1;}
    bool CanChain(int key){
        if(!w||key< -1||key>=w.skills.Length)return false;
        if(key>=0&&(cooldown[arm*4+key]>0||v.counter<=0&&(arm==0&&key==3||arm==3&&key==1)))return false;
        Strike next=key>=0?w.skills[key]:w.attacks[slot==-1?(chain+1)%3:0];
        return next!=null&&v.st>=next.st&&v.mp>=next.mp;
    }
    public string Reason(int key){
        if(!w||key>=w.skills.Length||key< -2||key==-2&&arm!=2)return "没有战技";
        if(!Free||bag)return "角色忙碌";
        bool counter=v.counter>0;
        if(v.guard&&!(arm==1&&key==2||counter&&(arm==0&&key==3||arm==3&&(key==0||key==1))))return "防御中";
        if(key<0)return "";
        if(cooldown[arm*4+key]>0)return "战技冷却中";
        if(!counter&&arm==0&&key==3)return "需要格挡成功";
        if(!counter&&arm==3&&key==1)return "需要精准见切";
        var a=w.skills[key];
        return a==null?"没有战技":v.mp<a.mp?"法力不足":v.st<a.st?"耐力不足":"";
    }
    public bool Begin(int key){
        if(!w){Tell("走近武器展台，按 E 拾取");return false;}
        string reason=Reason(key);if(reason!=""){if(key>=0)Tell(reason);return false;}
        bool counter=v.counter>0,release=v.guard;
        int c=combo>0?(chain+1)%3:0;
        Strike a=key==-2?w.alternate:key<0?w.attacks[c]:w.skills[key];
        if(a==null)return false;
        if(arm==1&&!StaffCast.Valid(point)){Tell("请重新瞄准");return false;}
        if(a.kind==ArtKind.Beam&&V.Distance(staff.Origin,staff.Target)<w.minimumCast){
            Tell("请瞄准水晶之外");return false;
        }
        if(a.kind!=ArtKind.Beam&&!v.Spend(a.st,a.mp)){Tell(v.last);return false;}
        staff.Stop();
        if(release)v.Lower(w);
        if(key>=0&&a.kind!=ArtKind.Beam)cooldown[arm*4+key]=a.cd;
        chain=key==-1?c:0;slot=key;act=a;age=hold=0;boost=1;emitted=0;
        wind=arm==3&&key==0&&counter?w.quick:WindFor(a);
        if(key>=0)v.counter=0;
        wave.Clear();locked=aim;goal=point;stabbing=false;
        if(a.kind==ArtKind.Frost){
            goal=transform.position+V.ClampMagnitude(point-transform.position,14);
            goal.y=.04f;
        }
        if(a.kind==ArtKind.Knife){
            foreach(var enemy in enemies){
                V dir=V.ProjectOnPlane(enemy.transform.position-transform.position,V.up);
                if(enemy.Alive&&dir.magnitude<=rules.daggerStab&&V.Angle(locked,dir)<=rules.stabAngle*.5f){
                    stabbing=true;break;
                }
            }
        }
        if(arm==3&&key==3||arm==2&&key==1)pose.Ghost();
        if(a.kind==ArtKind.Draw)sounds.Play("drawsteel",.24f,1.14f,.18f);
        if(a.kind==ArtKind.Cut||a.kind==ArtKind.Slam||a.kind==ArtKind.Slip)
            sounds.Play(arm==0?"cleave":"slash",.35f,arm==0?.87f:1.06f);
        if(arm==1&&key>=0)sounds.Play("ready",.13f,1.35f);
        fx.Prepare(this,a);
        return true;
    }
    public void Advance(float dt,bool charge=false){
        staff.Advance(dt);
        swap-=dt;message-=dt;combo-=dt;rush=Max(0,rush-dt);
        for(int i=0;i<cooldown.Length;i++)cooldown[i]=Max(0,cooldown[i]-dt);
        bool guarding=v.guard;v.Advance(dt,w,act!=null);
        if(guarding&&v.broken)Shatter();
        if(act==null||v.hp<=0)return;
        var a=act;float old=age;age+=dt;
        if(arm==0&&slot==0&&age>=wind&&charge&&emitted==0&&hold<rules.chargeCap){
            age=wind-.0001f;hold+=dt;boost=1+rules.chargeBonus*Clamp01(hold/rules.chargeCap);
            
            return;
        }
        float active=Clamp01((age-wind)/a.live)-Clamp01((old-wind)/a.live);
        if(active>0&&a.step!=0)SummitMotion.Move(motor.body,(a.kind==ArtKind.Slip?V.Cross(V.up,locked):locked)*a.step*active);
        // Staff events use the final pose after movement and camera follow.
        if(arm==1&&emitted<a.count&&age>=wind+emitted*a.delay){
            if(!Hold)return;
            pose.SampleStaff(Camera.main);
        }
        Dispatch(a);
    }
    public void Dispatch(Strike a){
        while(act==a&&emitted<a.count&&age>=wind+emitted*a.delay)DuelHits.Fire(this,a,emitted++);
        if(age>=wind+a.live+Recovery(a)){
            combo=slot==-1?rules.combo:0;act=null;
        }
    }
    public void Guard(bool held){
        if(!w)return;
        if(held&&Free&&!v.guard){
            if(!v.Raise(w)&&arm==1&&v.mp<w.shieldOpen)Tell("法力不足");
        }else if(!held&&v.guard){bool fire=v.precision;v.Lower(w);if(fire)Begin(-2);}
    }
    void CloseMenus(){
        wheel?.Close();bag=false;
        if(inv.page!=ValeJourney.Page.World)inv.Show(ValeJourney.Page.World);
    }
    public void ResetFighter(){
        CloseMenus();
        Cancel();rush=freeze=shake=swap=message=0;grazed=false;
        v.Reset();shots.Clear();motor.ResetMotion();
        var b=motor.body;b.enabled=false;transform.position=SummitMotion.SafeHome(b,new V(0,.11f,-8));b.enabled=true;
        fx.pixels.Play("heal-aoe",transform.position,.58f,.93f);
    }
    void Update(){
        if(Time.timeScale<=0)return;
        var k=Keyboard.current;var mouse=Mouse.current;if(k==null||mouse==null){Flush();wheel.Close();return;}
        float dt=Time.deltaTime;
        if(k.f3Key.wasPressedThisFrame)debug=!debug;
        if(k.tKey.wasPressedThisFrame&&v.hp<=0){ResetFighter();return;}
        if(v.hp<=0){wheel.Close();return;}
        if(Hold||dt<=0)return;
        var input=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)).normalized;
        bool overUI=DuelHUD.OverPanel(this,Camera.main,mouse.position.ReadValue());
        if(!wheel.open&&!bag&&!inv.Locked)Capture(k,mouse,input,overUI);
        if(overUI&&pending>=-1)pending=Empty;
        if(k.rKey.wasPressedThisFrame&&!bag&&!wheel.open&&!WaitingDodge){
            Flush();wheelUntil=Time.unscaledTime+rules.equipBuffer;
        }
        bool deferredWheel=wheelUntil>=Time.unscaledTime&&Free&&!v.guard&&freeze<=0;
        if(wheel.open||deferredWheel){
            if(wheel.Input(k,mouse,deferredWheel)){
                Flush();
                if(freeze>0)freeze-=Time.unscaledDeltaTime;
                else if(wheel.open)Advance(dt);
                return;
            }
        }
        if(freeze>0){if(dt>0)freeze-=Time.unscaledDeltaTime;return;}
        var cam=Camera.main;var ray=cam.ScreenPointToRay(mouse.position.ReadValue());
        if(arm==1){
            if(!staff.Aim(cam,mouse.position.ReadValue())){
                if(act!=null&&emitted==0){Cancel();Tell("施法已取消");}
                if(pending>=-1)pending=Empty;
            }else{
                V to=V.ProjectOnPlane(point-transform.position,V.up);
                if(to.sqrMagnitude>.00001f)aim=to.normalized;
                if(act!=null&&emitted==0&&act.kind!=ArtKind.Frost){
                    locked=aim;
                    if(act.kind==ArtKind.Bolt)goal=point;
                }
            }
        }else if(new Plane(V.up,transform.position+V.up*rules.arcHeight).Raycast(ray,out var t)){
            var diff=V.ProjectOnPlane(ray.GetPoint(t)-transform.position,V.up);
            if(diff.sqrMagnitude>.001f){
                var dir=diff.normalized;
                aim=dir;
                if(act!=null&&age<wind&&emitted==0&&act.kind!=ArtKind.Frost)
                    locked=aim;
                var floor=new Plane(V.up,Vector3.zero);
                if(floor.Raycast(ray,out var at))point=transform.position+V.ClampMagnitude(ray.GetPoint(at)-transform.position,14);
                point.y=.04f;
            }
        }
        if(bag||inv.Locked){Flush();Advance(dt);motor.Step(Vector2.zero,false,false,false,aim,dt);return;}
        if(Free&&!v.guard){
            if(!bag&&(k.bKey.wasPressedThisFrame||k.iKey.wasPressedThisFrame)){Flush();bag=true;inv.Show(ValeJourney.Page.Bag);return;}
            if(k.eKey.wasPressedThisFrame){
                int pick=InteractionTarget();
                if(pick==Shrine){v.Reset();sounds.Play("cast",.21f);fx.pixels.Play("heal-aoe",transform.position,.66f,1.12f);fx.Emit(fx.palette.marks[2],transform.position+V.up*.06f,V.zero,3,3,new Color(.38f,1,.62f),.8f,0,true,45);Tell("状态已恢复");}
                else if(pick>=0)Pickup(pick);
                else if(cast)cast.Interact();
            }
            ApplyQueuedWeapon();
        }
        bool dodge=Consume(mouse.rightButton.isPressed);
        Advance(dt,k.qKey.isPressed);
        if(dodge){grazed=false;sounds.Play("cloak",.14f,1.08f,.1f);}
        if(dodge&&evadeVector.sqrMagnitude>.01f)input=evadeVector;
        float factor=v.lockTime>0?0:act!=null?(age>=wind+act.live?.88f:Max(.38f,act.move)):v.guard?w.guardSpeed:1;
        motor.distance=w?w.roll:baseRoll;motor.cooldown=w?w.rollLock:baseRollLock;
        motor.Step(input*factor,k.shiftKey.isPressed,false,dodge,aim,dt,rush>0?rules.vitalSpeed:1);
    }
}
