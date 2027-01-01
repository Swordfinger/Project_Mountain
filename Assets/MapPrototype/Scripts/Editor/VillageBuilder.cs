using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using R=UnityEngine.Random;

// All coordinates are in metres. Geometry is merged by material per logical module.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class VillageBuilder {
 const string Root="Assets/MapPrototype", Menu="Tools/Mountain Prototype/";
 const int Seed=817;
 const float Width=12,Depth=9,Rise=4;
 const string oak="603B2A", bark="422F2A", plank="AF7040", honey="DA9451", wall="F1D8A5", brick="AA4731", tile="CB5B38", iron="36404B", rock="787A75", stone="ADA699", pale="E0D0AB", gold="EAB251", glow="FFB44D", fire="FF601F", green="427443", lime="98B844", teal="188880", water="238CA4", foam="9FE5DE", rose="D44348", blue="286379";
 static string dir, output="Village_01";
 static Dictionary<string,Material> mats;
 static Dictionary<string,GameObject> modules;
 static GameObject root;
 static V U=>V.up;
 static V P(float x,float y,float z)=>new V(x,y,z);
 static V Rad(float a)=>P(Sin(a),0,Cos(a));
 static Color ColorOf(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
 static Material Mat(string s){
    if(mats.TryGetValue(s,out var m))return m;
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Palette_"+s,color=ColorOf(s)};
    m.SetFloat("_Smoothness",s==water?.36f:.06f);
    if(s==glow||s==fire){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",ColorOf(s).linear*(s==fire?4:1.8f));}
    AssetDatabase.CreateAsset(m,dir+"/Materials/"+s+".mat");return mats[s]=m;
 }
 static GameObject Obj(string n,Transform t,V pos=default){
    var g=new GameObject(n);g.transform.SetParent(t,false);g.transform.localPosition=pos;return g;
 }
 static Transform Group(string path){
    Transform t=root.transform;
    foreach(var n in path.Split('/'))t=t.Find(n)??Obj(n,t).transform;
    return t;
 }
 static BoxCollider Block(Transform t,V p,V size,bool trigger=false){
    var c=t.gameObject.AddComponent<BoxCollider>();c.size=size;c.center=p;c.isTrigger=trigger;return c;
 }
 class Batch {
    List<V> verts=new();
    Dictionary<string,List<int>> tris=new();
    public void Tri(V a,V b,V c,string s){
       if(!tris.TryGetValue(s,out var ids))tris[s]=ids=new();
       ids.Add(verts.Count);verts.Add(a);ids.Add(verts.Count);verts.Add(b);ids.Add(verts.Count);verts.Add(c);
    }
    public void Q(V a,V b,V c,V d,string s){Tri(a,b,c,s);Tri(c,d,a,s);}
    public void Box(V p,V size,string s,float pitch=0,float yaw=0,float roll=0){
       var r=Quaternion.Euler(pitch,yaw,roll);
       V x=r*V.right*size.x*.5f,y=r*U*size.y*.5f,z=r*V.forward*size.z*.5f;
       void Face(V a,V b,V c){Q(p+a-b-c,p+a+b-c,p+a+b+c,p+a-b+c,s);Q(p-a-b-c,p-a-b+c,p-a+b+c,p-a+b-c,s);}
       Face(x,y,z);Face(y,z,x);Face(z,x,y);
    }
    public void Tube(V p,float rb,float rt,float h,string s,int n=12){
       for(int i=0;i<n;i++){
          V a=Rad(i*2*PI/n),b=Rad((i+1)*2*PI/n),top=p+h*U;
          if(rb>0){Tri(p,p+rb*b,p+rb*a,s);Tri(p+rb*a,p+rb*b,top+rt*b,s);}
          if(rt>0){Tri(top,top+rt*a,top+rt*b,s);Tri(top+rt*b,top+rt*a,p+rb*a,s);}
       }
    }
    public void Gem(V p,V r,string s,int n=8){
       for(int i=0;i<n;i++){
          V point(int j,float h,float w,float a)=>p+V.Scale(r,Rad(j*2*PI/n+a)*w+U*h);
          V a=point(i,-.32f,1,0),b=point(i+1,-.32f,1,0),c=point(i+1,.5f,.81f,.22f),d=point(i,.5f,.81f,.22f);
          Q(a,b,c,d,s);Tri(d,c,p+U*r.y,s);Tri(b,a,p-U*r.y,s);
       }
    }
    public void Apply(Transform t,string name,bool solid=false){
       var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(verts);mesh.subMeshCount=tris.Count;
       int i=0;foreach(var l in tris.Values)mesh.SetTriangles(l,i++);
       mesh.RecalculateNormals();mesh.RecalculateBounds();
       AssetDatabase.CreateAsset(mesh,dir+"/Meshes/"+name+".asset");
       t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
       t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=tris.Keys.Select(Mat).ToArray();
       if(solid)t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
 }
 static void Module(string n,Batch b,V center=default,V size=default){
    var g=Obj(n,null);b.Apply(g.transform,n);
    if(size!=default)Block(g.transform,center,size);
    modules[n]=PrefabUtility.SaveAsPrefabAsset(g,dir+"/Prefabs/"+n+".prefab");Object.DestroyImmediate(g);
 }
 static Transform Put(string n,Transform t,V p,float yaw=0,float scale=1){
    var g=(GameObject)PrefabUtility.InstantiatePrefab(modules[n],t);
    g.transform.localPosition=p;g.transform.localRotation=Quaternion.Euler(0,yaw,0);g.transform.localScale=V.one*scale;return g.transform;
 }
 static float River(float x)=>28+1.65f*Sin(x*.17f)*Clamp01(Abs(x)/10);
 static float Ground(float x,float z){
    float d=Abs(z-River(x)),edge=SmoothStep(0,1,InverseLerp(37,50,Abs(x)));
    float hills=Clamp01((Abs(x)-4)/8)*Clamp01((Abs(z)-31)/8)*Clamp01((z+32)/5);
    return -2.1f*Clamp01((4.6f-d)/2.1f)+Clamp01((d-5)/3)*(hills*(1.6f+.8f*Sin(x*.33f)+.6f*Cos(z*.45f))+edge*(2+Sin(z*.4f)));
 }
 static void Terrain(){
    var b=new Batch();
    V pt(int x,int z)=>P(x,Ground(x,z),z);
    for(int x=-50;x<50;x++)for(int z=-50;z<50;z++){
       float f=Mathf.PerlinNoise(x*.13f+7,z*.13f+3);
       string s=Abs(z-River(x))<4.5f?"90866C":f<.32f?"769846":f<.47f?"84A64C":f<.63f?"8BAF53":"99B858";
       b.Q(pt(x,z),pt(x,z+1),pt(x+1,z+1),pt(x+1,z),s);
    }
    b.Apply(Group("Environment/Terrain"),"Meadow",true);
 }
 static void Lamp(Batch b,V p){
    b.Tube(p,.32f,.24f,.48f,rock,8);b.Tube(p+U*.45f,.1f,.08f,2.2f,oak,8);
    b.Tube(p+U*2.55f,.34f,.27f,.14f,iron,6);b.Tube(p+U*2.69f,.24f,.32f,.55f,glow,6);
    b.Tube(p+U*3.24f,.46f,.08f,.32f,iron,6);b.Gem(p+U*3.62f,V.one*.103f,gold);
 }
 static void Props(){
    var b=new Batch();Lamp(b,V.zero);Module("Lantern",b,U*1.35f,P(.32f,2.7f,.32f));
    b=new();b.Tube(V.zero,.46f,.55f,.64f,plank);b.Tube(U*.64f,.55f,.46f,.58f,plank);
    foreach(float y in new[]{.14f,.62f,1.08f})b.Tube(U*y,y==.62f?.57f:.52f,y==.62f?.57f:.52f,.084f,iron);
    b.Tube(U*1.22f,.42f,.42f,.03f,honey);Module("Barrel",b,U*.6f,P(1,1.2f,1));
    b=new();b.Box(U*.55f,V.one*1.1f,plank);
    foreach(int i in new[]{-1,1}){
       b.Box(P(i*.51f,.55f,0),P(.14f,1.16f,1.18f),honey);
       b.Box(P(0,.55f+i*.48f,0),P(1.1f,.14f,1.18f),honey);
    }
    b.Box(P(0,.55f,-.56f),P(1.31f,.13f,.08f),honey,0,0,45);Module("Crate",b,U*.55f,V.one*1.15f);
    b=new();foreach(int i in new[]{-1,1}){
       b.Box(P(i*1.1f,.35f,0),P(.16f,.7f,.72f),iron);
       b.Box(P(i*1.1f,.83f,.34f),P(.14f,1,.14f),iron);
       b.Box(P(0,.68f,i*.2f),P(2.8f,.14f,.36f),plank);
    }
    b.Box(P(0,1.13f,.34f),P(2.8f,.38f,.14f),honey);Module("Bench",b,U*.6f,P(2.8f,1.2f,.8f));
    b=new();foreach(int i in new[]{-1,1}){
       b.Box(P(i, .64f,0),P(.18f,1.28f,.2f),oak);
       b.Box(P(0,.74f+i*.25f,0),P(2,.16f,.13f),plank);
    }Module("Fence",b,U*.6f,P(2,1.2f,.2f));
    b=new();b.Tube(V.zero,.14f,.09f,4.3f,oak);b.Gem(U*4.38f,V.one*.18f,gold);
    b.Box(P(.62f,4,0),P(1.8f,.1f,.1f),gold);b.Box(P(.72f,3,0),P(1.16f,2,.07f),blue);
    b.Box(P(.72f,2.93f,-.05f),P(.57f,.57f,.05f),gold,0,0,45);
    b.Tri(P(.14f,2,0),P(.72f,1.45f,0),P(1.3f,2,0),blue);
    Module("Banner",b,U*2,P(.23f,4,.23f));
 }
 static void Road(Batch b,V a,V end,float width,float h){
    V d=(end-a).normalized,r=V.Cross(U,d);
    int rows=CeilToInt(V.Distance(a,end)/.84f),cols=RoundToInt(width);
    float len=V.Distance(a,end)/rows,w=width/cols;
    for(int i=0;i<rows;i++)for(int j=0;j<cols;j++){
       V p=a+d*(i+.5f)*len+r*((j+.5f)*w-width*.5f)+U*h;
       b.Box(p,P(w-.026f,.06f,len-.025f),j==0||j==cols-1?"AF9979":Pick("D0B993","DECBA7","D9C19D"),0,Atan2(d.x,d.z)*Rad2Deg);
    }
 }
 static string Pick(params string[] a)=>a[R.Range(0,a.Length)];
 static void Flowers(Batch b,V p){
    b.Box(p+U*.22f,P(2,.44f,.68f),plank);
    for(int i=0;i<8;i++){
       V q=p+P(i*.23f-.8f,.53f,R.Range(-.16f,.16f));
       b.Gem(q,P(.25f,.22f,.24f),green,5);b.Gem(q+U*.22f,V.one*.145f,Pick(rose,gold,"FFF4CD"),5);
    }
 }
 static void Plaza(){
    Props();var b=new Batch();
    foreach(int k in new[]{-1,1}){
       Road(b,P(10*k,0,0),P(34*k,0,0),6,0);
       Road(b,P(27*k,0,3),P(27*k,0,8.5f),4,.002f);
    }
    // Southern houses face south, so route their approach around the inner corner.
    b.Apply(Group("Navigation/MainRoads/EastWest"),"Crossroads");
    b=new();Road(b,P(0,0,-49),P(0,0,-10),6,0);Road(b,P(0,0,10),P(0,0,22),6,0);Road(b,P(0,0,34),P(0,0,50),6,0);
    b.Apply(Group("Navigation/MainRoads/NorthSouth"),"HighRoad");
    b=new();Road(b,P(1,0,-13),P(35,0,-36),3.6f,.013f);
    for(int k=-1;k<=1;k+=2){
       Road(b,P(17*k,0,-3),P(17*k,0,-24),3,.004f);
       Road(b,P(15.5f*k,0,-22.5f),P(29*k,0,-22.5f),3,.009f);
    }
    b.Apply(Group("Navigation/SecondaryPaths"),"Trails");
    b=new();b.Tube(V.zero,11,11,.062f,"93836D",96);
    for(int ring=2;ring<11;ring++){
       int n=(ring+1)*6;
       for(int j=0;j<n;j++){
          float a=(j+.5f*(ring%2))*2*PI/n+.002f,c=a+2*PI/n-.005f;
          V Pt(float t,float r)=>Rad(t)*r+U*.073f;
          b.Q(Pt(a,ring),Pt(a,ring+.968f),Pt(c,ring+.968f),Pt(c,ring),ring==10||ring==4?rock:ring==9?gold:Pick(pale,"D1BB96","EDDCBF"));
       }
    }
    for(int j=0;j<4;j++){
       float a=PI*(.25f+j*.5f);V q=Rad(a)*9;
       Put("Bench",Group("Props/Benches"),q,a*Rad2Deg);
       Put("Lantern",Group("Props/Lanterns"),Rad(a+.29f)*9.6f);
       Put("Banner",Group("Props/Banners"),Rad(a-.31f)*10);
       V f=Rad(a)*11.65f;Flowers(b,f);b.Tube(f+V.right*1.34f,.3f,.25f,1.2f,stone,8);
    }
    b.Apply(Group("Landmarks/VillagePlaza"),"Mosaic");
    b=new();var t=Group("Landmarks/Fountain");
    b.Tube(U*.07f,3,2.86f,.32f,rock,32);b.Tube(U*.39f,2.65f,2.84f,.54f,stone,32);
    b.Tube(U*.93f,2.95f,2.95f,.19f,pale,32);b.Tube(U*1.12f,2.62f,2.62f,.05f,water,32);
    for(int i=0;i<2;i++){
       V p=U*(1.17f+i*1.56f);float r=1.65f-i*.67f;
       b.Tube(p,.51f,.29f,1,rock);b.Tube(p+U,.37f,r,.42f,stone,24);b.Tube(p+U*1.42f,r,r,.112f,pale,24);b.Tube(p+U*1.532f,r-.1f,r-.1f,.028f,water,24);
       for(int j=0;j<8;j++)b.Tube(p+Rad(j*PI/4)*(r-.03f),.046f,.083f,1.46f,foam,6);
    }
    b.Gem(U*4.54f,V.one*.39f,gold);b.Apply(t,"Spring");
    var cap=t.gameObject.AddComponent<CapsuleCollider>();cap.radius=2.97f;cap.height=6;cap.center=U*.65f;
    var ps=Obj("Spray",t,U*4.9f).AddComponent<ParticleSystem>();ps.Stop();
    var main=ps.main;main.startSpeed=5;main.startLifetime=1.08f;main.gravityModifier=1;main.startSize=.108f;main.startColor=ColorOf(foam);
    var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.06f;shape.angle=19;
    ps.transform.localRotation=Quaternion.Euler(-90,0,0);ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=Mat(foam);
 }
 static void Window(Batch b,V q){
    b.Box(q,P(2.15f,2,.18f),oak);b.Box(q-V.forward*.1f,P(1.72f,1.6f,.09f),glow);
    b.Box(q-V.forward*.18f,P(.11f,1.7f,.1f),oak);b.Box(q-V.forward*.18f,P(1.8f,.1f,.1f),oak);
    b.Box(q-U,P(2.45f,.21f,.65f),plank);
    for(int i=-1;i<2;i+=2)b.Box(q+V.right*i*1.32f,P(.44f,1.84f,.15f),teal);
 }
 static void House(int index){
    string name=new[]{"ResidentialHouse","GeneralStore","NPCHouse","Blacksmith"}[index];
    bool shop=index==1,forge=index==3;
    float x=index%2==0?-27:27,z=index<2?13:-16,w=Width/2,d=Depth/2;
    var b=new Batch();
    b.Box(U*2.8f,P(Width,5.3f,Depth),wall);b.Box(U*.5f,P(Width+.24f,1,Depth+.25f),rock);
    for(int i=-1;i<=1;i+=2){
       float f=d*i;
       foreach(float dx in new[]{-w,-1.52f,1.52f,w})b.Box(P(dx,2.9f,f),P(.29f,5.45f,.29f),oak);
       foreach(float y in new[]{1,4.5f,5.46f}){
          b.Box(P(0,y,f),P(Width+.45f,.24f,.3f),oak);b.Box(P(i*w,y,0),P(.26f,.24f,Depth),oak);
       }
       b.Box(P(i*w,2.8f,0),P(.3f,5.5f,.33f),oak);
       b.Tri(P(w*i,5.45f,f),P(0,5.45f+Rise,f),P(-w*i,5.45f,f),wall);
       for(int j=-2;j<=2;j++){float h=Rise*(1-Abs(j)*.31f);b.Box(P(j*w*.31f,5.45f+h/2,f),P(.19f,h,.22f),oak);}
       float angle=Atan2(Rise,w)*Rad2Deg;
       for(int j=0;j<12;j++){
          float a=(j+.5f)/12*1.16f;
          b.Box(P(i*a*w,5.56f+Rise*(1-a)+j*.017f,0),P(1.16f*Sqrt(w*w+Rise*Rise)/12+.005f,.29f,Depth+1.65f),forge?Pick(oak,plank):j%3==0?brick:tile,0,0,-i*angle);
       }
       foreach(int k in new[]{-1,1})b.Box(P(i*w*.58f,5.56f+Rise*.42f,k*(d+.86f)),P(8.6f,.36f,.24f),oak,0,0,-i*angle);
       Window(b,P(i*3.76f,2.85f,-d-.1f));
    }
    // Exposed ridge cap and fascia.
    b.Box(P(0,5.61f+Rise,0),P(.5f,.5f,Depth+2),oak);
    b.Box(P(0,2,-d-.12f),P(2.54f,3.7f,.31f),oak);
    for(int j=-2;j<=2;j++)b.Box(P(j*.401f,1.95f,-d-.32f),P(.38f,3.22f,.11f),plank);
    b.Gem(P(.68f,2,-d-.47f),V.one*.129f,gold);
    b.Box(P(0,.16f,-d-.56f),P(3,.32f,1.1f),stone);
    b.Box(P(0,6.9f,-d-.16f),P(1.07f,1.07f,.2f),glow,0,0,45);
    for(int j=0;j<4;j++)foreach(int side in new[]{-1,1}){
       b.Box(P(side*5.97f,5.6f,-3+j*2),P(1.15f,.26f,.22f),oak,0,0,-side*32);
    }
    b.Box(P(3.92f,7.6f,1.63f),P(1.44f,5,1.48f),rock);
    foreach(float h in new[]{9.44f,10.14f})b.Box(P(3.92f,h,1.63f),P(1.8f,.27f,1.84f),stone);
    if(shop||forge){
       for(int i=-6;i<=6;i++)b.Box(P(i*.82f,4.27f,-6.03f),P(.82f,.21f,3.5f),forge?oak:i%2==0?rose:pale,-17);
       foreach(int i in new[]{-1,1})b.Box(P(i*5,1.93f,-7.55f),P(.27f,3.86f,.27f),oak);
       b.Box(P(3,3.05f,-7.61f),P(3.5f,1.13f,.18f),oak);
       if(shop){
          b.Gem(P(3,3,-7.74f),P(.43f,.42f,.09f),gold);b.Box(P(-3,.64f,-6.52f),P(3.6f,1.26f,1.25f),plank);
          for(int j=0;j<12;j++)b.Gem(P(-4.42f+j%6*.56f,1.5f,-6.85f+j/6*.59f),V.one*.31f,j%3==0?lime:rose);
       }else{
          b.Box(P(3,3.16f,-7.74f),P(1.34f,.29f,.1f),gold);b.Box(P(3,2.9f,-7.74f),P(.46f,.47f,.1f),gold);
          b.Box(P(3,1.45f,-5.6f),P(3,2.9f,2),rock);b.Box(P(3,1.34f,-6.64f),P(2,1.7f,.13f),bark);
          b.Gem(P(3,1.12f,-6.83f),P(.91f,.69f,.31f),fire);
          b.Tube(P(-3,0,-7),.68f,.52f,.94f,oak);b.Box(P(-3,1.2f,-7),P(.71f,.62f,.7f),iron);b.Box(P(-3,1.62f,-7),P(1.73f,.31f,.86f),iron);
          for(int j=0;j<4;j++){
             b.Box(P(-4+j*.58f,1.4f,-5.22f),P(.11f,2.4f,.13f),plank);b.Box(P(-4+j*.58f,2.55f,-5.22f),P(.48f,.24f,.26f),iron);
             b.Tube(P(6.7f,0,-4+j),.46f,.45f,1+j*.19f,plank);
          }
       }
    }else foreach(int k in new[]{-1,1})Flowers(b,P(k*3.7f,1.8f,-5));
    Module(name,b,U*2.8f,P(Width,5.6f,Depth));
    var t=Put(name,Group("Architecture"),P(x,0,z));
    if(forge){LightAt(t,P(3,1.5f,-7.25f));Block(t,P(3,1,-5.8f),P(3,2,2.4f));Block(t,P(-3,.9f,-7),P(1.6f,1.8f,1));}
    if(shop)Block(t,P(-3,.7f,-6.5f),P(3.6f,1.4f,1.28f));
    if(index==2){
       for(int j=0;j<3;j++)Put("Fence",Group("Props/Fences"),P(x-5.9f+j*2,0,z-9.3f));
       for(int j=0;j<3;j++)Put("Fence",Group("Props/Fences"),P(x+6.9f,0,z+1-j*2),90);
    }
    if(!shop&&!forge)for(int i=-2;i<=2;i++)Put("Fence",Group("Props/Fences"),P(x-7,0,z+i*2),90);
    Put("Barrel",Group("Props/Barrels"),P(x-(index%2==0?7.85f:6.8f),0,z-3.5f));
    Put("Crate",Group("Props/Crates"),index==2?P(-29,0,-21.6f):P(x+6,0,z-6),14);
    Put("Lantern",Group("Props/Lanterns"),P(x+1.95f,0,z-5.6f));
 }
 static void LightAt(Transform t,V p){
    var l=Obj("Embers",t,p).AddComponent<Light>();l.type=LightType.Point;l.color=ColorOf("FF9339");l.range=5;l.intensity=6;l.shadows=LightShadows.None;
 }
 static void RiverAndForest(){
    var b=new Batch();var t=Group("Environment/River");
    for(int i=-50;i<50;i++){
       V bank(int x,int sign)=>P(x,-.56f,River(x)+sign*4.18f);
       b.Q(bank(i,-1),bank(i,1),bank(i+1,1),bank(i+1,-1),water);
       for(int j=0;j<4;j++)b.Box(P(i,-.54f,River(i)+R.Range(-3.55f,3.55f)),P(R.Range(.25f,1.45f),.018f,.057f),j==0?foam:"43B0BD",0,R.Range(-8,8));
       if(i<-3||i>=3)Block(t,P(i+.5f,1,River(i)),P(1.02f,6,6));
    }
    b.Apply(t,"Current");b=new();t=Group("Navigation/WoodenBridge");
    for(int i=0;i<24;i++)b.Box(P(0,.005f,22.25f+i*.5f),P(6.4f,.22f,.48f),Pick(plank,honey,"C18451"));
    Block(t,P(0,-.04f,28),P(6.4f,.31f,12.15f));
    foreach(int k in new[]{-1,1}){
       b.Box(P(k*2.4f,-.25f,28),P(.55f,.58f,12),oak);
       foreach(float h in new[]{.65f,1.29f})b.Box(P(k*2.96f,h,28),P(.18f,.17f,12),plank);
       Block(t,P(k*2.96f,.71f,28),P(.33f,1.5f,12));
       for(int i=0;i<=4;i++){
          V q=P(k*2.96f,0,22+i*3);
          b.Tube(q-2*U,.29f,.21f,3.59f,oak,8);b.Tube(q+U*1.59f,.26f,.26f,.15f,honey,8);
          if(i%4==0)Put("Lantern",t,q);
       }
    }b.Apply(t,"Bridge");
    t=Group("Environment/RiverBanks");b=new();
    for(int i=-49;i<=49;i++)if(Abs(i)>4)foreach(int k in new[]{-1,1}){
       V q=P(i,-.26f,River(i)+4.24f*k);
       b.Gem(q,P(.76f,R.Range(.44f,1.16f),.92f),Pick(rock,stone,"626C68"),6);
       if(i%3==0)b.Gem(q+P(0,.58f,k*.38f),P(.89f,.59f,.64f),lime);
    }
    b.Apply(t,"Shore",true);
    for(int i=0;i<4;i++){
       b=new();b.Tube(V.zero,.49f,.23f,4.8f,bark,8);
       if(i==3)for(int j=0;j<4;j++)b.Tube(U*(2+j*1.52f),2.45f-.39f*j,0,3.6f,j%2==0?"245849":"30705B",9);
       else {
          for(int j=0;j<6;j++){
             V v=Rad(j*PI/3)*1.48f;
             b.Box(v*.55f+U*3.4f,P(.24f,2.55f,.28f),oak,38,j*60);
             b.Gem(v+U*R.Range(4.45f,5.46f),P(1.97f,1.91f,1.99f),Pick("32613F","477D3E","558635"),8);
          }
          b.Gem(U*6.38f,P(2.52f,2.41f,2.53f),new[]{"77A337","9CAF38","569446"}[i],9);
       }
       Module("Grove"+i,b,U*2,P(.85f,4,.85f));
    }
    var trees=Group("Environment/Vegetation");var sites=new List<V>();b=new();var cliff=new Batch();
    for(int i=0;i<3000;i++){
       float x=R.Range(-49f,49f),z=R.Range(-49f,49f),a=Abs(x),r=Abs(z-River(x));
       V p=P(x,Ground(x,z),z);
       if(a<6||r<6||x>24&&z< -28&&x<49&&z> -49||a<37&&z>-29&&z<34||z< -27&&x>0&&Abs(z+12.3f+.676f*x)<5)continue;
       if(sites.Any(v=>(v-p).sqrMagnitude<13))continue;
       sites.Add(p);Put("Grove"+R.Range(0,4),trees,p-U*.25f,R.Range(0,360),R.Range(.67f,1.18f));
       if(i%4==0&&!(x>20&&z< -24))cliff.Gem(p+V.right*1.74f,P(1.68f,1.91f,1.49f),rock,7);
    }
    foreach(int k in new[]{-1,1}){
       for(int j=0;j<4;j++)Put("Grove"+(j%3),trees,P(k*(j%2==0?12:35),0,new[]{15,7,-14,-9}[j]),45*j,.76f);
    }
    for(int i=0;i<4200;i++){
       float x=R.Range(-49f,49f),z=R.Range(-49f,49f),a=Abs(x);
       if(a<3.75f||Abs(z)<3.66f||x*x+z*z<155||Abs(z-River(x))<5||a>14&&a<35&&z>-25&&z<20||x>0&&z<0&&Abs(z+12.3f+.676f*x)<3.2f)continue;
       V p=P(x,Ground(x,z),z);
       if(i%13==0)b.Gem(p,P(.86f,.74f,.85f),Pick(green,lime));
       else {
          float h=R.Range(.16f,.49f);
          b.Tube(p,.13f,0,h,Pick("638B36","AAC74A"),4);
          if(i%3==0)b.Gem(p+U*h,V.one*.123f,Pick("FFF3B5",gold,rose,"BE92DC"),5);
       }
    }
    b.Apply(trees,"Understory");cliff.Apply(Group("Environment/Cliffs"),"Boulders",true);
    b=new();t=Group("Landmarks/HiddenCave");t.position=P(35,0,-36);t.rotation=Quaternion.Euler(0,124,0);
    for(int j=0;j<5;j++){
       foreach(int i in new[]{-1,1}){
          b.Gem(P(4.76f*i,1.8f,j*1.85f),P(2.7f,4.2f,2.33f),Pick(rock,"5B6862"),7);
          b.Gem(P(i*4,5.12f,j*1.85f),P(2.5f,1.38f,2.18f),green);
          Block(t,P(3.26f*i,2,j*1.85f),P(2.4f,5,2));
       }
       b.Gem(P(0,5.86f,j*1.83f),P(4.1f,2.47f,2.18f),rock,7);
       b.Gem(P(.1f,7.4f,j*1.83f),P(3.6f,1.36f,2),green);
    }
    b.Box(P(0,2,6.44f),P(5,6,2),"20232B");Block(t,P(0,2,5.7f),P(5,6,2));
    b.Box(P(0,2.6f,4.86f),P(5.4f,5.45f,.25f),"151822");
    b.Box(P(0,.015f,3),P(4.8f,.075f,6),"393737");
    foreach(int i in new[]{-1,1}){
       V q=P(i*1.92f,0,-1.46f);b.Tube(q,.13f,.13f,1.82f,oak);
       b.Gem(q+2*U,P(.25f,.62f,.25f),fire);LightAt(t,q+U*2);
    }
    b.Apply(t,"Grotto");
 }
 static void Markers(){
    var t=Group("Gameplay/Boundaries");
    foreach(int i in new[]{-1,1}){
       Block(t,P(49.8f*i,2,0),P(.4f,12,100));Block(t,P(0,2,49.8f*i),P(100,12,.4f));
       Put("Banner",Group("Props/Banners"),P(i*2.9f,0,-42));
       Put("Lantern",Group("Landmarks/ForestGate"),P(i*3.36f,0,46));
    }
    var b=new Batch();b.Tube(P(0,.03f,-42),2,2,.056f,rock,24);b.Tube(P(0,.086f,-42),1.73f,1.73f,.019f,pale,24);
    b.Box(P(0,.11f,-42),P(1.56f,.015f,1.56f),gold,0,45);b.Apply(Group("Gameplay/SpawnStone"),"SpawnStone");
    Group("Gameplay/PlayerSpawn").position=P(0,.13f,-42);
    Group("Gameplay/InteractionPoints/NPCInteractionPoint").position=P(-27,0,-22.5f);
    Group("Gameplay/InteractionPoints/ShopInteractionPoint").position=P(27,0,6);
    Group("Gameplay/InteractionPoints/BlacksmithInteractionPoint").position=P(27,0,-23);
    foreach(string s in new[]{"ForestExit","CaveEntrance"}){
       var g=Group("Gameplay/AreaEntrances/"+s);g.position=s=="ForestExit"?P(0,0,46):P(35,0,-36);
       Block(g,U,P(3.6f,3,3),true);
    }
 }
 static void CameraRig(){
    RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=ColorOf("CEDFFF");RenderSettings.ambientEquatorColor=ColorOf("A4A3AE");RenderSettings.ambientGroundColor=ColorOf("806456");
    var l=Group("Lighting/Sun").gameObject.AddComponent<Light>();l.type=LightType.Directional;l.color=ColorOf("FFF1CE");l.intensity=1.54f;l.transform.rotation=Quaternion.Euler(49,128,0);l.shadows=LightShadows.Soft;l.shadowStrength=.78f;RenderSettings.sun=l;
    var v=Group("Lighting/Autumn").gameObject.AddComponent<Volume>();v.isGlobal=true;v.priority=10;
    var profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,dir+"/Autumn.asset");
    T Add<T>() where T:VolumeComponent {var component=profile.Add<T>();AssetDatabase.AddObjectToAsset(component,profile);return component;}
    var bloom=Add<Bloom>();bloom.intensity.Override(.23f);bloom.threshold.Override(1.14f);
    var grade=Add<ColorAdjustments>();grade.contrast.Override(8);grade.saturation.Override(9);
    Add<Vignette>().intensity.Override(.17f);Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
    EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);v.sharedProfile=profile;
    var c=Group("Cameras/Village Camera").gameObject.AddComponent<Camera>();c.tag="MainCamera";c.orthographic=true;c.nearClipPlane=.05f;c.orthographicSize=27;c.transform.rotation=Quaternion.Euler(46,0,0);c.transform.position=U*1.8f-c.transform.forward*38;
    c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=ColorOf("203C39");c.GetUniversalAdditionalCameraData().renderPostProcessing=true;
    c.gameObject.AddComponent<AudioListener>();
    var player=Group("Gameplay/Explorer");player.position=P(0,.14f,-42);
    var motor=player.gameObject.AddComponent<CharacterController>();motor.height=1.85f;motor.radius=.38f;motor.center=U*.925f;motor.stepOffset=.36f;
    var b=new Batch();b.Tube(U*.15f,.48f,.25f,1.03f,rose);b.Gem(U*1.4f,V.one*.41f,wall);b.Tube(U*1.66f,.75f,.13f,.46f,blue);b.Tube(U*1.63f,.78f,.78f,.095f,gold);
    b.Apply(player,"Explorer");player.gameObject.AddComponent<VillageWalker>().view=c;
 }
 static System.Action[] stages={Terrain,Plaza,()=>{for(int i=0;i<4;i++)House(i);},RiverAndForest,Markers,CameraRig};
 static Scene scene;static int current;
 public static string StartRevision(){
    output="Village_01_Final";
    return Step(0);
 }
 public static string Step(int index){
    if(Application.isPlaying||EditorApplication.isCompiling||Application.dataPath.Split('/')[^2]!="Mountain_B_MapPrototype")throw new System.Exception("Check target and Editor");
    if(index==0){
       for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new System.Exception("Unsaved scene");
       dir=Root+"/"+output;
       if(Directory.Exists(dir)||File.Exists(dir+".meta"))throw new System.Exception("Village_01 exists. Keep existing assets, choose a fresh output name in source.");
       foreach(string sub in new[]{"Meshes","Materials","Prefabs"})Directory.CreateDirectory(dir+"/"+sub);
       AssetDatabase.Refresh();mats=new();modules=new();current=0;
       scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=Obj("Village_Prototype_01",null);
    }
    if(index!=current||!root||SceneManager.GetActiveScene()!=scene)throw new System.Exception("Unexpected stage or scene");
    var old=R.state;try{R.InitState(Seed+index);stages[index]();current++;}finally{R.state=old;}
    return $"stage {current}, objects {root.GetComponentsInChildren<Transform>().Length}, materials {mats.Count}, modules {modules.Count}";
 }
 public static string Save(){
    string path=dir+"/Village_Prototype_01.unity";
    if(current!=6||!root||scene!=SceneManager.GetActiveScene()||File.Exists(path)||File.Exists(path+".meta"))throw new System.Exception("Unsafe save");
    if(!EditorSceneManager.SaveScene(scene,path))throw new System.Exception("Save failed");
    Focus();return path;
 }
 [MenuItem(Menu+"Build Village")] public static void Build(){
    output="Village_01";
    if(Directory.Exists(Root+"/"+output)){
       output="Village_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
       if(!EditorUtility.DisplayDialog("Village","Village_01 exists. Create separate "+output+" and preserve all existing assets?","New copy","Cancel"))return;
    }
    for(int i=0;i<6;i++)Step(i);
    Save();
 }
 [MenuItem(Menu+"Focus Village")] public static void Focus(){var s=SceneView.lastActiveSceneView;if(s)s.LookAt(U,Quaternion.Euler(53,0,0),55,true,true);}
 [MenuItem(Menu+"Validate Village")] public static void Validate(){Debug.Log(Check());}
 public static string Check(){
    Physics.SyncTransforms();var g=GameObject.Find("Village_Prototype_01");
    var broken=g.GetComponentsInChildren<MeshFilter>().Count(f=>!f.sharedMesh);
    var missing=g.GetComponentsInChildren<Renderer>().Count(r=>r.sharedMaterials.Any(m=>!m||!m.shader.isSupported));
    return $"objects={g.GetComponentsInChildren<Transform>().Length}, missingMeshes={broken}, badRenderers={missing}, colliders={g.GetComponentsInChildren<Collider>().Length}, cameras={g.GetComponentsInChildren<Camera>().Length}";
 }
}

