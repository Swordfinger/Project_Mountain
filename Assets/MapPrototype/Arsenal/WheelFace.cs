using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class WheelFace:MaskableGraphic {
    public DuelHero hero;
    static Color C(int r,int g,int b,float alpha=1)=>new Color(r/255f,g/255f,b/255f,alpha);
    public static Vector2 At(float angle,float radius)=>new Vector2(Sin(angle*Deg2Rad),Cos(angle*Deg2Rad))*radius;
    protected override void OnPopulateMesh(VertexHelper mesh){
        mesh.Clear();if(!hero||hero.wheel==null||!hero.wheel.open)return;
        var w=hero.wheel;
        var bronze=C(169,120,68);var gold=C(255,219,138);var dim=C(98,69,46);
        void Ring(float inner,float outer,float from,float to,Color a,Color b){
            int n=Max(1,CeilToInt((to-from)/3));int k=mesh.currentVertCount;
            for(int j=0;j<=n;j++){
                float u=Lerp(from,to,j/(float)n);
                mesh.AddVert(At(u,inner),a,Vector2.zero);mesh.AddVert(At(u,outer),b,Vector2.zero);
                if(j>0){mesh.AddTriangle(k,k+1,k+2);mesh.AddTriangle(k+1,k+3,k+2);k+=2;}
            }
        }
        void Line(float radius,float size,Color c)=>Ring(radius,radius+size,0,360,c,c);
        void Gem(float a,float r,float sz,Color c){
            int k=mesh.currentVertCount;var p=At(a,r);var x=At(a+90,sz*.72f);var y=At(a,sz);
            mesh.AddVert(p-y,c,Vector2.zero);mesh.AddVert(p+x,c,Vector2.zero);mesh.AddVert(p+y,c,Vector2.zero);mesh.AddVert(p-x,c,Vector2.zero);
            mesh.AddTriangle(k,k+1,k+2);mesh.AddTriangle(k,k+2,k+3);
        }
        Ring(0,218,0,360,C(27,33,33),C(18,14,18,.97f));
        Ring(218,238,0,360,C(10,7,12,.78f),Color.clear);
        Line(217,1.2f,bronze);Line(209,2,bronze);Line(205,1,dim);
        float step=360f/w.count;
        for(int i=0;i<w.count;i++){
            float a=step*i;bool focus=i==w.selected;
            bool ready=w.Owned(i);bool empty=!ready;
            float left=a-step*.5f+.7f,right=a+step*.5f-.7f;
            Color tone=focus?ready?gold:C(227,132,86):empty?dim:bronze;
            Ring(105,focus?213:205,left,right,tone,tone);
            Ring(106.5f,focus?211:204,left+.55f,right-.55f,focus?C(98,60,26):empty?C(32,29,31):C(41,48,47),focus?C(154,93,36):empty?C(30,25,26):C(42,32,31));
            if(focus){
                Ring(214,230,left,right,C(255,182,61,.36f),Color.clear);
                Ring(209,213,left,right,gold,gold);Gem(a,219,6,gold);
            }
            if(i==hero.arm)Ring(106,109,left+3,right-3,C(96,221,178),C(161,242,206));
            Gem(left-.7f,210,5,bronze);Gem(left-.7f,210,2,gold);
        }
        for(int i=0;i<96;i++){
            float a=i*3.75f;
            Ring(212,i%3==0?216:214,a-.18f,a+.18f,bronze,bronze);
        }
        Ring(0,101,0,360,C(24,35,35),C(21,23,26));Line(100,1.4f,gold);Line(96,.6f,bronze);
        for(int j=0;j<4;j++)Gem(j*90,101,4,gold);
    }
}