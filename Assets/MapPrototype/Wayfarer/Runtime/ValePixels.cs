using UnityEngine;
using static UnityEngine.Mathf;

// Logical pixel coordinates: centre x, y measured from the soles.
// Compose far limbs, cloak, tunic, face, close limbs and blade in painter order.
public sealed class ValePixels {
 const int Ink=0x241924,Dark=0x39202a,Skin=0xffca8c,Peach=0xd77b51,Hair=0x4b2b2b,Chestnut=0x774334,Light=0xb56842,Gold=0xf2b754,Shine=0xffeb9a,
    White=0xffead0,Blue=0x31516b,Green=0x365448,Mint=0x69965d,Steel=0xa7becb;
 const int Size=64;
 public Color32[] Data=>pixels;
 Color32[] pixels=new Color32[Size*Size];
 void Dot(int x,int y,int c){
    x+=32;y+=6;if(x<0||x>=64||y<0||y>=64)return;
    pixels[y*64+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
 }
 void Rect(int x,int y,int w,int h,int c){for(int j=0;j<h;j++)for(int i=0;i<w;i++)Dot(x+i,y+j,c);}
 void Oval(int x,int y,int w,int h,int c){
    for(int j=-h;j<=h;j++){int r=RoundToInt(w*Sqrt(Max(0,1-j*j/((h+.23f)*(h+.23f)))));Rect(x-r,y+j,2*r+1,1,c);}
 }
 void Line(int x,int y,int u,int v,int c,int r=0){
    int n=Max(1,Max(Abs(u-x),Abs(v-y)));
    for(int j=0;j<=n;j++){int a=RoundToInt(Lerp(x,u,j/(float)n)),b=RoundToInt(Lerp(y,v,j/(float)n));if(r>0)Oval(a,b,r,r,c);else Dot(a,b,c);}
 }
 public Texture2D Finish(string name){
    var t=new Texture2D(64,64,TextureFormat.RGBA32,false){name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
    t.SetPixels32(pixels);t.Apply(false,true);return t;
 }
 public static Sprite Wrap(Texture2D t)=>Sprite.Create(t,new UnityEngine.Rect(0,0,64,64),new Vector2(.5f,6/64f),25,0,SpriteMeshType.FullRect);
 void Blade(int x,int y,float dx,float dy,int length){
    int bx=x+RoundToInt(dx*length),by=y+RoundToInt(dy*length);
    Line(x,y,bx,by,Ink,2);Line(x,y,bx,by,Steel,1);Line(x,y+1,bx,by+1,0xfff9dc);
    int a=RoundToInt(dy*4),b=RoundToInt(dx*4);
    Line(x-a,y+b,x+a,y-b,Dark,1);Line(x-a,y+b,x+a,y-b,Gold);Dot(x,y,Shine);
    Line(x,y,x-RoundToInt(dx*5),y-RoundToInt(dy*5),Hair,1);
    Dot(x-RoundToInt(dx*5),y-RoundToInt(dy*5),Gold);
 }
 public void Icon(int id){
    if(id==0){Blade(-7,14,.707f,.707f,29);return;}
    if(id==4||id==5){
       Line(-7,37,0,22,Gold);Line(7,37,0,22,Gold);Oval(0,19,8,9,Dark);Oval(0,19,7,8,Gold);Oval(0,19,5,6,id==4?0x269daa:0xcb632e);Oval(-2,22,2,2,White);return;
    }
    bool cape=id==3;int a=cape?0x69448b:id==2?0x677388:0x915032,b=cape?0xa979cb:id==2?0xbdcad2:0xd78a49;
    for(int i=0;i<26;i++){
       int w=cape?9+i/4:10+(i<9?4:0);
       Rect(-w,35-i,2*w+1,1,Ink);Rect(-w+1,35-i,2*w-1,1,a);
       Dot(-w+2,35-i,b);Dot(w-2,35-i,Gold);
       if(!cape&&i%4==0)Rect(-8,35-i,17,1,b);
    }
    Oval(0,36,7,4,Ink);Oval(0,35,6,3,Dark);Line(-10,35,0,27,Gold);Line(10,35,0,27,Gold);
    if(!cape)Rect(-10,14,21,4,Hair);else Line(0,26,-4,10,b,1);
    Oval(0,cape?27:16,2,2,Gold);Dot(0,cape?27:16,Shine);
 }
 public void Draw(int dir,int mode,int frame,int count,int armor,bool cape,bool sword,int npc=0){
    float angle=dir*PI/4,dx=Sin(angle),dy=Cos(angle),phase=2*PI*frame/count;
    int side=RoundToInt(dx),front=RoundToInt(-dy),sx=side==0?1:side;
    bool rear=front<0,profile=front==0,moving=mode==1||mode==2,run=mode==2,dodge=mode==4,attack=mode==3;
    float impulse=Sin(PI*(frame+1)/(count+1));
    float stride=moving?Sin(phase):dodge?(.25f+impulse*.85f):attack?.43f*impulse:mode==5?-.35f*impulse:0;
    int bounce=moving?RoundToInt(Abs(stride)*(run?3:2)):mode==0&&frame==1?1:0;
    int bend=dodge?RoundToInt(10*impulse):attack&&frame>=2&&frame<=5?3:mode==5?new[]{1,5,3,1}[frame]:0;
    int Y=17+bounce-bend, X=side*(run?2:dodge?RoundToInt(5*impulse):attack?2:0)-(mode==5?sx*(4-frame):0);
    int cloth=npc==1?0x753c31:npc==2?0x385567:armor==1?0x85472c:armor==2?0x63677a:Hair;
    int trim=armor==2?Steel:armor==1?0xc77736:0xaf643b;
    int moss=cape?0x553c82:Green,leaf=cape?0x9462ad:Mint;
    int hair=npc==1?0xae9787:npc==2?0x3a2620:Hair,hi=npc==1?0xf5dabc:Chestnut;
    void Cloak(){
        for(int j=0;j<23;j++){
           int mid=X-RoundToInt(dx*j*(run||dodge?.55f:.23f))+RoundToInt(Sin(phase+j*.22f)*j*.084f);
           int w=(profile?5:8)+j/5;
           int y=Y+13-j;
           Rect(mid-w,y,2*w+1,1,Ink);Rect(mid-w+1,y,2*w-1,1,j==21?Gold:j==20?0x9b6336:moss);
           if(j<20){
              if(j>6)Dot(mid+3+j/5,y,leaf);
              if(j>10)Dot(mid-4-j/4,y,Dark);
              if(rear&&j==14)Line(mid-3,y,mid,y-3,Gold);
              Dot(mid-w+2,y,leaf);Dot(mid-3,y,leaf);Dot(mid+w-3,y,0x302737);}
           if(j==19)for(int k=-8;k<=8;k+=4)Dot(mid+k,y,Gold);
        }
    }
    void Leg(int sign){
       float swing=sign*stride;
       int bx=RoundToInt(sign*(profile?1:4)+dx*swing*(run?10:7)),by=RoundToInt(Max(0,swing)*(run?5:3)+dy*swing*2);
       int knee=(bx+X)/2+sign*2+side*(swing>0?2:0),h=Y/2+2+by/2;
       Line(X+sign*3,Y,knee,h,Ink,4);Line(X+sign*3,Y,knee,h,0x674238,3);
       Line(X+sign*3-1,Y,knee-1,h,0x9c6042,1);
       Line(knee,h,bx,by+3,Ink,3);Line(knee,h,bx,by+3,Hair,2);
       Rect(knee-3,h-1,7,2,trim);Dot(knee-2,h,Gold);
       Oval(bx+(profile?side:sign),by+2,4,2,Ink);Oval(bx+(profile?side:sign),by+2,3,1,Chestnut);Dot(bx-1,by+3,Light);
    }
    int handX=0,handY=0;
    void Arm(int sign){
        bool main=sign==sx;
        float swing=-stride*sign;
        int shoulder=X+sign*(profile?3:7);
        int x=shoulder+sign*2+RoundToInt(swing*dx*7),y=Y+1+RoundToInt(swing*-dy*4);
        if(main&&attack){x=X+sx*(frame<2?6:11);y=Y+(frame<2?13:6);}
        if(main){handX=x;handY=y;}
        Line(shoulder,Y+9,x,y,Ink,3);Line(shoulder,Y+9,x,y,armor==2?Steel:0xd69e6e,2);
        Oval(shoulder,Y+10,4,3,Ink);Oval(shoulder,Y+10,3,2,armor==0?leaf:trim);Rect(shoulder-2,Y+8,5,1,Gold);
        Oval(x,y+2,3,2,Hair);Rect(x-2,y+2,5,1,Light);Oval(x,y,2,2,Dark);Oval(x,y,1,1,Skin);
    }
    if(!rear)Cloak();
    Leg(-sx);Leg(sx);
    if(profile)Arm(-sx);
    Oval(X,Y+6,profile?6:8,9,Ink);Oval(X,Y+6,profile?5:7,8,cloth);
    for(int j=0;j<10;j++)Rect(X-2,Y+j,5,1,armor!=0?trim:White);
    Rect(X-6,Y+1,13,3,Dark);Rect(X-1,Y+1,3,3,Gold);Dot(X,Y+2,Hair);
    Rect(X-3,Y-6,7,7,Blue);Line(X-3,Y,X-3,Y-6,Gold);Line(X+3,Y,X+3,Y-6,Gold);
    Line(X-2,Y-3,X,Y-5,Gold);Line(X,Y-5,X+2,Y-3,Gold);Dot(X,Y-2,Shine);
    Oval(X-5,Y,3,3,Chestnut);Rect(X-7,Y+1,5,1,Light);Dot(X-5,Y,Gold);
    if(rear)Cloak();
    if(!profile)Arm(-sx);
    Arm(sx);
    if(!rear){
       for(int j=0;j<3;j++){Rect(X-5,Y+4+j*2,2,1,trim);Dot(X+4,Y+4+j*2,Gold);}
       Dot(X-1,Y-3,Shine);Rect(X+4,Y-2,3,3,Chestnut);Dot(X+5,Y,Gold);
    }
    Oval(X,Y+12,9,3,Ink);Oval(X,Y+12,8,2,moss);Line(X-7,Y+12,X,Y+9,Gold);Line(X,Y+9,X+7,Y+12,Gold);
    Oval(X,Y+9,1,1,Shine);Dot(X,Y+9,0x30b8d0);
    int cx=X+side*(dodge?RoundToInt(4*impulse):1),cy=Y+20;
    int pony=cx-(side==0?7:side*9);
    Oval(pony,cy-4,4,6,Ink);Oval(pony,cy-4,3,5,hair);Rect(pony-2,cy-2,5,2,Gold);
    Oval(cx,cy+1,10,9,Ink);Oval(cx,cy+1,9,8,hair);
    if(!rear){
        int face=cx+side*2;
        Oval(face,cy-2,7,6,Dark);Oval(face,cy-2,6,5,Peach);Oval(face+side,cy-2,5,4,Skin);
        foreach(int k in new[]{-1,1}){
            if(profile&&k!=side)continue;
            int x=face+k*3+side;
            Rect(x-1,cy-1,3,1,Hair);Rect(x-1,cy-4,2,3,Ink);Dot(x-1,cy-2,White);
            if(mode==5&&frame<2){Rect(x-1,cy-4,2,2,Skin);Rect(x-1,cy-3,3,1,Ink);}
            if(mode==0&&frame==3){Rect(x-1,cy-4,2,2,Skin);Dot(x,cy-3,Ink);}
        }
        Rect(face+side-1,cy-6,2,1,Hair);
        if(npc!=0){Oval(face,cy-7,5,3,hi);Rect(face-2,cy-6,5,1,Hair);}
    }
    for(int k=-3;k<=3;k++){
        int xx=cx+k*3,yy=cy+5-Abs(k);
        int len=rear?9:Abs(k)==3?6:2+Abs(k)%2;
        Line(xx,yy,xx-2,yy-len,Ink,2);Line(xx,yy+1,xx-2,yy-len+1,hair,2);
        Line(xx,yy+2,xx-2,yy,hi,1);Dot(xx-1,yy+2,npc==1?White:Light);
    }
    for(int k=-2;k<=2;k++){
        int ax=cx+k*3,ay=cy+8-Abs(k);
        Line(ax,ay,ax+2,ay+1,hi);Dot(ax-1,ay-2,npc==1?White:Light);
        if(k%2==0)Line(ax,ay-2,ax-2,ay-4,hair);
    }
    Line(cx-8,cy+1,cx-11,cy-2,hair,1);Dot(cx-10,cy-1,hi);
    if(profile){
        int a=cx+side*6;
        Rect(a-1,cy-4,2,3,Ink);Dot(a-1,cy-2,White);Dot(a+side*2,cy-4,Skin);Dot(a,cy-6,Dark);
        Line(cx-side*2,cy,cx-side*4,cy-4,Hair,1);
    }
    if(rear){Oval(cx,cy,5,4,hair);Rect(cx-3,cy-4,7,2,Gold);Oval(cx,cy-9,3,5,Ink);Oval(cx,cy-9,2,4,hi);}
    if(npc==0&&(sword||attack)){
        float a=attack?Lerp(-.8f,2.4f,frame/7f):.77f;
        Blade(handX+sx*2,handY+1,sx*Sin(a),Cos(a),sword?16:9);
        Oval(handX,handY,2,2,Dark);Oval(handX,handY,1,1,Peach);Dot(handX,handY+1,Skin);
    }
 }
}
