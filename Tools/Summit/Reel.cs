using UnityEngine;
using Unity.Collections;
using System.IO;
using System.Collections;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
var h=UnityEngine.Object.FindAnyObjectByType<DuelHero>();
if(!Application.isPlaying||!h||!h.Hold||h.inv.bag.Count!=0)return "Use an isolated arena with h.Hold and empty inventory";
var camera=Camera.main;
var follow=camera.GetComponent<ElderFollow>();
var end=new WaitForEndOfFrame();
var dir=Path.GetFullPath("Screenshots/Arsenal/Reel-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
if(Directory.Exists(dir))return "Exists: "+dir;
Directory.CreateDirectory(dir);
const int fps=30;
const int frames=1080;
void WaveHeader(BinaryWriter o,int samples,int rate,int channels){
    int bytes=samples*2;
    o.BaseStream.Position=0;
    o.Write(0x46464952);o.Write(bytes+36);o.Write(0x45564157);o.Write(0x20746d66);
    o.Write(16);o.Write((short)1);o.Write((short)channels);o.Write(rate);
    o.Write(rate*channels*2);o.Write((short)(channels*2));o.Write((short)16);
    o.Write(0x61746164);o.Write(bytes);
}
var cc=h.motor.body;
var motor=h.motor;
var v=h.v;
var dummy=h.enemies[0];
var caster=h.enemies[6];
var sword=h.enemies[2];
var chief=h.enemies[5];
var target=dummy;
var east=V.right;
var north=V.forward;
var dt=1f/fps;
int cut=-20;
void Note(string line){
    File.AppendAllText(Path.Combine(dir,"capture.log"),line+"\n");
}
void Take(int n,float x,float z,float zoom,int arm,ArenaFoe e){
    cut=n;
    h.wheel.Close();
    h.act=null;v.Reset();h.rush=h.freeze=h.shake=h.message=h.combo=h.swap=0;
    h.shots.Clear();motor.Step(Vector2.zero,false,false,false,north,1.3f);
    cc.enabled=false;h.transform.position=new V(x,.04f,z);cc.enabled=true;
    Physics.SyncTransforms();
    if(arm>=0&&arm!=h.arm)Note("Equip "+arm+": "+h.Equip(arm));
    follow.zoom=zoom;
    target=e;
    h.point=e.transform.position;h.aim=V.ProjectOnPlane(h.point-h.transform.position,V.up).normalized;
}
void Fire(int n,int index){
    h.point=target.transform.position;
    h.aim=V.ProjectOnPlane(h.point-h.transform.position,V.up).normalized;
    bool ok=h.Begin(index);
    Note(n+" attack "+h.arm+"/"+index+" "+(ok?h.act.title:"FAILED "+h.Reason(index))+" "+h.Phase);
}
void Swing(ArenaFoe e,int n,int first){
    if(n==first)e.Warn();
    else if(e.wind>0){
        e.wind=Max(0,e.wind-dt);
        if(e.wind<=0){e.Impact();Note(n+" incoming: "+v.last+" HP="+v.hp);}
    }
}
void Act(int n){
    Vector2 move=Vector2.zero;bool run=true,evade=false;
    if(n==0)Take(n,0,-8.65f,6.7f,-1,dummy);
    if(n<76){
        h.aim=-north;
        follow.zoom=Lerp(6.8f,4.4f,SmoothStep(0,1,n/63f));
        if(n>=15&&n<35){move=new Vector2(.74f,-.62f);run=false;}
        if(n==38)Note("Pet "+h.cast.Prompt()+" "+h.cast.Interact());
    }
    if(n==76)Take(n,-4.53f,-7.83f,5.65f,-1,dummy);
    if(n>=76&&n<155){
        follow.zoom=5.65f;
        if(n>=84&&n<140)move=Vector2.right;
        h.aim=-north;
        if(n==82||n==102||n==120||n==139){
            int id=n==82?0:n==102?1:n==120?2:3;
            Note("Rack "+id+" "+h.Pickup(id));
        }
    }
    if(n==155){h.wheel.open=true;h.wheel.shown=1;h.sounds.Play("open",.26f);}
    if(n>=155&&n<210){
        if(n==158||n==170||n==182||n==194){
            h.wheel.Point(n==158?Vector2.left*150:n==170?Vector2.down*150:n==182?Vector2.right*150:Vector2.up*150);
            h.sounds.Play("select",.19f);
        }
    }
    if(n==210)Take(n,-2.75f,-2.45f,4.15f,0,dummy);
    if(n>=210&&n<380){
        follow.zoom=Lerp(4.15f,4.85f,SmoothStep(0,1,(n-239)/126f));
        if(n==217)Fire(n,-1);
        if(n==254)Fire(n,0);
        if(n==332)Fire(n,1);
    }
    if(n==380)Take(n,14.55f,9.25f,4.54f,1,caster);
    if(n>=380&&n<537){
        follow.zoom=4.54f;
        if(n==403)h.Guard(true);
        if(n==433)h.Guard(false);
        Swing(caster,n,388);
        if(n==437)Fire(n,0);
        if(n==474)Fire(n,1);
        if(n==507)Fire(n,-1);
    }
    if(n==537)Take(n,0,-5.83f,4.25f,2,dummy);
    if(n>=537&&n<704){
        follow.zoom=Lerp(4.25f,5.2f,SmoothStep(0,1,(n-581)/53f));
        if(n==548)h.Guard(true);
        if(n==566)h.Guard(false);
        if(n>=586&&n<608)move=new Vector2(-.81f,.58f);
        if(n==611)Fire(n,2);
        if(n==644)Fire(n,1);
        if(n==674)Fire(n,3);
    }
    if(n==704)Take(n,-13.05f,-2.5f,4.32f,3,sword);
    if(n>=704&&n<843){
        follow.zoom=4.32f;
        if(n==735)h.Guard(true);
        Swing(sword,n,711);
        if(n==742){h.Guard(false);Fire(n,1);}
        if(n==769)Fire(n,2);
        if(n==810)Fire(n,0);
    }
    if(n==843)Take(n,-2.74f,11.6f,5.2f,3,chief);
    if(n>=843&&n<975){
        follow.zoom=5.2f;
        if(n==895){move=Vector2.up;evade=true;}
        Swing(chief,n,850);
        if(n==909)Fire(n,0);
        if(n==935)Fire(n,-1);
    }
    if(n==975){
        var pup=GameObject.Find("柴犬 · 栗子").transform.position;
        Take(n,pup.x+1.24f,pup.z,3.65f,-1,dummy);
        h.Equip(-1);
    }
    if(n>=975){
        h.aim=n<1041?-east:-north;
        follow.zoom=Lerp(3.65f,6.2f,SmoothStep(0,1,(n-985)/90f));
        if(n==989)Note("Home "+h.cast.Prompt()+" "+h.cast.Interact());
    }
    follow.smoothTime=n-cut<2?.0002f:.09f;
    if(h.freeze>0){h.freeze-=dt;}
    else{
        h.Advance(dt,n>=254&&n<303);
        h.shots.Advance(dt);
        motor.Step(move,run,false,evade,h.aim,dt,h.rush>0?h.rules.vitalSpeed:1);
    }
}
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
    int w=1920,ht=1080;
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
            yield return null;
            Act(n);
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
            Graphics.Blit(target,small,new Vector2(1,-1),new Vector2(0,1));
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

