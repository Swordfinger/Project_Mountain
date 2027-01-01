using UnityEngine;
using V=UnityEngine.Vector3;
[DefaultExecutionOrder(26)]
public class MissilePool:MonoBehaviour {
    public DuelHero hero;
    public int launched,impacts,misses,walls,peak;
    public class Shot {
        public SpriteRenderer sr,streak,pixel;public SphereCollider col;
        public V p,dir,attacker;public float life,speed,radius;public int damage;public bool knife,live;
        public Color tint;public Strike spec;public ArenaFoe owner;
    }
    [System.NonSerialized] public Shot[] pool;
    readonly RaycastHit[] buffer=new RaycastHit[32];
    Material orb,original;
    MaterialPropertyBlock block;
    int gem;
    void OnDestroy(){if(orb)Destroy(orb);}
    public void Init(DuelHero h){
        hero=h;pool=new Shot[h.rules.pool];
        orb=new Material(Resources.Load<Shader>("CrystalOrb"));
        block=new MaterialPropertyBlock();
        gem=Shader.PropertyToID("_Gem");
        for(int i=0;i<pool.Length;i++){
            var s=pool[i]=new Shot();s.sr=h.fx.Make("Projectile",null,transform);s.col=s.sr.gameObject.AddComponent<SphereCollider>();
            s.streak=h.fx.Make("Slipstream",null,transform);s.streak.enabled=false;
            s.col.isTrigger=true;s.col.enabled=s.sr.enabled=false;s.sr.gameObject.layer=2;
        }
    }
    public void Fire(Strike spec,V pos,V dir,int damage,ArenaFoe owner=null,Color? crystal=null){
        foreach(var s in pool)if(!s.live){
            s.live=s.col.enabled=s.sr.enabled=true;launched++;s.p=pos;s.attacker=owner?owner.transform.position:hero.transform.position;s.dir=dir.normalized;s.spec=spec;s.damage=damage;s.owner=owner;
            bool moon=!owner&&spec.kind==ArtKind.Moon;
            s.knife=!owner&&!moon&&spec.kind!=ArtKind.Bolt;
            s.life=owner?owner.data.range:spec.reach;s.speed=owner?hero.rules.enemyShot:spec.speed;
            s.radius=s.knife?hero.rules.knifeRadius:moon?hero.rules.moonRadius:hero.rules.boltRadius;
            s.tint=owner?Color.red:moon?DuelFX.ice:s.knife?(spec.kind==ArtKind.Pierce?new Color(1,.38f,.18f):spec.kind==ArtKind.Back?DuelFX.violet:Color.white):crystal??hero.w.CrystalColor;
            s.sr.sprite=s.knife?hero.cast.Dart(0):moon?hero.rules.moon:hero.rules.orb;
            s.sr.sortingOrder=s.knife?3:1;
            s.sr.color=s.knife?Color.white:s.tint*1.65f;
            float scale=s.knife?(spec.kind==ArtKind.Pierce?1.12f:.82f):moon?2.85f:1.1f;s.sr.transform.localScale=V.one*scale;s.col.radius=s.radius/scale;
            s.sr.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(V.down,dir));
            s.streak.sprite=hero.fx.palette.marks[6];s.streak.color=s.tint;
            s.streak.transform.rotation=Quaternion.Euler(90,0,0)*Quaternion.Euler(0,0,Mathf.Atan2(dir.z,dir.x)*Mathf.Rad2Deg);
            s.streak.enabled=false;return;
        }
    }
    public void Clear(){foreach(var s in pool)End(s);}
    void LateUpdate(){
        foreach(var s in pool)if(s.live){
            var p=hero.fx.pixels;
            if(s.owner){
                p.Loop(ref s.pixel,"foe-disc",s.p,.61f,1,s.dir);
                s.pixel.color=new Color(1,.65f,.46f,1);
            }else if(s.knife){
                float dist=Mathf.Max(0,s.spec.reach-s.life);
                s.sr.sprite=hero.cast.Dart(dist);
                s.sr.sortingOrder=3;
                if(dist>.05f)p.Loop(ref s.pixel,"bullet-tracer",s.p-s.dir*.12f,
                    s.spec.kind==ArtKind.Pierce?.96f:.61f,.93f,s.dir,width:Mathf.Min(3,dist)*25/151);
            }else if(s.spec.kind==ArtKind.Moon)p.Loop(ref s.pixel,"energy-disc",s.p,.94f,.96f,s.dir);
            else{
                s.sr.transform.rotation=Camera.main.transform.rotation;
                p.Loop(ref s.pixel,"arcane-orb",s.p,.345f,1,default,0,52);
                if(s.pixel.sharedMaterial!=orb){
                    original=s.pixel.sharedMaterial;
                    s.pixel.sharedMaterial=orb;
                    block.Clear();
                    block.SetColor(gem,s.tint);
                    s.pixel.SetPropertyBlock(block);
                }
                s.sr.color=Color.Lerp(s.tint,Color.white,.35f)*1.45f;
            }
        }
    }
    void End(Shot s){
        if(s.pixel){
            s.pixel.enabled=false;
            if(s.pixel.sharedMaterial==orb){
                s.pixel.SetPropertyBlock(null);
                s.pixel.sharedMaterial=original;
            }
        }
        s.live=s.sr.enabled=s.col.enabled=s.streak.enabled=false;
    }
    void Update(){if(!hero.Hold&&hero.freeze<=0)Advance(Time.deltaTime);}
    // The aim preview and the flying projectile use the very same radius, filters
    // and first contact. The preview never steers the shot or marks a hit.
    public bool Trace(V start,V direction,float radius,float range,bool hostile,
                      out float distance,out ArenaFoe target,out bool hitHero){
        int n=Physics.SphereCastNonAlloc(start,radius,direction,buffer,range,~(1<<2),QueryTriggerInteraction.Ignore);
        distance=range;target=null;hitHero=false;
        bool found=false;
        for(int i=0;i<n;i++){
            var hit=buffer[i];
            if(found&&hit.distance>=distance)continue;
            bool player=hit.collider.transform.IsChildOf(hero.transform);
            var foe=hit.collider.GetComponent<ArenaFoe>();
            if(player&&!hostile||foe&&hostile)continue;
            found=true;distance=hit.distance;target=foe;hitHero=player;
        }
        return found;
    }
    public void Advance(float dt){
        if(dt<=0)return;
        int used=0;
        foreach(var s in pool)if(s.live){
            used++;float step=Mathf.Min(s.life,s.speed*dt);
            if(Trace(s.p,s.dir,s.radius,step,s.owner,out float best,out var target,out bool hitHero)){
                if(hitHero){hero.Receive(s.p-s.dir,s.damage,s.owner.data.power,true);impacts++;}
                else if(target){
                    target.Strike(s.damage,s.spec.posture,s.dir,s.spec.knock,s.attacker-target.transform.position,s.knife,s.spec.weak);impacts++;
                }else{
                    walls++;
                    hero.fx.pixels.Play("hit-spark",s.p+s.dir*best,.39f,.19f,.62f,-s.dir,0,20);
                }
                End(s);continue;
            }
            s.p+=s.dir*step;s.sr.transform.position=s.p;s.life-=step;
            float length=Mathf.Min(1.68f,(s.owner?s.owner.data.range:s.spec.reach)-s.life);
            s.streak.enabled=!s.knife;
            s.streak.transform.position=s.p-s.dir*length*.46f;
            s.streak.transform.localScale=new V(length,s.knife?.29f:.68f,1);
            if(s.life<=0){misses++;End(s);}
        }
        peak=Mathf.Max(peak,used);
    }
}
