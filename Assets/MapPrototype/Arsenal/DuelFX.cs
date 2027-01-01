using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
[DefaultExecutionOrder(230)]
public class DuelFX:MonoBehaviour {
    public DuelRules rules;
    class Puff {public SpriteRenderer sr;public V start,end,size;public float left,life,turn,spin;public Color color;public bool floor;}
    Puff[] pool;int next;
    public static Color ice=>new Color(.25f,.78f,1.5f);
    public static Color amber=>new Color(1.5f,.54f,.055f);
    public static Color violet=>new Color(.65f,.25f,1.5f);
    public SpriteRenderer Make(string label,Sprite s,Transform parent){
        var go=new GameObject(label);go.transform.SetParent(parent,false);var r=go.AddComponent<SpriteRenderer>();r.sharedMaterial=rules.ink;r.sprite=s;return r;
    }
    void Awake(){
        palette=Instantiate(Resources.Load<ArsenalPalette>("ArsenalPalette"),transform);
        ribbons=new CutRibbons(this);
        pool=new Puff[rules.pool*3];
        for(int i=0;i<pool.Length;i++){var r=Make("Fleck",null,transform);r.enabled=false;pool[i]=new Puff{sr=r};}
    }
    public void Emit(Sprite sprite,V p,V d,float w,float h,Color c,float life=.3f,float rot=0,bool ground=false,float spin=0,float delay=0){
        var b=pool[next++%pool.Length];b.sr.sprite=sprite;b.sr.enabled=true;b.start=p;b.end=p+d;b.life=life;b.left=life+delay;b.sr.enabled=delay<=0;
        b.color=c;b.turn=rot;b.spin=spin;b.floor=ground;b.size=new V(w,h,1);Paint(b,0);
    }
    void Paint(Puff b,float t){
        var tr=b.sr.transform;float u=1-Pow(1-t,2);
        tr.position=V.Lerp(b.start,b.end,u);tr.localScale=b.size*(1-.18f*t);
        var s=b.sr.sprite;
        if(s==Mark(1)){
            float grow=SmoothStep(.04f,1,t*4)*SmoothStep(0,1,(1-t)*3);
            tr.localScale=b.size*grow;tr.position+=V.up*(b.size.y*grow*.53f);
        }
        if(s==Mark(7))tr.localScale=b.size*Lerp(.22f,1,u);
        if(s==Mark(2)||s==Mark(6))tr.localScale=b.size;
        tr.rotation=(b.floor?Quaternion.Euler(90,0,0):Camera.main.transform.rotation)*Quaternion.Euler(0,0,b.turn+t*b.spin);
        var c=b.color;c.a*=SmoothStep(0,1,(1-t)*1.65f);b.sr.color=c;
    }
    void Update(){
        active=0;foreach(var b in pool)if(b.left>0){active++;b.left-=Time.deltaTime;if(b.left<=0)b.sr.enabled=false;else if(b.left<=b.life){b.sr.enabled=true;Paint(b,1-b.left/b.life);}}
    }
    [System.NonSerialized] public PixelBursts pixels;
    public ArsenalPalette palette;
    public DuelHero hero;
    public Strike preview;
    CutRibbons ribbons;
    float gather;
    public int realImpacts,active;
    Sprite Mark(int i)=>palette.marks[i];
    void OnDestroy(){ribbons?.Dispose();}
    void LateUpdate(){
        if(!hero)return;
        ribbons.Render(hero,Time.deltaTime,preview);
        if(hero.act==null||hero.age>=hero.wind||hero.Hold&&hero.arm!=1)return;
        gather-=Time.deltaTime;if(gather>0)return;gather=.058f;
        V core=hero.pose.tip.position;
        var c=hero.arm==1?hero.w.CrystalColor:hero.w.tint;
        V offset=Random.onUnitSphere*(.34f+.38f*hero.age/hero.wind);
        Emit(Mark(0),core+offset,-offset,.24f,.24f,c,.19f);
        Emit(Mark(3),core,V.zero,1,1,c*.7f,.15f);
    }
    public void Prepare(DuelHero h,Strike a){
        var p=h.transform.position;var tint=h.w.tint;
        if(a.kind==ArtKind.Slam)h.sounds.Play("shimmer",.12f,1.19f,.3f);
        if(a.kind==ArtKind.Slip||a.kind==ArtKind.Back)pixels.Play("blink-out",p,.98f,.4f,.83f);
        if(h.arm==1&&a.kind!=ArtKind.Bolt&&a.kind!=ArtKind.Beam)pixels.Play("rune-circle",p,.69f,h.wind+.16f,.8f,follow:h.transform);
        if(h.arm!=1)Emit(Mark(3),h.pose.hand.position,V.zero,.64f,.64f,tint,.14f);
        if(a.kind==ArtKind.Frost)Emit(Mark(2),h.goal+V.up*.065f,V.zero,a.reach*2,a.reach*2,new Color(.48f,.84f,1,.61f),h.wind+.68f,0,true,64);
        if(a.kind==ArtKind.Pulse||a.kind==ArtKind.Spin||a.kind==ArtKind.Fan)
            Emit(Mark(2),p+V.up*.085f,V.zero,3,3,tint,h.wind+.16f,0,true,70);
    }
    public void Impact(V p,V dir,bool weak,int damage){
        realImpacts++;
        if(hero.court)hero.court.FlashAt(p,weak?new Color(.43f,1,.84f):hero.w?hero.w.tint:amber,
            weak?5.6f:damage>=95?4:1.82f,weak?4.6f:3.27f,weak?.32f:.197f);
        var c=weak?new Color(1,.21f,.11f):damage>=95?amber:ice;
        bool heavy=weak||damage>=95;
        pixels.Play(heavy?"crit-hit":"hit-spark",p,weak?1.07f:heavy?.81f:.7f,
                    heavy?.46f:.27f,1,dir,0,heavy?26:20);
        if(heavy)Scatter(p,dir,c,weak?5:3);
    }
    public void Scatter(V p,V d,Color tint,int count){
        for(int i=0;i<count;i++){
            V v=Quaternion.AngleAxis(Random.Range(-38,38),V.up)*d*Random.Range(.55f,1.66f)+V.up*Random.Range(.09f,.8f);
            Emit(Mark(6),p,v,Random.Range(.28f,.72f),.075f,i%3==0?Color.white:tint,.17f+i*.021f,Atan2(v.z,v.x)*Rad2Deg,true);
        }
    }
    public void Slash(V p,V dir,float len,Color c,float span,bool back=false){
        if(c==Color.white)c=new Color(.55f,.81f,1);
        ribbons.Strike(p,dir,len,c,span,back);
        for(int i=0;i<6;i++){
            V outwards=Quaternion.AngleAxis(span*(i/6f-.42f),V.up)*dir;
            V q=p+outwards*len*.85f;
            if(Physics.Linecast(p+V.up,q+V.up,1<<8))continue;
            V drift=V.Cross(V.up,outwards)*(back?-1:1);
            Emit(Mark(0),q+V.up*.76f,drift*.64f,.18f,.33f,i%3==0?Color.white:c,.19f+i*.012f);
            if(i%3==0)Emit(Mark(5),q+V.up*.12f,drift*.44f,.86f,.35f,new Color(.85f,.61f,.4f,.28f),.41f);
        }
    }
    public void Frost(V center,float radius){
        if(hero.court)hero.court.FlashAt(center,ice,6.5f,radius*1.61f,.76f);
        Emit(Mark(7),center+V.up*.08f,V.zero,radius*2,radius*2,ice,.61f,0,true);
        pixels.Play("frost-nova",center+V.up*.08f,1.4f,.98f,width:radius*25/104);
        pixels.Play("snowflake-burst",center,.76f,.73f,.76f);
        for(int i=0;i<9;i++){
            var d=Quaternion.Euler(0,40*i+5,0)*V.forward;
            var pos=center+d*radius*.78f;
            if(Physics.Linecast(center+V.up,pos+V.up,1<<8))continue;
            Emit(Mark(1),pos,V.zero,.36f,.62f+.16f*(i%3),new Color(.56f,.88f,1,.8f),.57f,-d.x*25,false,0,.067f+.023f*(i%3));
        }
    }
    public void Spike(V p,int step){
        if(hero.court)hero.court.FlashAt(p,amber,3.45f,2.72f,.28f);
        pixels.Play("earth-spike",p,.60f+.24f*(step%3)*.5f,.63f+.018f*step,width:.56f);
        Emit(Mark(4),p+V.up*.06f,V.zero,2.36f,.85f,amber,.55f,0,true);
    }
    public void Filament(V from,V to,Color tint,float width,float life){
        var cam=Camera.main.transform;
        V line=cam.InverseTransformDirection(to-from);
        var length=new Vector2(line.x,line.y).magnitude;
        float angle=Atan2(line.y,line.x)*Rad2Deg;
        Emit(Mark(6),(from+to)*.5f,V.zero,length,width,tint,life,angle);
        Emit(Mark(6),(from+to)*.5f,V.zero,length,width*.29f,Color.white,life*.83f,angle);
    }
    public void Ray(V from,V to,Color c,float width,float life=.26f){
        V d=to-from;float angle=Atan2(d.z,d.x)*Rad2Deg;
        var mid=(from+to)*.5f;
        Emit(Mark(6),mid,V.zero,d.magnitude,width*.37f,c,life,angle,true);
        Emit(Mark(6),mid+V.up*.012f,V.zero,d.magnitude,width*.096f,Color.white,life*.9f,angle,true);
    }
}
