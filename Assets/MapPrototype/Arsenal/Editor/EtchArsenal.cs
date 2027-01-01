using UnityEngine;
using UnityEditor;
using System.IO;
using static UnityEngine.Mathf;
using static ArtKind;
public sealed class EtchArsenal {
    const string Root="Assets/MapPrototype/Arsenal/";
    const string Path=Root+"Resources/ArsenalPalette.prefab";
    Texture2D atlas;
    Sprite[] Sheet(string name,int size,int count,System.Action<int> paint){
        int w=size*4,h=size*((count+3)/4);
        atlas=new Texture2D(w,h,TextureFormat.RGBA32,false){name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        atlas.SetPixels32(new Color32[w*h]);var arr=new Sprite[count];
        for(int i=0;i<count;i++){ox=i%4*size;oy=i/4*size;paint(i);}
        atlas.Apply();string path=Root+"Art/"+name+".asset";AssetDatabase.CreateAsset(atlas,path);
        for(int i=0;i<count;i++){
            var s=Sprite.Create(atlas,new Rect(i%4*size,i/4*size,size,size),Vector2.one*.5f,size,0,SpriteMeshType.FullRect);
            s.name=name+"_"+i;arr[i]=s;AssetDatabase.AddObjectToAsset(s,path);
        }
        EditorUtility.SetDirty(atlas);AssetDatabase.SaveAssetIfDirty(atlas);return arr;
    }
    int ox,oy;
    void Rune(int i){
        for(int x=0;x<96;x++)for(int y=0;y<96;y++){
            float u=(x-47.5f)/46,v=(y-47.5f)/46,d=Sqrt(u*u+v*v),a=Atan2(v,u);
            float b=Abs(u),c=Abs(v),alpha=0,tone=1;
            switch(i){
            case 0: // star
                alpha=Max(Pow(Clamp01(1-d),4),Max(0,1-Abs(u*v)*145)*(1-d));if(b+c<.13f)alpha=1;break;
            case 1: // crystal
                float edge=Min((1-v)*.38f,(v+1)*.84f);
                if(b<edge){alpha=.95f;tone=b>edge-.055f?1:u>v*.13f?.5f+.32f*v:.89f;if(Abs(u-v*.13f)<.03f)tone=1;}
                break;
            case 2: // etched seal
                float wave=Abs(Cos(a*6)),f=Abs(Repeat(a*12/PI+.5f,1)-.5f);
                if(Abs(d-.97f)<.012f||Abs(d-.79f)<.01f||Abs(d-(.54f+.22f*wave))<.016f||d>.81f&&d<.94f&&Abs(f-Abs(d-.87f)*3)<.063f)alpha=.88f;
                else if(d<.97f)alpha=.14f*d;break;
            case 3:alpha=Pow(Clamp01(1-d),2.4f);break;
            case 4:float n=Sin(u*12)*.09f+Sin(u*27)*.052f+Sin(u*49)*.04f;
                alpha=Clamp01(1-Abs(v-n)*13)*(1-u*u);break;
            case 5:alpha=Clamp01((1-d)*2)*(d<.95f+.04f*Sin(11*a)?1:0)*(.7f+.25f*Cos(a*6+d*15));break;
            case 6:alpha=Pow(Clamp01(1-c*1.8f),3)*(1-u*u);break;
            case 7:alpha=Clamp01(1-Abs(d-.9f)*11)*(.65f+.33f*Cos(5*a));break;
            }
            if(alpha>0)atlas.SetPixel(ox+x,oy+y,new Color(tone,tone,tone,alpha));
        }
    }
    static Color ColorOf(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    void Glyph(int i){
        ArtKind k=(ArtKind)i;
        int glow=i<=4?0xffad42:i<=8?0x6adeff:i<=14?0xff7055:0x79bfff;
        int metal=0xffefd0,white=0xfffdea;
        void P(int x,int y,int tint,int rad=0){
            for(int a=-rad;a<=rad;a++)for(int b=-rad;b<=rad;b++)
                if(x+a>=0&&x+a<40&&y+b>=0&&y+b<40)atlas.SetPixel(ox+x+a,oy+y+b,ColorOf(tint));
        }
        void L(int x,int y,int u,int v,int col,int rad=0){
            int m=Max(1,Max(Abs(x-u),Abs(y-v)));for(int j=0;j<=m;j++)P(RoundToInt(Lerp(x,u,j/(float)m)),RoundToInt(Lerp(y,v,j/(float)m)),col,rad);
        }
        void Arc(int r,int start,int end,int tint){
            for(int j=start;j<=end;j++){float a=j*Deg2Rad;P(20+RoundToInt(r*Cos(a)),20+RoundToInt(r*Sin(a)),tint,j>start+30&&j<end-40?1:0);}
        }
        void Blade(int x,int y,int u,int v){
            L(x,y,u,v,0x32263c,2);L(x,y,u,v,glow,1);L(x,y+1,u,v+1,white);
            L(x-3,y+3,x+3,y-3,metal,1);L(x-4,y-4,x,y,0xcc6741,1);P(x,y,white);
        }
        switch(k){
        case Frost:case Crack:
            for(int j=-1;j<2;j++){int x=20+j*8;int y=35-Abs(j)*10;L(x-4,8,x+j*5,y,glow,1);L(x+4,8,x+j*5,y,glow,1);L(x,7,x+j*5,y,white);}
            L(5,7,34,7,metal);if(k==Crack)L(17,6,23,3,glow,1);break;
        case Spin:case Pulse:case Moon:case Slip:
            Arc(14,-110,144,glow);Arc(11,-118,99,white);
            if(k==Pulse){Arc(8,0,360,glow);Arc(15,140,245,glow);}
            if(k==Spin)Blade(12,12,27,27);
            if(k==Slip)for(int j=0;j<3;j++)L(3,10+j*6,17,10+j*6,metal);
            if(k==Moon)Arc(7,-65,91,glow);break;
        case Beam:case Pierce:case Rain:
            for(int j=-1;j<=1;j++)L(9+j*5,9-j*5,30+j*5,30-j*5,j==0?white:glow,k==Beam?1:0);
            if(k==Pierce)Blade(15,15,32,32);if(k==Beam)Arc(8,90,270,0xc48cff);break;
        case Fan:for(int j=0;j<8;j++){float a=j*PI/4;L(20+(int)(6*Cos(a)),20+(int)(6*Sin(a)),20+(int)(16*Cos(a)),20+(int)(16*Sin(a)),j%2==0?metal:glow,1);}break;
        case Back:Blade(18,15,34,30);for(int j=0;j<2;j++){L(4+j*6,18,11+j*6,25,glow,1);L(4+j*6,18,11+j*6,11,glow,1);}break;
        default:if(k==Cross)L(8,32,32,8,glow,2);if(k==Draw)L(2,18,37,21,white,1);
            if(k==Lift)Arc(15,-110,42,glow);if(k==Slam)Arc(15,55,183,glow);Blade(11,11,33,33);break;
        }
        for(int j=0;j<3;j++)P(7+j*4,26+j*4,metal);
    }
    public static string Bake()=>new EtchArsenal().Create();
    string Create(){
        if(Application.isPlaying||File.Exists(Path)||File.Exists(Root+"Art/Inlays.asset")||File.Exists(Root+"Art/Sigils.asset"))return "skip";
        Directory.CreateDirectory(Root+"Resources");AssetDatabase.Refresh();
        var go=new GameObject("ArsenalPalette");var lib=go.AddComponent<ArsenalPalette>();
        lib.icons=Sheet("Inlays",40,System.Enum.GetValues(typeof(ArtKind)).Length,Glyph);
        lib.marks=Sheet("Sigils",96,8,Rune);
        var child=new GameObject("Edge afterglow");child.transform.SetParent(go.transform,false);
        var tr=lib.bladeTrail=child.AddComponent<TrailRenderer>();tr.sharedMaterial=TuneArms.Rules.ink;
        tr.time=.105f;tr.minVertexDistance=.025f;tr.numCapVertices=2;tr.emitting=false;
        tr.widthCurve=AnimationCurve.EaseInOut(0,1,1,0);tr.startColor=Color.white;tr.endColor=Color.clear;
        var saved=PrefabUtility.SaveAsPrefabAsset(go,Path);Object.DestroyImmediate(go);return saved.name;
    }
}