using UnityEngine;
public class DuelVitals {
    public float hp,mp,st,posture,regen,parryLock,blockAge,immune,counter,lockTime,recoil,hitFlash;
    public bool guard,precision,broken,deflected;
    public string last="就绪";
    readonly DuelRules r;
    public DuelVitals(DuelRules data){r=data;Reset();}
    public void Reset(){hp=r.hp;st=r.st;mp=r.mp;posture=r.posture;guard=precision=broken=deflected=false;immune=counter=lockTime=parryLock=regen=hitFlash=recoil=blockAge=0;last="就绪";}
    public bool Spend(float stamina,float mana){
        if(st<stamina||mp<mana){last=st<stamina?"耐力不足":"法力不足";return false;}
        st-=stamina;mp-=mana;regen=r.delay;return true;
    }
    public bool Perfect(WeaponDefinition w)=>guard&&w&&w.index==3&&blockAge>=w.start&&blockAge<w.start+w.perfect&&!deflected;
    public bool Raise(WeaponDefinition w){
        if(!w||hp<=0||guard||lockTime>0||parryLock>0)return false;
        if(w.index==1&&!Spend(0,w.shieldOpen))return false;
        deflected=false;blockAge=0;guard=true;precision=w.index==2;return true;
    }
    public void Lower(WeaponDefinition w){
        if(!guard)return;
        guard=precision=false;parryLock=w.release;
    }
    public void Break(){
        guard=precision=false;broken=true;counter=0;lockTime=r.shatter;last="防御崩溃";
    }
    public void Advance(float dt,WeaponDefinition w,bool busy){
        immune=Mathf.Max(0,immune-dt);lockTime=Mathf.Max(0,lockTime-dt);counter=Mathf.Max(0,counter-dt);parryLock=Mathf.Max(0,parryLock-dt);
        recoil=Mathf.Max(0,recoil-dt);hitFlash=Mathf.Max(0,hitFlash-dt);regen-=dt;
        if(lockTime<=0)broken=false;
        if(guard){
            blockAge+=dt;
            if(w&&w.index==1){mp=Mathf.Max(0,mp-w.drain*dt);regen=r.delay;if(mp<=0)Break();}
        }else if(!busy&&regen<=0&&hp>0){
            st=Mathf.Min(r.st,st+dt*r.spirit);mp=Mathf.Min(r.mp,mp+dt*r.mana);posture=Mathf.Min(r.posture,posture+dt*r.poise);
        }
    }
    public string Resolve(WeaponDefinition w,float dot,int damage,float force,bool canParry,bool slip){
        if(hp<=0)return "倒地";
        if(immune>0)return last="无敌";
        if(slip&&canParry&&dot>0)return last="无影返";
        regen=r.delay;
        if(guard&&w&&w.index==1){
            float absorbed=Mathf.Min(damage,mp/w.perDamage);mp=Mathf.Max(0,mp-absorbed*w.perDamage);
            recoil=r.hit;
            if(mp>0)return last="护盾吸收";
            hp=Mathf.Max(0,hp-(damage-absorbed));Break();return last="护盾破碎";
        }
        if(guard&&w&&!precision&&dot>=Mathf.Cos(w.facing*Mathf.Deg2Rad)){
            if(canParry&&Perfect(w)){
                deflected=true;counter=w.counter;immune=w.immune;return last="精准见切";
            }
            st=Mathf.Max(0,st-force*w.blockCost);recoil=r.hit;
            if(st<=0){Break();return last;}
            if(w.index==0)counter=w.counter;
            return last="正面格挡";
        }
        hp=Mathf.Max(0,hp-damage);posture=Mathf.Max(0,posture-force);
        guard=precision=false;counter=0;hitFlash=r.hit;lockTime=r.hit;
        if(posture<=0){Break();posture=r.posture;return last="架势崩溃";}
        return last="受击  −"+damage;
    }
}
