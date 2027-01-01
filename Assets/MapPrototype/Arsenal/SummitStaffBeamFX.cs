using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using static UnityEngine.Mathf;

// One dynamic mesh per caster. Distances and the diameter are in world units.
// Draw after sampling the crystal in LateUpdate. Hide on interruption.
public sealed class SummitStaffBeamFX : System.IDisposable {
    const int QuadBudget=4096;
    const MeshUpdateFlags Flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
    struct Vertex { public V position; public Color32 color; }
    readonly Vertex[] vertices=new Vertex[QuadBudget*4];
    readonly Mesh mesh;
    readonly MeshRenderer view;
    readonly Transform root;
    int used;
    V zero,axis,side,depth,lastSide;
    Color body,light,core,shade;
    float reach,radius,alpha;
    public bool Visible=>view&&view.enabled;

    public SummitStaffBeamFX(Transform parent,Material ink){
        var go=new GameObject("Staff • crystal current");
        root=go.transform;
        root.SetParent(parent,false);
        mesh=new Mesh{name="Crystal current • layered bands"};
        mesh.MarkDynamic();
        mesh.SetVertexBufferParams(vertices.Length,
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4));
        ushort[] indices=new ushort[QuadBudget*6];
        for(int i=0,j=0;i<vertices.Length;i+=4,j+=6){
            indices[j]=(ushort)i;indices[j+1]=indices[j+3]=(ushort)(i+1);
            indices[j+2]=indices[j+5]=(ushort)(i+2);indices[j+4]=(ushort)(i+3);
        }
        mesh.SetIndexBufferParams(indices.Length,IndexFormat.UInt16);
        mesh.SetIndexBufferData(indices,0,0,indices.Length,Flags);
        mesh.subMeshCount=1;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        view=go.AddComponent<MeshRenderer>();
        view.sharedMaterial=ink;
        view.shadowCastingMode=ShadowCastingMode.Off;
        view.receiveShadows=false;
        view.lightProbeUsage=LightProbeUsage.Off;
        view.reflectionProbeUsage=ReflectionProbeUsage.Off;
        view.sortingOrder=4;
        view.enabled=false;
    }
    public void Hide(){
        if(view)view.enabled=false;
        lastSide=V.zero;
    }
    public void Dispose(){
        Hide();
        if(root)Object.Destroy(root.gameObject);
        if(mesh)Object.Destroy(mesh);
    }
    void Put(V p,Color c){
        c.a*=alpha;
        vertices[used++]=new Vertex{position=p,color=c};
    }
    static Color A(Color c,float opacity){c.a=opacity;return c;}
    // Clip *every* strip, including the moving motes, to the collision interval.
    void Strip(float x0,float x1,float y0,float y1,Color lo,Color hi){
        x0=Max(x0,0);x1=Min(x1,reach);
        if(x1<=x0||Abs(y1-y0)<.00001f||used>vertices.Length-4)return;
        var a=zero+axis*x0;var b=zero+axis*x1;
        V lower=side*Clamp(y0,-radius,radius), upper=side*Clamp(y1,-radius,radius);
        Put(a+lower,lo);Put(b+lower,lo);Put(a+upper,hi);Put(b+upper,hi);
    }
    void Block(float x,float y,float w,float h,Color c){
        Strip(x-w*.5f,x+w*.5f,y-h*.5f,y+h*.5f,c,c);
    }
    // A radial seal in the plane perpendicular to the actual cast. Even when the
    // player aims directly into the camera, its silhouette remains well-defined.
    void Seal(float x,float size,float phase,bool fullDisk){
        V centre=zero+axis*x;
        const int N=40;
        V prev=(side*Cos(phase)+depth*Sin(phase))*size;
        for(int i=1;i<=N;i++){
            float angle=phase+2*PI*i/N;
            V next=(side*Cos(angle)+depth*Sin(angle))*size;
            if((i%10)<8&&used<=vertices.Length-4){
                float baseR=fullDisk?.39f:.89f;
                Color c=(i%10)<3?core:light;
                Put(centre+prev*baseR,c);Put(centre+next*baseR,c);
                Put(centre+prev,A(body,.86f));Put(centre+next,A(body,.86f));
            }
            if(fullDisk&&used<=vertices.Length-4){
                Put(centre,core);Put(centre+prev*.44f,light);
                Put(centre+next*.44f,light);Put(centre+next*.44f,light);
            }
            prev=next;
        }
    }
    void Flash(float x,float strength,float phase,bool atWall){
        // Shards grow back from a wall, forward from the source. No part can
        // extend through the endpoint, including on a very short shot.
        float r=radius*strength;
        float sign=atWall?-1:1;
        for(int i=0;i<12;i++){
            float a=i*2.39996f+.34f*phase;
            float k=Repeat(phase+i*.618034f,1);
            float z=Cos(a)*r*(.28f+.64f*k);
            float m=x+sign*Abs(Sin(a))*r*k*1.32f;
            float s=r*(.12f-.075f*k);
            Block(m,z,s*2,s,A(i%3==0?core:light,1-k*k));
        }
        Block(x,0,r*.21f,r*1.53f,A(light,.63f));
        Block(x,0,r*.089f,r*1.8f,A(core,.96f));
        Block(x,0,r*.78f,r*.49f,A(light,.85f));
        Block(x,0,r*.48f,r*.34f,core);
        Block(x,0,r*1.6f,r*.086f,core);
    }
    public void Draw(V origin,V end,Color crystal,float width,float age01,bool impact,Camera cam){
        if(!view)return;
        var delta=end-origin;
        reach=delta.magnitude;
        if(!cam||!(width>0&&width<1000&&reach>.0001f&&reach<10000&&age01<1)){
            Hide();return;
        }
        float t=Clamp01(age01);
        alpha=1-SmoothStep(0,1,(t-.62f)/.38f);
        radius=width*.5f*(.28f+.72f*alpha);
        V dir=delta/reach;
        V right=V.Cross(V.up,dir);
        float projection=V.Cross(cam.transform.forward,dir).magnitude;
        if(projection<.001f)right=V.ProjectOnPlane(cam.transform.right,dir);
        right.Normalize();
        if(V.Dot(right,lastSide)<0)right=-right;
        lastSide=right;
        var frame=root.worldToLocalMatrix;
        zero=frame.MultiplyPoint3x4(origin);
        axis=frame.MultiplyVector(dir);
        side=frame.MultiplyVector(right);
        depth=frame.MultiplyVector(V.Cross(dir,right));

        // Only vertex colours vary between casts. Preserve hue, including for a
        // nearly white crystal, and never modify a material shared by actors.
        body=A(crystal,1);
        body=A(body/Max(1,body.maxColorComponent),1);
        core=Color.Lerp(body,Color.white,.82f);
        light=Color.Lerp(body,Color.white,.41f);
        shade=A(body*.29f,1);
        used=0;
        float screenLength=reach*projection;
        int strips=Clamp(CeilToInt(screenLength/.089f),1,226);
        float dx=reach/strips;
        float px=radius/18f;
        float tick=Floor(t*24f)/24f;
        float phase=tick*2*PI;
        // The outside wash marks the full hit width. The inner braids move
        // toward the target in world space, independent of total beam length.
        for(int i=0;i<strips;i++){
            float x=i*dx,b=(i+1)*dx;
            float u=x+dx*.5f;
            float q=u*2.95f-phase*2.2f;
            float lip=1-Clamp01(u/(radius*.96f));
            float tip=1-Clamp01((reach-u)/(radius*1.18f));
            float swell=Clamp01(lip+(impact?tip:0));
            float taper=impact?1:1-.87f*SmoothStep(0,1,tip);
            float fade=impact?1:1-.89f*tip*tip;
            float ripple=Sin(q)*.5f+Sin(q*1.8f)*.27f+Sin(q*4.4f)*.23f;
            float centre=px*Round(ripple*1.45f)*taper;
            float half=px*Round((6+2*ripple+4*swell)*taper);
            for(int s=-1;s<=1;s+=2){
                float flank=radius*s*taper;
                float rim=px*s*Round((13+2*Sin(q+s)+swell)*taper);
                Strip(x,b,centre,flank,A(body,.56f*fade),A(body,.075f*fade));
                Strip(x,b,centre+half*s,rim,A(body,.57f*fade),A(shade,.11f*fade));
                Strip(x,b,centre,centre+half*s,A(light,.96f),A(body,.94f));
                float arc=s*px*Round((8+4*Sin(q+s*.89f))*taper);
                Block(u,arc,dx,px*(Cos(q+s)>.25f?2:1),A(light,.78f));
                if(Sin(q*1.45f+s)>.08f)
                    Block(u,rim,dx,px,A(body,.94f));
            }
            float strand=px*Round(Sin(q)*5*taper);
            Block(u,strand,dx,px*2,A(core,.81f));
        }
        // Keep a single unbroken high-energy line attached to both endpoints.
        float pulse=1+.1f*Cos(phase*3);
        Block(reach*.5f,0,reach,px*6*pulse,A(light,.82f));
        Block(reach*.5f,0,reach,px*3*pulse,core);
        // Quantised chips, darts and intermittent four-point glints.
        int motes=Clamp(CeilToInt(screenLength*5.2f),2,88);
        for(int i=0;i<motes;i++){
            float n=Repeat(i*.75487766f,.9999f);
            float travel=i*1.791f+tick*(5+3*n);
            float x=Repeat(travel,reach);
            float y=(i%2==0?-1:1)*px*Round(4+12*n+Sin(i+phase));
            float w=(1+Floor(n*4))*px;
            Block(x,y,w*2,px*1.55f,A(body,.92f));
            Block(x+w*.6f,y,w*.88f,px,core);
            if(i%5==0){
                Block(x,y,px,px*4,light);
                Block(x,y,px*3,px,core);
            }
        }
        bool axial=screenLength<radius*.38f;
        float flare=.87f+.11f*Cos(phase*1.5f);
        Seal(Min(reach*.21f,radius*.37f),radius*flare,phase,axial);
        Flash(0,.93f-.32f*t,tick*1.7f,false);
        if(impact){
            Seal(Max(reach*.79f,reach-radius*.31f),radius*.95f,-phase,axial);
            Flash(reach,.98f-.18f*t,tick*2.1f,true);
        }else{
            Block(reach,0,px*3,px*5,A(core,.8f));
            for(int j=0;j<7;j++){
                float u=Repeat(.1381f*j+tick*1.65f,1);
                float sideSign=(j%2==0?1:-1);
                Block(reach-radius*(1-u)*.87f,sideSign*px*(4+u*9),px*2,px,A(light,1-u*u));
            }
        }
        var centreLocal=zero+axis*(reach*.5f);
        float pad=(side.magnitude+depth.magnitude)*radius*2;
        V axisSize=axis*reach;
        var bounds=new Bounds(centreLocal,new V(Abs(axisSize.x)+pad,Abs(axisSize.y)+pad,Abs(axisSize.z)+pad));
        mesh.SetVertexBufferData(vertices,0,0,used,0,Flags);
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,used/4*6){firstVertex=0,vertexCount=used,bounds=bounds},Flags);
        mesh.bounds=bounds;
        view.enabled=true;
    }
}
