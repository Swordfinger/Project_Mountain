using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Collections;
using System.IO;
using System.Collections;
using System.Globalization;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

// Common start. Copy this section into a script-eval capture, then invoke
// owner.StartCoroutine(Capture(dir,count,frame=>...,()=>...,()=>...,()=>...)).
const int fps=30;
const float dt=1f/fps;
string Number(float value)=>value.ToString("0.00000",CultureInfo.InvariantCulture);
void Wave(BinaryWriter dest,int samples,int channels,int hz){
    dest.BaseStream.Position=0;
    dest.Write(0x46464952);dest.Write(samples*2+36);dest.Write(0x45564157);
    dest.Write(0x20746d66);dest.Write(16);dest.Write((short)1);dest.Write((short)channels);
    dest.Write(hz);dest.Write(hz*channels*2);dest.Write((short)(channels*2));dest.Write((short)16);
    dest.Write(0x61746164);dest.Write(samples*2);
}
IEnumerator Capture(string path,int count,System.Action<int> frame,System.Action setup,System.Action reset,System.Func<string> summary){
    int savedRate=Time.captureFramerate;
    float savedScale=Time.timeScale;
    int channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
    int hz=AudioSettings.outputSampleRate;
    string log=Path.Combine(path,"capture.log");
    var late=new WaitForEndOfFrame();
    RenderTexture big=null,small=null;
    Texture2D photo=null;
    BinaryWriter mix=null;
    bool sound=false,ready=false;
    int samples=0,written=0;
    string why="interrupted";
    try{
        if(Directory.Exists(path)||File.Exists(path))yield break;
        Directory.CreateDirectory(path);ready=true;
        File.WriteAllText(log,"fps="+fps+" frames="+count+"\n");
        Time.captureFramerate=fps;
        Time.timeScale=1;
        setup();
        yield return null;
        yield return late;
        int sx=Screen.width,sy=Screen.height;
        int w=Min(1920,sx)/2*2;
        int ht=RoundToInt(sy*(float)w/sx*.5f)*2;
        big=RenderTexture.GetTemporary(sx,sy,0,RenderTextureFormat.ARGB32);
        small=RenderTexture.GetTemporary(w,ht,0,RenderTextureFormat.ARGB32);
        photo=new Texture2D(w,ht,TextureFormat.RGB24,false);
        if(channels==2&&hz==48000)sound=AudioRenderer.Start();
        if(sound){
            mix=new BinaryWriter(File.Open(Path.Combine(path,"mix.wav"),FileMode.CreateNew));
            Wave(mix,0,channels,hz);
        }
        File.AppendAllText(log,sx+"x"+sy+" -> "+w+"x"+ht+" audio="+sound+"\n");
        for(int i=0;i<count;i++){
            yield return null;
            if(!Application.isPlaying||Time.timeScale<=0){why="not playing";break;}
            frame(i);
            yield return late;
            if(Screen.width!=sx||Screen.height!=sy){why="view resized";break;}
            if(sound){
                int n=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
                var buf=new NativeArray<float>(n,Allocator.Temp);
                try{
                    if(!AudioRenderer.Render(buf))throw new System.Exception("Audio offline render stopped");
                    for(int j=0;j<n;j++)mix.Write((short)RoundToInt(Clamp(buf[j],-1,1)*32766));
                    samples+=n;
                }finally{buf.Dispose();}
            }
            var old=RenderTexture.active;
            try{
                ScreenCapture.CaptureScreenshotIntoRenderTexture(big);
                Graphics.Blit(big,small,new Vector2(1,-1),new Vector2(0,1));
                RenderTexture.active=small;
                photo.ReadPixels(new Rect(0,0,w,ht),0,0,false);
                photo.Apply(false);
            }finally{RenderTexture.active=old;}
            File.WriteAllBytes(Path.Combine(path,i.ToString("0000")+".jpg"),photo.EncodeToJPG(95));
            written++;
            if(written%60==0)File.AppendAllText(log,"frame="+written+"\n");
        }
        if(written==count)why="finished";
    }finally{
        Time.captureFramerate=savedRate;
        Time.timeScale=savedScale;
        if(sound)AudioRenderer.Stop();
        if(photo)UnityEngine.Object.Destroy(photo);
        if(big)RenderTexture.ReleaseTemporary(big);
        if(small)RenderTexture.ReleaseTemporary(small);
        if(ready){
            reset();
            if(mix!=null){Wave(mix,samples,channels,hz);mix.Dispose();}
            File.AppendAllText(log,why+" frames="+written+" audioSamples="+samples+" "+summary()+"\n");
        }
    }
}
// Common end.
var h=Object.FindAnyObjectByType<DuelHero>();
if(!Application.isPlaying||!h||!h.Hold||!h.OwnsWeapon(1))return "Requires arena in isolated test mode";
var cam=Camera.main;var follow=cam.GetComponent<ElderFollow>();
float zoom=follow.zoom,smooth=follow.smoothTime;var originalTarget=follow.target;
var oldPos=h.transform.position;int oldWeapon=h.arm;
string folder=Path.GetFullPath("Screenshots/ClippingStaff/CastFrames");
if(Directory.Exists(folder))return "Choose an unused StaffFrames output";
var rig=new GameObject("Play mode recording focus");
var w=Object.Instantiate(h.rules.arms[1]);
var target=h.enemies[0];var t=target.GetComponent<CharacterController>();
var body=h.motor.body;
var b=h.staff;int prior=b.Releases;
V X=V.right,U=V.up;
var names=new[]{"双星","近距","红晶","紫晶","绿晶","墙体","极限","超距"};
var colors=new[]{w.tint,w.tint,new Color(1,.105f,.06f),new Color(.63f,.19f,1),new Color(.1f,1,.49f),new Color(1,.39f,.055f),w.tint,new Color(.17f,1,.68f)};
float[] distances={7,2,7,7,7,13,16,30};
const int span=42;
var data=new System.Text.StringBuilder("frame\tcase\tcolor\tgem\tspawn\terror\ttarget\tend\tlength\tblocked\tvictims\tmp\tcd\n");
void Warp(CharacterController c,V p){c.enabled=false;c.transform.position=p;c.enabled=true;}
void Setup(){
    h.ResetFighter();h.Equip(1);h.swap=0;h.w=w;
    Warp(h.enemies[1].GetComponent<CharacterController>(),new V(13,.03f,3));
    Warp(h.enemies[4].GetComponent<CharacterController>(),new V(-12,.03f,12));
    follow.Overview=false;follow.target=rig.transform;follow.smoothTime=.0001f;
}
void Frame(int i){
    int k=i/span,f=i%span;
    bool bolt=k==0,wall=k==5,wide=k>5;
    V dir=wall?-X:X;
    if(f==0){
        h.act=null;h.staff.Stop();h.v.Reset();h.shots.Clear();h.shake=h.swap=h.freeze=h.combo=0;
        h.message=0;h.motor.ResetMotion();h.chain=0;h.aim=dir;h.ClearInput();
        System.Array.Clear(h.cooldown,0,h.cooldown.Length);
        w.tint=colors[k];w.staffScale=k==2?.85f:k==4?1.12f:1;
        V feet=new V(wall?-.9f:wide?-9:k==1?-3:-4.6f,.03f,wall?6:.55f);
        Warp(body,feet);
        target.ResetTarget();target.hits=0;
        Warp(t,wall?new V(-10,.03f,6):new V(0,.03f,-2.2f));
        h.point=feet+dir*(distances[k]+1.8f);
        h.locked=dir;h.goal=h.point;
        float focus=wide?8.8f:wall?3.5f:k==1?1.85f:4.4f;
        rig.transform.position=feet+dir*focus+V.back*.22f;
        follow.zoom=wide?6.42f:wall?4.64f:k==1?3.05f:3.96f;
        Physics.SyncTransforms();
    }
    if(f==6){
        if(bolt){h.chain=0;h.combo=.55f;}
        h.Begin(bolt?-1:1);
        for(int j=0;j<14;j++){h.pose.SampleStaff(cam);h.point=b.Origin+dir*distances[k]-U*h.rules.arcHeight;h.goal=h.point;}
        if(!wall&&k!=1&&k!=7){
            Warp(t,b.Origin+dir*(wide?12:6.52f)-U*h.rules.arcHeight);Physics.SyncTransforms();
        }
    }
    int last=b.Releases;
    h.shots.Advance(dt);
    h.Advance(dt);
    if(last!=b.Releases)data.AppendLine($"{i}\t{names[k]}\t{ColorUtility.ToHtmlStringRGB(w.tint)}\t{b.Origin:F5}\t{b.LastOrigin:F5}\t{V.Distance(b.Origin,b.LastOrigin):F5}\t{b.LastTarget:F5}\t{b.LastEnd:F5}\t{b.Length:F5}\t{b.Blocked}\t{b.Victims}\t{h.v.mp}\t{h.cooldown[5]}");
}
void Reset(){
    follow.target=originalTarget;follow.zoom=zoom;follow.smoothTime=smooth;
    h.act=null;h.staff.Stop();h.shots.Clear();h.v.Reset();h.swap=0;h.w=h.rules.arms[1];
    h.Equip(oldWeapon);h.swap=0;Warp(body,oldPos);target.ResetTarget();h.enemies[1].ResetTarget();h.enemies[4].ResetTarget();
    Object.Destroy(rig);Object.Destroy(w);
    File.WriteAllText(Path.Combine(folder,"releases.tsv"),data.ToString());
}
h.StartCoroutine(Capture(folder,names.Length*span,Frame,Setup,Reset,()=>"releases="+(b.Releases-prior)));
return folder;
