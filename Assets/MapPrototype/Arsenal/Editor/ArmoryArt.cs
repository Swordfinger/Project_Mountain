using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using System.IO;

public class ArmoryArt {
 public const string D="Assets/MapPrototype/Arsenal/";
 public const string P=D+"Art/";
 const int ink=0x251b2b,gold=0xf2aa39,hi=0xffec97,steel=0x95b6db,light=0xeaffff,red=0xb33827;
 readonly Color32[] px=new Color32[96*96];
 void Put(int x,int y,int c,int a=255){
    if(x>=0&&y>=0&&x<96&&y<96)px[y*96+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)a);
 }
 void Line(int x,int y,int u,int v,int c,int rad=0){
    int n=Max(1,Max(Abs(x-u),Abs(y-v)));for(int i=0;i<=n;i++)for(int j=-rad;j<=rad;j++)for(int k=-rad;k<=rad;k++)
        Put(x+j+RoundToInt((u-x)*i/(float)n),y+k+RoundToInt((v-y)*i/(float)n),c);
 }
 void Circle(int x,int y,int r,int c){for(int a=-r;a<=r;a++)for(int b=-r;b<=r;b++)if(a*a+b*b<=r*r)Put(x+a,y+b,c);}
 public Sprite Save(string name,int pivot=48,float ppu=25){
    var t=new Texture2D(96,96,TextureFormat.RGBA32,false){name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
    t.SetPixels32(px);t.Apply();var file=P+name+".asset";if(File.Exists(file))throw new System.Exception("Exists: "+file);
    AssetDatabase.CreateAsset(t,file);var s=Sprite.Create(t,new Rect(0,0,96,96),new Vector2(.5f,pivot/96f),ppu,0,SpriteMeshType.FullRect);
    s.name=name;AssetDatabase.AddObjectToAsset(s,file);EditorUtility.SetDirty(t);AssetDatabase.SaveAssetIfDirty(t);return s;
 }
 void Arm(int index,int ox=48,int oy=18){
    int x=ox,y=oy;
    if(index==1){
        Line(x,y-16,x,y+32,ink,2);Line(x,y-16,x,y+33,0x794231,1);Line(x-1,y-15,x-1,y+33,gold);
        for(int i=-13;i<30;i+=8)Line(x-2,y+i,x+2,y+i+1,gold);
        Circle(x,y+35,10,ink);Circle(x,y+35,9,gold);Circle(x,y+35,7,0x59333f);Circle(x,y+35,6,ink);
        for(int i=-7;i<=7;i++){int r=(7-Abs(i))*2/3;Line(x-r,y+36+i,x+r,y+36+i,0x3854ca);Line(x-r,y+36+i,x,y+36+i,0x58dfff);}
        Line(x-1,y+34,x-1,y+40,light);Line(x-7,y+42,x-5,y+46,hi);Line(x+7,y+42,x+5,y+46,hi);
        Circle(x,y-15,2,hi);return;
    }
    int length=index==0?59:index==2?17:38,grip=index==2?6:12;
    if(index!=4){Line(x,y-grip,x,y+4,ink,2);
    for(int j=-grip;j<4;j+=3)Line(x-1,y+j,x+1,y+j+1,index==0?0x985736:red);
    Circle(x,y-grip,2,gold);Put(x,y-grip,hi);}
    for(int i=0;i<=length;i++){
        int xc=x+(index>=3?i*i/300:0),r=index==0?5:index==2?2:1;
        r=Min(r,(length-i)/2);Line(xc-r-1,y+4+i,xc+r+1,y+4+i,ink);
        Line(xc-r,y+4+i,xc+r,y+4+i,index==4?0x382736:steel);
        Put(xc-r,y+4+i,index==4?0x644356:light);
        if(index==0){Put(xc+r,y+4+i,light);if(i<48)Line(xc-2,y+4+i,xc+1,y+4+i,0x445270);if(i%6==0)Put(xc,y+4+i,gold);}
    }
    if(index==4){Line(x-3,y+4,x+3,y+4,gold,1);Line(x,y+7,x-5,y+16,red,1);Line(x-5,y+16,x-9,y+11,red);return;}
    int w=index==0?11:index==3?5:4;
    for(int k=-1;k<=1;k+=2){
        Line(x,y+5,x+w*k,y+3,ink,2);Line(x,y+5,x+w*k,y+3,gold,1);Line(x,y+6,x+w*k,y+4,hi);
    }
    Circle(x,y+5,index==0?4:2,0x87352b);Circle(x,y+5,1,hi);
 }
 public static Sprite Glove(){
    var a=new ArmoryArt();a.Circle(48,48,3,ink);a.Circle(48,48,2,0x965434);
    a.Line(46,49,49,49,0xf4b676);a.Line(47,48,49,48,0xc87842);a.Put(49,47,gold);return a.Save("Grip");
 }
 public static Sprite Scabbard(){var a=new ArmoryArt();a.Arm(4);return a.Save("Katana/EmptySheath",22);}
 public static Sprite FX(string name,int kind){
    var t=new ArmoryArt();
    for(int x=-47;x<=47;x++)for(int y=-47;y<=47;y++){
        float d=Sqrt(x*x+y*y),a=Atan2(y,x);int alpha=0;
        if(kind==0)alpha=d>42&&d<46?235:d>35&&d<42?55:0;
        if(kind==1&&Abs(x)<(46-y)*.15f&&Abs(y)<46)alpha=x<0?255:163;
        if(kind==2)alpha=(int)(255*Pow(Clamp01(1-d/46),2));
        if(kind==3&&d<46){
            float b=Abs(Repeat(y+6,12)-6),c=Abs(Repeat(x+9+9*Floor((y+6)/12),18)-9);
            alpha=d>44?255:Abs(c+Max(0,b-3)*1.45f-8)<.82f||b>5.5f&&c<4?132:32+(int)(d*d*.036f);
        }
        if(kind==4&&d>37&&d<46&&y>0)alpha=RoundToInt(255*Sin(a));
        if(kind==5&&d<46)alpha=(int)(120*(1-d/46));
        if(kind==6&&d<46&&(d>44||Abs(d-34)<.8f||d>36&&Cos(18*a)>.84f||Abs(d*(.82f+.18f*Cos(5*a))-22)<.72f))alpha=240;
        if(kind==7&&d<44&&Abs(Sin(3*a)*d)<3)alpha=228;
        if(kind==8&&Abs(x)<46&&Abs(y)<Max(1,(x+46)/21))alpha=(x+47)*255/94;
        if(alpha>0)t.Put(48+x,48+y,0xffffff,alpha);
    }
    return t.Save(name,48,96);
 }
 public static string Forge(){
    var result="";var ink=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(ink,P+"Ink.mat");
    string[] names={"Greatsword","Staff","Knives","Katana"};
    for(int i=0;i<4;i++){
        string path=names[i]+"/";Directory.CreateDirectory(P+path);AssetDatabase.Refresh();
        var a=new ArmoryArt();a.Arm(i);var w=ScriptableObject.CreateInstance<WeaponDefinition>();w.index=i;
        w.held=a.Save(path+"Hand",18);
        if(i==3){var sheath=new ArmoryArt();sheath.Arm(4);w.sheath=sheath.Save(path+"Sheath",22);}
        if(i==2)w.missile=a.Save(path+"Projectile",25);
        var item=ScriptableObject.CreateInstance<ValeItem>();item.title=new[]{"巨剑","法杖","飞刀","太刀"}[i];item.slot=0;
        var icon=new ArmoryArt();icon.Arm(i,48,i==0?23:i==2?42:33);if(i==2){icon.Arm(i,36,35);icon.Arm(i,60,35);}
        item.icon=icon.Save(path+"Icon");w.item=item;
        AssetDatabase.CreateAsset(item,D+"Data/"+names[i]+"Item.asset");
        var p=new GameObject(names[i]);var s=p.AddComponent<SpriteRenderer>();s.sprite=w.held;s.sharedMaterial=ink;
        w.pickup=PrefabUtility.SaveAsPrefabAsset(p,D+"Prefabs/"+names[i]+".prefab");Object.DestroyImmediate(p);
        AssetDatabase.CreateAsset(w,D+"Data/"+names[i]+".asset");result+=w.item.title+" "+w.held.pivot+" ";
    }
    var r=ScriptableObject.CreateInstance<DuelRules>();r.ink=ink;r.arms=System.Array.ConvertAll(names,n=>AssetDatabase.LoadAssetAtPath<WeaponDefinition>(D+"Data/"+n+".asset"));
    r.ring=FX("Ring",0);r.shard=FX("Spire",1);r.orb=FX("Core",2);r.hex=FX("Ward",3);r.moon=FX("Moon",4);r.burn=FX("Ash",5);r.rune=FX("Circle",6);r.flake=FX("Cross",7);r.trail=FX("Trace",8);
    AssetDatabase.CreateAsset(r,D+"Data/Rules.asset");return result;
 }
}
