using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// One persistent mesh for angular cuts and windup telegraphs. No mesh per particle.
public sealed class CutRibbons {
    struct Cut { public V p,d;public float r,span,time,life,sign;public Color tint; }
    readonly Cut[] cuts=new Cut[12];
    readonly List<V> points=new(4096);
    readonly List<Color> colors=new(4096);
    readonly List<int> indices=new(12288);
    readonly Mesh mesh=new Mesh{name="Etched arcs"};
    readonly MeshRenderer draw;
    int cursor;
    public CutRibbons(DuelFX fx){
        mesh.MarkDynamic();
        var go=new GameObject("Sweeps and targeting");go.transform.SetParent(fx.transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        draw=go.AddComponent<MeshRenderer>();draw.sharedMaterial=fx.rules.ink;draw.sortingOrder=1;
    }
    public void Dispose()=>Object.Destroy(mesh);
    public void Strike(V p,V dir,float reach,Color c,float arc,bool reverse){
        cuts[cursor++%cuts.Length]=new Cut{p=p,d=dir,r=reach,span=arc,sign=reverse?-1:1,tint=c,life=arc>200?.38f:.27f};
    }
    void Add(V l,V r,Color left,Color right,bool first){
        int n=points.Count;points.Add(l);points.Add(r);colors.Add(left);colors.Add(right);
        if(first)return;
        indices.Add(n-2);indices.Add(n-1);indices.Add(n);indices.Add(n);indices.Add(n-1);indices.Add(n+1);
    }
    static Color Fade(Color c,float a){c.a=a;return c;}
    void Sweep(Cut c,float t,bool hint){
        int steps=Clamp((int)(c.span*.38f),18,112);
        float radius=c.r*(hint?1:Lerp(.86f,1.04f,1-Pow(1-t,3)));
        float bias=hint?0:c.sign*Lerp(-7,8,t);
        V center=c.p+V.up*(hint?.055f:.76f+t*.17f);
        V origin=c.p+V.up*.88f;
        for(int i=0;i<=steps;i++){
            float a=i/(float)steps;
            V d=Quaternion.AngleAxis((a-.5f)*c.span+bias,V.up)*c.d;
            float len=Physics.Raycast(origin,d,out var wall,radius,1<<8)?Max(0,wall.distance-.04f):radius;
            float power=hint?1:.73f*Pow(Max(0,Sin(PI*a)),.62f)*(1-t*t);
            float w=(hint?.055f:.078f+.09f*Sin(a*PI))*(hint?1:power);
            V edge=center+d*len;
            if(hint){
                Add(center,edge,Fade(c.tint,.025f),Fade(c.tint,.14f),true);
                Add(edge-d*w,edge,Fade(c.tint,.6f),Fade(c.tint,.86f),true);
                if(i>0){JoinStrip(4);JoinStrip(4,2);}
            }else{
                V lip=edge-d*w;
                float ripple=.22f+.05f*Sin(i*1.35f+11*t)+.18f*Pow(Sin(i*4f),8);
                Add(lip-d*Min(len*.6f,ripple*power*c.r*.62f),lip,Fade(c.tint,0),Fade(c.tint,.88f*power),true);
                Add(lip,edge,Fade(c.tint,power),Fade(Color.white,power),true);
                Add(edge,edge+d*w*1.3f,Fade(c.tint,.81f*power),Fade(c.tint,0),true);
                Add(edge-d*(w*3.2f),edge-d*(w*3.45f),Fade(c.tint,power*.64f),Fade(Color.white,power*.3f),true);
                if(i>0)for(int j=0;j<8;j+=2)JoinStrip(8,j);
            }
        }
    }
    void JoinStrip(int stride,int offset=0){
        int n=points.Count-2-offset;
        indices.Add(n-stride);indices.Add(n-stride+1);indices.Add(n);indices.Add(n);indices.Add(n-stride+1);indices.Add(n+1);
    }
    public void Render(DuelHero h,float dt,Strike target){
        points.Clear();colors.Clear();indices.Clear();
        for(int i=0;i<cuts.Length;i++){
            ref var c=ref cuts[i];
            if(c.life<=0)continue;
            c.time+=dt;if(c.time>=c.life){c.life=0;continue;}
            Sweep(c,c.time/c.life,false);
        }
        Strike a=target??h.act;
        if(a!=null&&(target!=null||h.age<h.wind&&h.slot>=0)){
            V p=h.transform.position,d=h.locked;
            var color=target!=null?new Color(.42f,1,.81f):h.w.tint;
            if(a.kind==ArtKind.Frost)p=target!=null?h.point:h.goal;
            if(a.kind==ArtKind.Crack||a.kind==ArtKind.Beam||a.kind==ArtKind.Pierce||a.kind==ArtKind.Rain||a.kind==ArtKind.Back){
                float reach=Physics.Raycast(p+V.up,d,out var block,a.reach,1<<8)?block.distance:a.reach;
                var right=V.Cross(V.up,d)*(a.kind==ArtKind.Crack?1.5f:a.kind==ArtKind.Beam?.83f:.08f);
                V start=p+V.up*.055f;
                Add(start-right,start+right,Fade(color,.12f),Fade(color,.12f),true);
                Add(start+d*reach-right,start+d*reach+right,Fade(color,.31f),Fade(color,.31f),false);
                for(int j=-1;j<=1;j+=2){
                    V edge=start+j*right;
                    Add(edge,edge+right*.04f,color,color,true);Add(edge+d*reach,edge+right*.04f+d*reach,color,color,false);
                }
            }else Sweep(new Cut{p=p,d=d,r=a.kind==ArtKind.Moon?3:a.reach,tint=color,span=a.arc},0,true);
        }
        draw.enabled=points.Count>0;if(!draw.enabled)return;
        mesh.Clear();mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
    }
}