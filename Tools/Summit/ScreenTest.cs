using UnityEngine;
using Unity.Collections;
using System.IO;
using System.Collections;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
var h=UnityEngine.Object.FindAnyObjectByType<DuelHero>();
if(!Application.isPlaying||!h||!h.Hold)return "An isolated rehearsal needs h.Hold";
var camera=Camera.main;
var follow=camera.GetComponent<ElderFollow>();
var end=new WaitForEndOfFrame();
var dir=Path.GetFullPath("Screenshots/Arsenal/Rehearsal01");
if(Directory.Exists(dir))return "Exists: "+dir;
Directory.CreateDirectory(dir);
const int fps=30;
const int frames=18;
void WaveHeader(BinaryWriter o,int samples,int rate,int channels){
    int bytes=samples*2;
    o.BaseStream.Position=0;
    o.Write(0x46464952);o.Write(bytes+36);o.Write(0x45564157);o.Write(0x20746d66);
    o.Write(16);o.Write((short)1);o.Write((short)channels);o.Write(rate);
    o.Write(rate*channels*2);o.Write((short)(channels*2));o.Write((short)16);
    o.Write(0x61746164);o.Write(bytes);
}
void Act(int n){follow.zoom=6.5f;if(n==2)h.sounds.Play("equip",.38f,1,.1f,true);}
IEnumerator Reel(){
    int old=Time.captureFramerate;
    float oldScale=Time.timeScale;
    Texture2D photo=null;
    RenderTexture target=null,small=null;
    int samples=0;
    float peak=0;
    bool sound=false;
    int rate=AudioSettings.outputSampleRate;
    int channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
    int w=1280,ht=720;
    var o=new BinaryWriter(File.Open(Path.Combine(dir,"mix.wav"),FileMode.CreateNew));
    WaveHeader(o,0,rate,channels);
    int count=0;
    try{
        Time.captureFramerate=fps;
        Time.timeScale=1;
        yield return null;
        yield return end;
        var rt=RenderTexture.active;
        int sx=Screen.width,sy=Screen.height;
        File.WriteAllText(Path.Combine(dir,"capture.log"),sx+"x"+sy+" rate="+rate+" channels="+channels+"\n");
        target=RenderTexture.GetTemporary(sx,sy,0,RenderTextureFormat.ARGB32);
        small=RenderTexture.GetTemporary(w,ht,0,RenderTextureFormat.ARGB32);
        photo=new Texture2D(w,ht,TextureFormat.RGB24,false);
        sound=AudioRenderer.Start();
        File.AppendAllText(Path.Combine(dir,"capture.log"),"audio="+sound+"\n");
        for(int n=0;n<frames;n++){
            Act(n);
            yield return null;
            yield return end;
            if(sound){
                int size=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
                var wave=new NativeArray<float>(size,Allocator.Temp);
                if(!AudioRenderer.Render(wave)){wave.Dispose();throw new System.Exception("Render did not supply audio");}
                for(int i=0;i<size;i++){
                    float v=wave[i];
                    o.Write((short)RoundToInt(Clamp(v,-1,1)*32766));
                    peak=Max(peak,Abs(v));
                }
                wave.Dispose();samples+=size;
            }
            rt=RenderTexture.active;
            ScreenCapture.CaptureScreenshotIntoRenderTexture(target);
            Graphics.Blit(target,small);
            RenderTexture.active=small;
            photo.ReadPixels(new Rect(0,0,w,ht),0,0,false);
            photo.Apply(false);
            RenderTexture.active=rt;
            File.WriteAllBytes(Path.Combine(dir,n.ToString("0000")+".jpg"),photo.EncodeToJPG(96));
            count++;
            if(n%30==0)File.AppendAllText(Path.Combine(dir,"capture.log"),n+" "+h.Phase+" "+h.sounds.Plays+" sounds "+peak+" peak\n");
        }
    }finally{
        if(sound)AudioRenderer.Stop();
        WaveHeader(o,samples,rate,channels);o.Dispose();
        Time.captureFramerate=old;
        Time.timeScale=oldScale;
        if(target)RenderTexture.ReleaseTemporary(target);
        if(small)RenderTexture.ReleaseTemporary(small);
        if(photo)UnityEngine.Object.Destroy(photo);
        h.wheel.Close();
        File.AppendAllText(Path.Combine(dir,"capture.log"),"finished frames="+count+" duration="+(samples/(float)rate/channels)+" peak="+peak+" drops="+h.fx.pixels.Dropped+"\n");
    }
}
h.StartCoroutine(Reel());
return dir;
