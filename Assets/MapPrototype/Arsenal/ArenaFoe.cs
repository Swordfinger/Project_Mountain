using UnityEngine;
using V=UnityEngine.Vector3;
[DefaultExecutionOrder(25)]
public class ArenaFoe:MonoBehaviour {
    const float FacingLimit=.3f;
    public static readonly float HalfArc=Mathf.Acos(FacingLimit)*Mathf.Rad2Deg;
    ThreatGuide threat;
    public bool TelegraphVisible=>threat!=null&&threat.Visible;
    public int type;
    public DuelHero hero;
    public SpriteRenderer art,mark;
    public SphereCollider zone;
    public FoeStats data;
    public float hp,poise,exposed,slow,stun,wind,cool,flash,number,dead;
    public int loss,hits;public bool critical;
    public int SequenceDamage {get;private set;}
    public int SequenceHits {get;private set;}
    public bool SequenceVital {get;private set;}
    public float DamageTrail {get;private set;}
    public V home,aim;
    public bool Alive=>hp>0;
    static readonly V[] sides={V.back,V.right,V.forward,V.left};
    static readonly string[] names={"南","东","北","西"};
    VitalArc arc;
    int side;
    float refresh;
    public int Breaks {get;private set;}
    public V Side=>sides[side];
    public string Direction=>names[side];
    public bool Weak=>Alive&&refresh<=0;
    public bool VisibleVital=>Weak&&hero.v.hp>0&&hero.w&&(hero.transform.position-transform.position).sqrMagnitude<81;
    public bool Aligned=>Matches(hero.transform.position-transform.position);
    public bool Matches(V source){
        source.y=0;
        return Weak&&source.sqrMagnitude>.0001f&&V.Dot(source.normalized,Side)>=.7071067f;
    }
    public void Strike(int damage,float posture,V pushDirection,float knock,V fromTarget,
                       bool knife=false,float precision=1,bool frost=false){
        if(!Alive)return;
        bool weak=Matches(fromTarget);
        if(weak){
            float mult=knife?data.weakScale*precision:hero.rules.vitalBonus;
            damage=Mathf.RoundToInt(damage*mult);
            Breaks++;refresh=hero.rules.vitalWait;exposed=0;
            hero.RewardVital();
            hero.fx.pixels.Play("break-flash",transform.position+Side*data.body+V.up*.25f,.74f,.43f);
        }
        if(frost)hero.fx.pixels.Play("frost-splinter",transform.position+V.up*.75f,.51f,.39f,.9f);
        else if(knife&&!weak)hero.fx.pixels.Play("steel-chip",transform.position+V.up,.44f,.22f,.91f,pushDirection);
        Hurt(damage,posture,pushDirection,knock,weak,frost);
    }
    void LateUpdate(){
        if(arc==null)return;
        threat?.Update();
        bool show=VisibleVital;
        arc.Show(Side,data.body+.22f,Aligned,show);
        mark.enabled=show&&Aligned;
        if(mark.enabled){
            mark.transform.position=transform.position+Side*(data.body+.22f)*1.14f+V.up*.14f;
            mark.transform.rotation=Quaternion.Euler(90,0,0);
            mark.sortingOrder=-1;mark.color=new Color(.56f,1,.86f);
        }
    }
    void OnDestroy(){arc?.Dispose();threat?.Dispose();}

