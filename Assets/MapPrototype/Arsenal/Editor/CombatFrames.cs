using UnityEngine;
using UnityEditor;
using System.IO;

// Reuse Wayfarer proportions. Compose an unarmed upper body over its attack stride
// so each weapon socket can have a distinct sweep, without the village short sword.
public static class CombatFrames {
    public static string Bake(){
        var r=TuneArms.Rules;
        string path=ArmoryArt.D+"Motion/Footwork.asset";
        if(Application.isPlaying||File.Exists(path))throw new System.Exception("Already built or playing");
        var sheet=new Texture2D(512,512,TextureFormat.RGBA32,false){name="Footwork",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        for(int d=0;d<8;d++)for(int f=0;f<8;f++){
            int bend=f>=2&&f<=5?3:0;
            int side=Mathf.RoundToInt(Mathf.Sin(d*Mathf.PI/4));
            var legs=new ValePixels();legs.Draw(d,3,f,8,0,false,false);
            var chest=new ValePixels();chest.Draw(d,0,0,4,0,false,false);
            var pixels=legs.Data;
            for(int y=20-bend;y<64;y++)for(int x=0;x<64;x++){
                int col=x-side*2;
                pixels[y*64+x]=y+bend<64&&col>=0&&col<64?chest.Data[(y+bend)*64+col]:default;
            }
            sheet.SetPixels32(f*64,d*64,64,64,pixels);
        }
        sheet.Apply();AssetDatabase.CreateAsset(sheet,path);
        r.stride=new Sprite[64];
        for(int i=0;i<64;i++){
            var sp=Sprite.Create(sheet,new Rect(i%8*64,i/8*64,64,64),new Vector2(.5f,6/64f),25,0,SpriteMeshType.FullRect);
            sp.name="Stance_"+i;AssetDatabase.AddObjectToAsset(sp,path);r.stride[i]=sp;
        }
        EditorUtility.SetDirty(sheet);AssetDatabase.SaveAssetIfDirty(sheet);
        r.glove=ArmoryArt.Glove();
        var katana=r.arms[3];katana.sheath=ArmoryArt.Scabbard();
        EditorUtility.SetDirty(katana);AssetDatabase.SaveAssetIfDirty(katana);
        EditorUtility.SetDirty(r);AssetDatabase.SaveAssetIfDirty(r);return r.stride.Length+" frames "+katana.sheath.name+" "+r.glove.name;
    }
}
