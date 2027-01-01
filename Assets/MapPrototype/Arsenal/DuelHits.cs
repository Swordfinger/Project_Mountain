using UnityEngine;
using V=UnityEngine.Vector3;
using static ArtKind;
public static class DuelHits {
 public static void Fire(DuelHero h,Strike a,int i){
    var r=h.rules;var fx=h.fx;V p=h.transform.position,d=h.locked,o=p+V.up*r.arcHeight;
    int damage=Mathf.RoundToInt(a.damage*h.boost);
    Color tint=h.w.tint;
    if(h.arm==1&&!h.staff.Release(a,damage))return;
    h.sounds.Release(a,i,h.stabbing);
    bool once=a.kind==Crack;
    void Area(V center,float reach,float degrees,bool frost=false){
        foreach(var e in h.enemies){
            if(!e.Alive||once&&h.wave.Contains(e))continue;
            V diff=e.transform.position-center;diff.y=0;
            if(diff.magnitude>reach||V.Angle(d,diff)>degrees*.5f)continue;
            if(Physics.Linecast(o,e.transform.position+V.up,1<<8))continue;
            e.Strike(damage,a.posture,diff.normalized,a.knock,p-e.transform.position,h.stabbing,1,frost);
            if(once)h.wave.Add(e);

        }
    }
    void Launch(V dir){
        h.shots.Fire(a,o,dir,damage);
    }
    if(h.stabbing){
        if(i==0){fx.pixels.Cut("dagger-flurry",p,d,r.daggerStab,.34f);Area(p,r.daggerStab,r.stabAngle);fx.Ray(o,o+d*r.daggerStab,Color.white,1.8f);}
        return;
    }
    switch(a.kind){
        case Bolt:case Beam:break;
        case Knife:case Pierce:case Back:case Rain:case Fan:
            var shotDir=Quaternion.AngleAxis(a.spread*i,V.up)*d;
            Launch(shotDir);
            if(i==0&&a.kind==Fan)fx.pixels.Play("spin-slash",p,1.21f,.5f,.89f);
            if(i==0&&a.kind==Pierce)fx.pixels.Cut("thrust",p,d,2,.3f,.92f);
            if(i==0&&a.kind==Rain)fx.pixels.Cut("dagger-flurry",p,d,2.26f,.62f,.88f);
            fx.Scatter(o,shotDir,a.kind==Pierce?Color.red:Color.white,a.count>=7?1:3);
            if(a.kind==Back)h.pose.Ghost();break;
        case Frost:
            Area(h.goal,a.reach,360,true);
            fx.Frost(h.goal,a.reach);
            fx.Emit(r.ring,h.goal,V.zero,a.reach*2,a.reach*2,DuelFX.ice,.8f,0,true);break;
        case Pulse:
            fx.pixels.Play("mana-burst",p,1.18f,.63f,.79f,width:a.reach*25/63);
            Area(p,a.reach,360);fx.Slash(p,d,a.reach,tint,360);fx.Emit(fx.palette.marks[7],p+V.up*.12f,V.zero,a.reach*2,a.reach*2,tint,.48f,0,true);break;
        case Crack:
            V s=p+d*((i+1)*a.reach/a.count);
            if(!Physics.Linecast(o,s+V.up,1<<8)){fx.Spike(s,i);fx.Ray(s-d*(a.reach/a.count)+V.up*.04f,s+V.up*.04f,tint,1.26f);Area(s,1.5f,360);}break;
        case Moon:
            if(i==a.count-1)Launch(d);
            else{fx.pixels.Cut("sword-slash",p,d,3,.26f,.87f);fx.Slash(p,d,3,tint,130,i%2==1);Area(p,3,a.arc);h.pose.Ghost();}break;
        default:
            Area(p,a.reach,a.arc);
            fx.Slash(p,d,a.reach,tint,a.arc,h.chain==1||i==1);
            var px=fx.pixels;
            float reach=Physics.Raycast(o,d,out var block,a.reach,1<<8)?block.distance:a.reach;
            switch(a.kind){
                case Slam:
                    if(h.court)h.court.FlashAt(p+d*(reach*.68f),DuelFX.amber,6*h.boost,5.4f,.53f);
                    px.Play("heavy-cleave",p+d*(reach*.61f),1.2f,.69f,1,d,30,0);
                    px.Play("sundering",p+d*(reach*.69f),.57f+.18f*(h.boost-1),.5f,.84f);
                    h.look.dust.Emit(6);break;
                case Cut:
                    px.Cut(h.arm==0?"sun-cut":"tide-cut",p,d,reach,h.arm==0?.56f:.38f);break;
                case Lift:px.Play("uppercut",p+d*reach*.39f+V.up*.8f,.86f,.46f,.94f,d,0,26);break;
                case Spin:px.Play("spin-slash",p,1.56f,.59f,width:a.reach*25/53);break;
                case Draw:px.Cut("tide-cut",p,d,reach,.4f);break;
                case Cross:if(i==0)px.Cut("double-slash",p,d,reach,.51f);break;
                case Slip:px.Play("scythe-reap",p,1.21f,.58f,.91f,width:reach*25/53);break;
            }
            if(a.kind==Draw||a.kind==Cross||a.kind==Lift){

                V axis=a.kind==Draw?d:a.kind==Lift?(d+V.up).normalized:(d+V.up*(i==0?.83f:-.83f)).normalized;
                V pivot=o+d*(a.reach*.56f);
                fx.Filament(pivot-axis*a.reach*.53f,pivot+axis*a.reach*.53f,tint,.83f,.29f);
                fx.Emit(fx.palette.marks[0],pivot,V.zero,1.26f,1.26f,tint,.25f,45);h.pose.Ghost();
            }break;
    }
 }
}