    SpriteRenderer ailment,warning;
    CharacterController mover;V push;
    void Start(){mover=GetComponent<CharacterController>();home=transform.position;arc=new VitalArc(transform,hero.rules.ink);if(type>=2)threat=new ThreatGuide(this);ResetTarget();}
    public void ResetTarget(){
        if(!mover)mover=GetComponent<CharacterController>();
        mover.enabled=false;transform.position=SummitMotion.SafeHome(mover,home);mover.enabled=true;art.enabled=true;
        aim=V.zero;side=type%4;refresh=0;exposed=hero.rules.vitalCycle;zone.enabled=mark.enabled=false;
        number=0;critical=false;loss=0;hp=DamageTrail=data.hp;SequenceDamage=SequenceHits=0;SequenceVital=false;poise=data.posture;wind=slow=stun=dead=flash=0;cool=data.recovery;push=V.zero;
    }
    void Hurt(int damage,float posture,V dir,float knock,bool weak,bool frost=false){
        if(!Alive)return;
        if(number<.32f){SequenceDamage=SequenceHits=0;SequenceVital=false;}
        hits++;critical=weak;loss=damage;number=.72f;
        float before=hp;
        hp=Mathf.Max(0,hp-damage);
        SequenceDamage+=Mathf.RoundToInt(before-hp);
        SequenceHits++;
        SequenceVital|=weak;
        poise-=posture;flash=.14f;if(type!=0)push=dir*knock*8;
        if(frost)slow=data.slowTime;
        if(poise<=0){stun=hero.rules.stun;wind=0;poise=data.posture;if(data.onStagger&&Weak)exposed=Mathf.Max(exposed,data.weakDuration);}
        if(hp<=0){hero.fx.pixels.Play("poof",transform.position,1,.68f);wind=0;dead=hero.rules.respawn;mover.enabled=false;art.enabled=false;zone.enabled=false;}
        hero.fx.Impact((transform.position+V.up+(weak?Side*data.body*.62f:V.zero))-Camera.main.transform.forward*.74f,dir,weak,damage);
        hero.sounds.StrikeSound(weak,damage>=95,type==0);
        if(hp<=0)hero.sounds.Play("fall",.42f);
        hero.StopHit(damage>=95||weak);
        hero.v.last=(weak?"破绽 × ":"命中 ")+damage;
    }
    public void Warn(){
        wind=data.wind;aim=V.ProjectOnPlane(hero.transform.position-transform.position,V.up).normalized;
        if(data.onCast&&type==6&&Weak)exposed=Mathf.Max(exposed,data.wind);
        hero.sounds.Play("tell",.18f,type==5?.69f:type==6?1.33f:.87f,.12f);
    }
    public void Impact(){
        var d=V.ProjectOnPlane(hero.transform.position-transform.position,V.up);
        bool ok=d.magnitude<data.range&&V.Dot(d.normalized,aim)>FacingLimit;
        if(type==6){hero.sounds.Play("bolt",.16f,.66f);hero.cast.EnemyCast(this);}
        else{
            hero.sounds.Play("slash",.18f,.76f);
            hero.fx.pixels.Cut("foe-cut",transform.position,aim,data.range,.4f);
            hero.fx.Slash(transform.position,aim,data.range,Color.red,2*HalfArc);
            if(ok&&!Physics.Linecast(transform.position+V.up,hero.transform.position+V.up,1<<8))hero.Receive(transform.position,data.damage,data.power,true);
        }
        if((type==5||type==4||type==3)&&data.onHeavy||!ok&&data.onWhiff)exposed=Mathf.Max(exposed,data.weakDuration);
        cool=data.recovery;
    }
    void Update(){
        float dt=hero.freeze>0&&!hero.Hold?0:Time.deltaTime;number-=dt;flash-=dt;
        if(number<.56f)DamageTrail=Mathf.MoveTowards(DamageTrail,hp,dt*data.hp*.85f);
        hero.fx.pixels.Loop(ref warning,Alive&&type==6&&wind>0&&hero.v.hp>0?"rune-circle":null,transform.position,.5f,.61f);
        if(warning)warning.color=new Color(1,.18f,.15f,.79f);
        if(!Alive){
            if(ailment)ailment.enabled=false;
            mark.enabled=false;dead-=dt;
            if(dead<=0){ResetTarget();hero.fx.pixels.Play("collect-burst",home,1,.59f);}
            return;
        }
        if(!hero.Hold&&hero.v.hp>0){
            if(refresh>0){refresh-=dt;if(refresh<=0)exposed=0;}
            else if(VisibleVital)exposed-=dt;
            if(refresh<=0&&exposed<=0){
                side=(side+1)%4;refresh=0;exposed=hero.rules.vitalCycle;
            }
        }
        slow-=dt;stun-=dt;cool-=dt;
        hero.fx.pixels.Loop(ref ailment,stun>0?"stunned":slow>0?"slowed":null,
            transform.position+V.up*(stun>0?1.34f:1.65f),stun>0?.69f:.46f,.92f);
        art.transform.rotation=Camera.main.transform.rotation;
        art.color=flash>0?Color.white*2:wind>0?new Color(1,.84f,.72f):slow>0?DuelFX.ice:Color.white;
        if(hero.Hold||hero.v.hp<=0||dt<=0)return;
        if(!mover.isGrounded)SummitMotion.Move(mover,V.down*Mathf.Min(.14f,dt*3));
        if(push.sqrMagnitude>.01f){SummitMotion.Move(mover,push*dt);push*=Mathf.Exp(-8*dt);}
        if(stun>0||type==0)return;
        float rate=slow>0?hero.rules.slow:1;
        if(type==1){SummitMotion.Move(mover,V.right*(Mathf.Sin(Time.time)*data.speed*rate*dt));return;}
        V d=hero.transform.position-transform.position;d.y=0;
        if(wind>0){wind-=dt*rate;if(wind<=0)Impact();return;}
        if(d.magnitude>data.notice)return;
        if(d.magnitude>data.range*.82f)SummitMotion.Move(mover,d.normalized*dt*data.speed*rate);
        else if(cool<=0)Warn();
    }
}
