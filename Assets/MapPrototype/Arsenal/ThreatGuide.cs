using UnityEngine;
using V = UnityEngine.Vector3;
using static UnityEngine.Mathf;

// A world-space windup guide. Ray lengths are cached until the attacker moves.
// The bright band reaches the border on the same clock that triggers Impact.
public sealed class ThreatGuide {
    const int Steps = 40;
    const int Bands = 4;
    const int Stride = Bands*2;
    readonly Mesh mesh=new Mesh{name="Threat • distance to impact"};
    readonly MeshRenderer draw;
    readonly V[] verts=new V[(Steps+1)*Stride];
    readonly Color[] colors=new Color[(Steps+1)*Stride];
    readonly V[] start=new V[Steps+1], end=new V[Steps+1];
    readonly ArenaFoe owner;
    V last,heading;
    bool primed;
    public bool Visible=>draw.enabled;
    public ThreatGuide(ArenaFoe e){
        owner=e;
        var go=new GameObject("Windup guide");
        go.transform.SetParent(e.transform,false);
        mesh.MarkDynamic();
        var indices=new int[Steps*Bands*6];
        int n=0;
        for(int i=0;i<Steps;i++)for(int j=0;j<Bands;j++){
            int first=i*Stride+j*2;
            indices[n++]=first;indices[n++]=first+1;indices[n++]=first+Stride;
            indices[n++]=first+Stride;indices[n++]=first+1;indices[n++]=first+Stride+1;
        }
        mesh.vertices=verts;
        mesh.triangles=indices;
        mesh.bounds=new Bounds(V.zero,V.one*(e.data.range*2+3));
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        draw=go.AddComponent<MeshRenderer>();draw.sharedMaterial=e.hero.rules.ink;
        draw.sortingOrder=-4;draw.enabled=false;
    }
    void Trace(){
        V pos=owner.transform.position,dir=owner.aim;
        last=pos;heading=dir;primed=true;
        bool ranged=owner.type==6;
        float reach=owner.data.range;
        var rules=owner.hero.rules;
        float radius=rules.boltRadius;
        if(ranged&&Physics.SphereCast(pos+V.up*rules.arcHeight,radius,dir,out var stop,reach,1<<8,QueryTriggerInteraction.Ignore))
            reach=Max(0,stop.distance);
        for(int i=0;i<=Steps;i++){
            float u=2f*i/Steps-1;
            if(ranged){
                start[i]=V.Cross(V.up,dir)*u*(radius+owner.hero.motor.body.radius);
                end[i]=start[i]+dir*reach;
            }else{
                V ray=Quaternion.AngleAxis(u*ArenaFoe.HalfArc,V.up)*dir;
                float len=Physics.Raycast(pos+V.up,ray,out var wall,reach,1<<8,QueryTriggerInteraction.Ignore)?Max(0,wall.distance-.03f):reach;
                start[i]=V.zero;
                end[i]=ray*len;
            }
        }
    }
    void Band(int k,V a,V b,Color c,Color d){
        verts[k]=a;verts[k+1]=b;colors[k]=c;colors[k+1]=d;
    }
    public void Update(){
        var e=owner;
        draw.enabled=e.Alive&&e.stun<=0&&e.wind>0&&e.hero.v.hp>0;
        if(!draw.enabled){primed=false;return;}
        if(!primed||last!=e.transform.position||heading!=e.aim)Trace();
        float f=Clamp01(1-e.wind/e.data.wind);
        Color fire=new Color(1,.16f,.08f,.2f+f*.19f);
        Color edge=new Color(1,.32f,.16f,.92f);
        Color light=Color.Lerp(new Color(1,.38f,.15f,.8f),new Color(1,.98f,.62f),f);
        for(int i=0;i<=Steps;i++){
            V a=start[i]+V.up*.054f,b=end[i]+V.up*.054f;
            V ray=b-a;V unit=ray.normalized;
            V live=a+ray*f;
            bool side=i==0||i==Steps||e.type==6&&i==Steps/2;
            Color fill=side?edge:fire;
            int k=i*Stride;
            Band(k,a,b,fill,fill);
            Band(k+2,a,live,new Color(1,.08f,.04f,.04f),new Color(1,.26f,.065f,.25f));
            Band(k+4,live-unit*Min(.08f,ray.magnitude*f),live,edge,light);
            Band(k+6,b-unit*Min(.045f,ray.magnitude),b,edge,light);
        }
        mesh.vertices=verts;mesh.colors=colors;
    }
    public void Dispose()=>Object.Destroy(mesh);
}
