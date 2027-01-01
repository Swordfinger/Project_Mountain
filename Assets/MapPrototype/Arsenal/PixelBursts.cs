using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

// PixelFX pivots are measured down from the top of the frame. World distances
// are projected onto the camera before orienting the hand-drawn side views.
[DefaultExecutionOrder(260)]
public sealed class PixelBursts : MonoBehaviour
{
    const float Ppu = 25;
    [System.Serializable] class Catalog { public Sheet[] clips = null; }
    [System.Serializable] class Sheet
    {
        public string id="", source="";
        public int w=0,h=0,x=0,y=0,cols=0,n=0,fps=0;
        public bool loop=false;
        [System.NonSerialized] public Sprite[] frames;
        public Sprite At(int frame)
        {
            if (frames == null)
            {
                var tex = Resources.Load<Texture2D>("MountainFX/" + id);
                frames = new Sprite[n];
                var pivot = new Vector2(x/(float)w, 1-y/(float)h);
                for (int i=0; i<n; i++)
                {
                    var rect = new Rect(i%cols*w, tex.height-(i/cols+1)*h, w, h);
                    frames[i] = Sprite.Create(tex,rect,pivot,Ppu,0,SpriteMeshType.FullRect);
                }
            }
            return frames[frame%n];
        }
    }
    class Burst
    {
        public SpriteRenderer view;
        public Sheet sheet;
        public float age,life,alpha;
        public Transform follow;
        public V position,offset;
        public Quaternion rotation;
    }
    readonly Dictionary<string,Sheet> library = new();
    readonly Burst[] pool = new Burst[128];
    int used;
    public int Peak { get; private set; }
    Transform root,cam;
    public int Active {get; private set;}
    public int Dropped {get; private set;}
    public int SheetCount => library.Count;
    public static PixelBursts On(Component owner)
    {
        return owner.TryGetComponent(out PixelBursts found) ? found : owner.gameObject.AddComponent<PixelBursts>();
    }
    void Awake()
    {
        cam = Camera.main.transform;
        root = new GameObject("PixelFX • transient").transform;
        if(root.gameObject.scene!=gameObject.scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject,gameObject.scene);
        foreach (var s in JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("MountainFX/catalog").text).clips)
            library.Add(s.id,s);
        for (int i=0; i<12; i++) pool[i]=new Burst {view=NewView()};
    }
    SpriteRenderer NewView()
    {
        var sr = new GameObject("PixelFX").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(root,false);
        sr.enabled=false;
        sr.sortingOrder=5;
        return sr;
    }
    public void Play(string id,V p,float size,float life,float alpha=1,V dir=default,
                     float ox=0,float oy=0,Transform follow=null,float width=0)
    {
        if(used>=pool.Length){Dropped++;return;}
        var b=pool[used]??=new Burst {view=NewView()};
        used++;
        Peak=Mathf.Max(Peak,used);
        {
            b.sheet=library[id]; b.age=0; b.life=life; b.alpha=alpha;
            b.follow=follow; b.position=follow ? p-follow.position : p;
            bool cleave=id=="heavy-cleave";
            b.view.flipX=cleave&&V.Dot(dir,cam.right)<0;
            if(b.view.flipX)ox=-ox;
            b.rotation=cleave?Quaternion.identity:Facing(dir);
            var scale=new V(width>0?width:size,size,1);
            b.view.transform.localScale=scale;
            b.view.sortingOrder=id=="mana-burst"||id=="rune-circle"||id=="heavy-landing"||id=="earth-spike"||id=="frost-nova"?-1:5;
            b.offset=V.Scale(scale,new V(ox,oy,0))/Ppu;
            b.view.enabled=true;
            Paint(b);
        }
    }
    Quaternion Facing(V dir)
    {
        if(dir.sqrMagnitude<.0001f)return Quaternion.identity;
        var d=cam.InverseTransformDirection(dir);
        return Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
    }
    void Paint(Burst b)
    {
        var s=b.sheet;
        float t=b.age/b.life;
        int frame=s.loop?(int)(b.age*s.fps):Mathf.Min((int)(t*s.n),s.n-1);
        var rot=cam.rotation*b.rotation;
        V p=b.position+(b.follow?b.follow.position:V.zero);
        b.view.transform.SetPositionAndRotation(p-rot*b.offset,rot);
        b.view.sprite=s.At(frame);
        float opacity=b.alpha*Mathf.Clamp01((1-t)*5);
        if(s.id=="mana-burst")opacity*=Mathf.SmoothStep(.32f,1,t*5);
        b.view.color=new Color(1,1,1,opacity);
    }
    public void Cut(string id,V feet,V aim,float reach,float duration,float alpha=1)
    {
        var along=cam.InverseTransformDirection(aim);
        float width=reach*new Vector2(along.x,along.y).magnitude*Ppu/48;
        Play(id,feet+V.up*.93f,Mathf.Min(1.28f,reach*.41f),duration,alpha,aim,0,23,width:width);
    }
    // Persistent effects bind to a real state or a live missile instead of timers.
    public void Loop(ref SpriteRenderer view,string id,V at,float size=1,float alpha=1,
                     V direction=default,float ox=0,float oy=0,float width=0)
    {
        if(id==null){if(view&&view.enabled)view.enabled=false;return;}
        if(!view)view=NewView();
        var s=library[id];
        view.enabled=true;
        view.sprite=s.At((int)(Time.time*s.fps));
        var rot=cam.rotation*Facing(direction);
        var scale=new V(width>0?width:size,size,1);
        view.transform.localScale=scale;
        view.transform.SetPositionAndRotation(at-rot*V.Scale(scale,new V(ox,oy,0))/Ppu,rot);
        view.color=new Color(1,1,1,alpha);
    }
    Transform fountain;
    readonly SpriteRenderer[] ripples=new SpriteRenderer[4];
    void Start()
    {
        var basin=GameObject.Find("Village_Prototype_01/Landmarks/Fountain");
        if(basin) fountain=basin.transform;
    }
    void LateUpdate()
    {
        if(fountain)
        {
            for(int i=0;i<4;i++)
            {
                var p=fountain.TransformPoint(Quaternion.Euler(0,45+90*i,0)*V.forward*1.68f+V.up*1.2f);
                Loop(ref ripples[i],"ripples",p,.32f,.72f);
                ripples[i].sortingOrder=-1;
            }
        }
        // Active entries occupy a compact prefix. The last entry has already
        // advanced when swapped into a freed slot during reverse traversal.
        for(int i=used-1;i>=0;i--)
        {
            var b=pool[i];
            b.age+=Time.deltaTime;
            if(b.age<b.life){Paint(b);continue;}
            b.view.enabled=false;
            b.view.sprite=null;
            b.follow=null;
            pool[i]=pool[--used];
            pool[used]=b;
        }
        Active=used;
    }
    void OnDestroy()
    {
        if(root)Destroy(root.gameObject);
        foreach(var s in library.Values)
            if(s.frames!=null)foreach(var sp in s.frames)if(sp)Destroy(sp);
    }
}