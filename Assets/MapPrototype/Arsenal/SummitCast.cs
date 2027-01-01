using UnityEngine;
using System.Collections.Generic;
using V = UnityEngine.Vector3;
using static UnityEngine.Mathf;

// Eight independent camera angles per track. A left turn keeps the sword hand, clasp and pouch on the same side.
// Both the sprite and its weapon socket are sampled from the same frame.
[DefaultExecutionOrder(190)]
public sealed class SummitCast : MonoBehaviour {
    [System.Serializable] sealed class Sheet {
        public string id = "";
        public int cell = 0, foot = 0, views = 8, cols = 16;
        public Vector2[] hands = null;
        [System.NonSerialized] public Texture2D texture;
        [System.NonSerialized] public Sprite[] frames;
    }
    [System.Serializable] sealed class Bank { public Sheet[] actors = null; }
    sealed class Walker {
        public SpriteRenderer art;
        public CharacterController motor;
        public Transform shade;
        public V home, last, face = V.back;
        public float phase, stride, greeting;
    }
    sealed class Opponent {
        public ArenaFoe foe;
        public Transform crystal;
        public bool release;
        public SpriteRenderer weapon;
        public V last;
        public float stride;
    }
    const float GreetTime=1.12f;
    readonly Walker[] locals = new Walker[7];
    readonly List<Opponent> fighters = new();
    readonly List<Sprite> owned = new();
    readonly List<SpriteRenderer> props = new();
    readonly SpriteRenderer[] wings = new SpriteRenderer[6];
    readonly Sprite[] flutter = new Sprite[3];
    readonly Sprite[] steel = new Sprite[4];
    readonly Sprite[] icons = new Sprite[4];
    readonly Sprite[] saya = new Sprite[2];
    readonly Sprite[] darts = new Sprite[4];
    public Sprite Panel {get;private set;}
    public Sprite Icon(int id)=>icons[id];
    public Sprite Sheath(bool closed)=>saya[closed?0:1];
    public Sprite Dart(float distance)=>darts[FloorToInt(distance*.95f)%4];
    Sheet[] sheets;
    Transform root, cam;
    DuelHero hero;
    ValeLook look;
    ValeJourney journey;
    AudioSource villageSound;
    int take;
    static readonly string[] cues={"select","select","select","tabby","shiba","fox","piglet"};
    public void Cue(string sound,float gain,float pitch=1){
        if(hero){hero.sounds.Play(sound,gain,pitch,.25f);return;}
        if(!villageSound){
            villageSound=gameObject.AddComponent<AudioSource>();
            villageSound.playOnAwake=false;villageSound.spatialBlend=0;
        }
        string variant=(take++%2+1).ToString();
        var clip=Resources.Load<AudioClip>("DuelSounds/"+sound+"_"+variant);
        if(clip){
            villageSound.pitch=pitch;
            villageSound.PlayOneShot(clip,gain);
        }
    }
    SpriteRenderer villageBlade;
    Material ink;
    V center;
    public Sprite Weapon(int i) => steel[i];
    static Texture2D Load(string key) => Resources.Load<Texture2D>("Summit/" + key);
    Sprite Slice(Texture2D tex, Rect rect, Vector2 pivot, float ppu){
        var s = Sprite.Create(tex,rect,pivot,ppu,0,SpriteMeshType.FullRect);
        owned.Add(s);
        return s;
    }
    public static int Blink(float t){
        t = Repeat(t,3.9f);
        return t>3.77f ? 7 : Min(6,(int)(t*1.85f));
    }
    int Facing(V d){
        var forward = V.ProjectOnPlane(cam.forward,V.up);
        return (RoundToInt(V.SignedAngle(forward,d,V.up)/45)+8)%8;
    }
    public V Pose(SpriteRenderer art,int who,int heading,int mode,int frame){
        var s = sheets[who];
        int view = (12-heading)%8;
        art.flipX = false;
        int k = (mode*s.views+view)*8+Clamp(frame,0,7);
        art.sprite=Frame(s,k);
        if(s.hands==null||s.hands.Length==0)return V.zero;
        Vector2 socket=s.hands[k];
        return new V(socket.x+.5f,socket.y-.5f,-1)/29;
    }
    Sprite Frame(Sheet s,int k){
        if(!s.texture){
            s.texture=Load(s.id);
            s.frames=new Sprite[s.cols*(s.texture.height/s.cell)];
        }
        if(!s.frames[k]){
            int n=s.cell;
            s.frames[k]=Slice(s.texture,new Rect(k%s.cols*n,s.texture.height-(k/s.cols+1)*n,n,n),
                new Vector2(.5f,1-s.foot/(float)n),29);
            s.frames[k].name=s.id+"_"+k;
        }
        return s.frames[k];
    }
    SpriteRenderer Make(string label,Sprite sprite,float scale=1){
        var g=new GameObject(label);
        g.transform.SetParent(root,false);
        var sr=g.AddComponent<SpriteRenderer>();
        sr.sharedMaterial=ink;
        sr.sprite=sprite;
        g.transform.localScale=V.one*scale;
        return sr;
    }
    void Prop(string label,float x,float z,float foot,float scale=1){
        var t=Load(label);
        var sr=Make(label,Slice(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,1-foot/t.height),32),scale);
        sr.transform.position=center+new V(x,0,z);
        SummitMotion.Market(root,label,sr.transform.position,hero);
        SummitDepth.For(this).Link(sr,sr.transform);
        props.Add(sr);
    }
    void Awake(){
        hero=GetComponent<DuelHero>();
        cam=Camera.main.transform;
        look=GetComponentInChildren<ValeLook>();
        journey=GetComponent<ValeJourney>();
        if(!GetComponent<SummitGuide>())gameObject.AddComponent<SummitGuide>();
        ink=look.body.sharedMaterial;
        var cards=SummitDepth.For(this);cards.Link(look.body,transform);
        sheets=JsonUtility.FromJson<Bank>(Resources.Load<TextAsset>("Summit/cast").text).actors;
        root=new GameObject("Mountain • roadside camp").transform;
        var arms=Load("arms");
        var cases=Load("saya");var knives=Load("darts");var panel=Load("panel");
        Panel=Sprite.Create(panel,new Rect(0,0,48,48),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(14,14,14,14));
        owned.Add(Panel);
        var iconSizes=new[]{84,72,38,64};var bottoms=new[]{0,3,7,3};
        for(int i=0;i<2;i++)saya[i]=Slice(cases,new Rect(i*48,0,48,96),new Vector2(.51f,20.5f/96),25);
        for(int j=0;j<4;j++){
            steel[j]=Slice(arms,new Rect(48*j,0,48,96),new Vector2(.51f,20.5f/96),25);
            icons[j]=Slice(arms,new Rect(48*j,bottoms[j],48,iconSizes[j]),Vector2.one*.5f,25);
            darts[j]=Slice(knives,new Rect(j*32,0,32,48),new Vector2(.5f,.5f),32);
            if(hero)hero.drops[j].GetComponentInChildren<SpriteRenderer>(true).sprite=steel[j];
        }
        if(hero)foreach(var e in hero.enemies){
            cards.Link(e.art,e.transform);
            if(e.type<2)continue;
            int w=e.type==6?1:e.type==4?2:e.type==2?3:0;
            var fighter=new Opponent{foe=e,last=e.transform.position,weapon=Make("Enemy weapon",steel[w],e.data.body*.73f)};
            if(e.type==6){
                fighter.crystal=new GameObject("CrystalEmissionPoint").transform;
                fighter.crystal.SetParent(fighter.weapon.transform,false);
                fighter.crystal.localPosition=hero.rules.arms[1].crystalOffset;
            }
            fighters.Add(fighter);
        }
        foreach(var fighter in fighters)cards.Link(fighter.weapon,fighter.foe.transform);
        if(!hero){
            villageBlade=Make("Wayfarer • bronze",steel[0],.59f);
            cards.Link(villageBlade,transform);
            gameObject.AddComponent<GroveVeil>();
        }
        center=hero?new V(0,.058f,-11.55f):new V(-4,.095f,-39);
        var positions=hero?new V[]{
            new(-3.43f,0,0),new(0,0,-.23f),new(3.52f,0,.23f),new(-5.12f,0,1.17f),
            new(-1.83f,0,1.23f),new(1.8f,0,1.34f),new(5.05f,0,.86f)
        }:new V[]{
            new(-3.45f,0,-39),new(2.79f,0,-34.2f),new(-2.5f,0,-29.45f),
            new(-1.19f,0,-39.59f),new(1.47f,0,-38.55f),new(2.25f,0,-31),new(-1.8f,0,-34.87f)
        };
        if(!hero)center=new V(0,.064f,0);
        for(int i=0;i<locals.Length;i++){
            var a=locals[i]=new Walker();
            a.art=Make(names[i],null,i<3?1:i==4?.77f:.64f);
            a.phase=i*2.37f;
            a.home=a.last=center+positions[i];
            var holder=SummitMotion.Base(root,names[i]+" • feet",a.home,false);
            holder.layer=2; // movement only, ignored by both projectile teams
            a.motor=holder.AddComponent<CharacterController>();
            a.motor.radius=i<3?.245f:.17f;// A short capsule's round cap otherwise doubles as a climbable step.
            a.motor.height=i<3?1.58f:.97f;
            a.motor.center=V.up*a.motor.height*.5f;a.motor.stepOffset=.12f;
            a.motor.minMoveDistance=0;a.motor.skinWidth=.018f;
            cards.Link(a.art,holder.transform);
            a.shade=Instantiate(look.shadow,root);
            a.shade.localScale*=i<3?1:.61f;
        }
        if(hero){
            var bases=root.gameObject.AddComponent<VillageCollisionGeometry>();
            void Plinth(string label,Transform site,float radius,float height){
                var g=SummitMotion.Base(root,label,site.position,true);
                bases.Disc(g,label,radius,-.1f,height);
            }
            Plinth("rest base",hero.shrine,.75f,1.04f);
            foreach(var rack in hero.racks)Plinth("display base",rack,.89f,.54f);
            Prop("barrel",-.97f,-.08f,29);
            Prop("pot_flowers",-4.35f,-.12f,35);
            Prop("crate_apples",2.48f,.25f,18);
            Prop("bush_pink",-4.97f,-.41f,28,1.25f);
            Prop("bush_pink",4.89f,-.42f,28,1.3f);
            Prop("street_lamp",5.75f,-.61f,121,.78f);
            Prop("street_lamp_lit",5.75f,-.61f,121,.78f);
            props[props.Count-1].sortingOrder=1;
        }else{
            Prop("pot_flowers",-4.12f,-39.41f,35);
            Prop("bush_pink",-3.7f,-40,28);
            Prop("crate_apples",-2.78f,-35.18f,18);
            Prop("barrel",3.74f,-34.31f,29);
            Prop("bush_blue",3.81f,-34.91f,28);
            Prop("pot_flowers",-3.4f,-29.43f,35);
        }
        var b=Load("moth");
        for(int i=0;i<3;i++)flutter[i]=Slice(b,new Rect(i*5,0,5,4),Vector2.one*.5f,23);
        for(int i=0;i<wings.Length;i++)wings[i]=Make("Emberwing",flutter[0]);
    }
    void LateUpdate(){
        float clock=Time.time;
        if(!hero)ShowTraveler();
        foreach(var sr in props)sr.transform.rotation=cam.rotation;
        for(int i=0;i<wings.Length;i++){
            float t=clock+i*2.77f;
            int f=(int)(t*11)%4;
            var at=center+new V((i%2==0?4:-4)+Sin(t)*1.35f,1.12f+.45f*Sin(t*2.5f),.76f+Cos(t*.86f));
            if(!hero)at=locals[i%3].home+new V(Sin(t)*1.3f,1.12f+.45f*Sin(t*2.5f),.7f+Cos(t*.86f));
            wings[i].sprite=flutter[f==3?1:f];
            wings[i].transform.SetPositionAndRotation(at,cam.rotation);
        }
        for(int i=0;i<locals.Length;i++){
            var a=locals[i];bool pet=i>=3;
            float t=clock+a.phase;
            // Stop between short patrols, turn to look at a nearby visitor.
            float phase=t*(pet?.87f:.49f);
            float u=Clamp(Sin(phase)*1.42f,-1,1);
            V at=a.home+new V(u*(pet?.67f:.34f),0,pet?.37f*u:0);
            if(!hero)at=a.home+new V(u*(pet?.46f:.24f),0,pet?.55f*u:0);
            a.greeting=Max(0,a.greeting-Time.deltaTime);
            float close=V.ProjectOnPlane(transform.position-a.last,V.up).sqrMagnitude;
            if(a.greeting>0||close<1.8f)at=a.last;
            if(close<.82f&&close>.0001f){
                V away=V.ProjectOnPlane(a.last-transform.position,V.up).normalized;
                at=V.MoveTowards(a.last,a.last+away,.88f*Time.deltaTime);
            }
            at=V.MoveTowards(a.last,at,Time.deltaTime*(pet?1.22f:.48f));
            V delta=V.ProjectOnPlane(at-a.last,V.up);
            if(Time.deltaTime>0)SummitMotion.Move(a.motor,delta+V.down*Mathf.Min(.13f,Time.deltaTime*3));
            at=a.motor.transform.position;
            at.y=Mathf.Max(at.y,a.home.y);
            V step=V.ProjectOnPlane(at-a.last,V.up);
            a.last=at;
            V toHero=V.ProjectOnPlane(transform.position-at,V.up);
            bool moving=step.sqrMagnitude>1e-9f;
            if(moving&&a.greeting<=0){a.face=step;a.stride+=step.magnitude*(pet?9:4);}
            else if(toHero.sqrMagnitude<14)a.face=toHero;
            else if(!pet)a.face=V.back;
            int frame=moving?FloorToInt(a.stride)%8:Blink(t);
            bool greet=a.greeting>0;
            float uGreeting=1-a.greeting/GreetTime;
            if(greet)frame=Clamp(FloorToInt(uGreeting*8),0,7);
            Pose(a.art,6+i,Facing(a.face),greet?2:moving?1:0,frame);
            float hop=0;
            if(greet&&i==5)hop=.29f*Sin(PI*uGreeting);
            if(greet&&i==4)hop=.075f*Max(0,Sin(PI*(uGreeting-.58f)*2.4f));
            a.art.transform.SetPositionAndRotation(at+V.up*hop,cam.rotation);
            a.art.color=new Color(1,1,1,toHero.sqrMagnitude<.8f&&toHero.z>0?.56f:1);
            a.shade.position=at;
        }
        foreach(var b in fighters)ShowFoe(b,clock);
    }
    static readonly string[] names={"药师 · 阿穗","锻匠 · 砚山","信使 · 小岚","花猫 · 麦芽","柴犬 · 栗子","灵狐 · 霁","小猪 · 桃仁"};
    static readonly string[] replies={
        "红色预警即将合拢时，按空格闪避。","等金弧变绿，从亮起的一侧攻击破绽。",
        "按 R 换兵器，右键取消。","麦芽蹭了蹭你的靴子。","栗子开心地摇起了尾巴。",
        "灵狐一闪，落下几颗微光。","桃仁朝苹果筐嗅了嗅。"
    };
    public int Nearby()=>Nearby(out _);
    public int Nearby(out float distance){
        float best=1.82f*1.82f;int found=-1;
        for(int i=0;i<locals.Length;i++){
            var pos=locals[i].last;
            float d=(pos-transform.position).sqrMagnitude;
            if(d<best){best=d;found=i;}
        }
        distance=found<0?float.PositiveInfinity:Sqrt(best);
        return found;
    }
    public string Prompt(){
        int j=Nearby();
        return j<0?"":"E  "+(j<3?"交谈  ":"抚摸  ")+names[j];
    }
    public bool Interact(){
        int j=Nearby();
        if(j<0)return false;
        var a=locals[j];
        if(a.greeting>0)return true;
        a.greeting=GreetTime;
        Cue(cues[j],j<3?.19f:.24f,j==6?1.12f:1);
        a.face=transform.position-a.last;a.face.y=0;
        if(hero){
            hero.Tell(names[j]+"    "+replies[j]);
        }else{
            string line=j==0?"出了南门沿石路走，记得看看路边的宝箱。":j==1?"村里的铁匠正在找一把剑。":j==2?"按 J 可以查看委托进度。":replies[j];
            journey.Tell(names[j]+"    "+line);
        }
        journey.motor.Combat.Pixels.Play("collect-burst",a.last+V.up*(j<3?1.58f:.65f),.46f,.55f,.83f);
        return true;
    }
    public int Outfit(){
        int n=Clamp(journey.slots[1],0,2)+(journey.slots[2]>=0?3:0);
        return n==0?0:12+n;
    }
    public Sprite Portrait(){
        var s=sheets[Outfit()];
        return Frame(s,0);
    }
    void ShowTraveler(){
        var m=journey.motor;var a=m.Combat;
        int mode=m.state switch {
            ValeMotor.Mode.Dodge=>3,ValeMotor.Mode.Hit=>4,ValeMotor.Mode.Attack=>6,_=>(int)m.state
        };
        int frame=mode==0?Blink(Time.time):mode==3?RoundToInt(m.Dodge01*7):mode==4?4:look.frame;
        var grip=Pose(look.body,Outfit(),look.direction,mode,frame);
        villageBlade.enabled=journey.slots[0]==0;
        if(!villageBlade.enabled)return;
        float hand=grip.x>=0?1:-1;
        var rest=cam.rotation*Quaternion.Euler(0,0,-hand*(mode==3?116:43));
        var dir=Quaternion.AngleAxis(Lerp(-55,52,a.Sweep),V.up)*a.Aim;
        V flat=V.ProjectOnPlane(dir,cam.forward);
        var attack=flat.sqrMagnitude<.001f?rest:Quaternion.LookRotation(cam.forward,flat);
        villageBlade.transform.SetPositionAndRotation(look.body.transform.TransformPoint(grip),Quaternion.Slerp(rest,attack,a.Pose));
        villageBlade.sortingOrder=(look.direction==0||look.direction==1||look.direction==7)&&!a.Busy?-1:1;
    }
    public void EnemyCast(ArenaFoe enemy){
        foreach(var b in fighters)if(b.foe==enemy&&b.crystal){b.release=true;return;}
    }
    void ShowFoe(Opponent b,float clock){
        var e=b.foe;
        var sr=b.weapon;
        sr.enabled=e.Alive;
        V p=e.transform.position,delta=V.ProjectOnPlane(p-b.last,V.up);
        b.last=p;
        if(!e.Alive){b.release=false;return;}
        b.stride+=delta.magnitude*4;
        bool preparing=e.wind>0,follow=e.cool>e.data.recovery-.23f&&e.aim.sqrMagnitude>.1f;
        V dir=preparing||follow?e.aim:transform.position-p;dir.y=0;
        int mode=e.stun>0||e.flash>0?3:preparing||follow?2:delta.sqrMagnitude>.000001f?1:0;
        float time=preparing?1-e.wind/e.data.wind:Clamp01((e.data.recovery-e.cool)/.23f);
        int frame=mode==3?4:mode==2?RoundToInt(preparing?time*3:4+3*time):mode==1?(int)b.stride%8:Blink(clock+e.type);
        var grip=Pose(e.art,e.type-1,Facing(dir),mode,frame);
        float side=V.Dot(dir,cam.right)<0?-1:1;
        float angle=mode==2?(preparing?Lerp(44,-19,time):Lerp(117,44,time)):42;
        sr.transform.SetPositionAndRotation(e.art.transform.TransformPoint(grip),cam.rotation*Quaternion.Euler(0,0,-side*angle));
        sr.sortingOrder=preparing&&time>.32f||V.Dot(dir,cam.forward)>.24f?-1:1;
        if(!b.crystal)return;
        V chest=p+V.up*hero.rules.arcHeight;
        V target=chest+dir.normalized*e.data.range;
        var def=hero.rules.arms[1];
        float cast=b.release?1:preparing?SmoothStep(0,1,time):follow?1-SmoothStep(0,1,time):0;
        StaffCast.Present(sr.transform,sr.transform.position,sr.transform.rotation,b.crystal,def,cam,target,chest.y,cast,e.data.body*.73f*def.staffScale);
        if(!b.release)return;
        b.release=false;
        if(e.stun>0||StaffCast.Sealed(chest,b.crystal.position,hero.rules.boltRadius))return;
        hero.shots.Fire(null,b.crystal.position,(target-b.crystal.position).normalized,e.data.damage,e);
        hero.fx.Scatter(b.crystal.position,dir,Color.red,3);
    }
    void OnDestroy(){
        foreach(var sp in owned)if(sp)Destroy(sp);
        if(root)Destroy(root.gameObject);
    }
}
