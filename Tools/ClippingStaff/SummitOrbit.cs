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
if(!Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/MapPrototype/Wayfarer/Village_Wayfarer.unity")
    return "Requires Play Mode in Village_Wayfarer";
var motor=UnityEngine.Object.FindAnyObjectByType<ValeMotor>();
var fountain=GameObject.Find("Village_Prototype_01/Landmarks/Fountain");
var cam=Camera.main;
var follow=cam?cam.GetComponent<ElderFollow>():null;
if(!fountain||!fountain.transform.Find("Pool rim")||!motor||!cam||!motor.body||!motor.body.enabled||
    Time.timeScale<=0||!follow||motor.Combat.Busy||
    motor.GetComponent<ValeJourney>().Locked)return "Requires idle village and fitted fountain";
string dir=Path.GetFullPath("Screenshots/ClippingStaff/OrbitFrames");
if(Directory.Exists(dir)||File.Exists(dir))return "Destination exists: "+dir;
var player=motor.transform;
var controller=motor.body;
var initial=player.position;
var center=fountain.transform.position;
var originalTarget=follow.target;
float zoom=follow.zoom,smooth=follow.smoothTime;
bool overview=follow.Overview,input=motor.enabled;
float footprint=controller.radius*Max(Abs(player.lossyScale.x),Abs(player.lossyScale.z));
float rim=fountain.transform.Find("Pool rim").GetComponent<Collider>().bounds.extents.x;
float targetR=rim+footprint;
if(!(rim>2.9f&&rim<3.15f))return "Check the fitted rim first";
float startZ=-targetR-.94f;
var start=center+V.forward*startZ+V.up*.11f;
if((SummitMotion.SafeHome(controller,start)-start).sqrMagnitude>.001f)return "Starting position occupied";
float minR=1000,maxR=0,angle=0,prev=0;
int grounded=0,unsafeFrames=0;
var lines=new System.Text.StringBuilder("frame,x,y,z,radius,angleDeg,grounded,heading,state\n");
// Explicit test spawn and restore only. Every recorded step uses ValeMotor's
// collision-aware movement and the live character's velocity and animation.
void Stage(V p){
    controller.enabled=false;player.position=p;controller.enabled=true;
    motor.ResetMotion();Physics.SyncTransforms();
}
void Setup(){
    motor.enabled=false;
    follow.Overview=false;
    follow.target=fountain.transform;
    follow.zoom=5.32f;follow.smoothTime=.0002f;
    Stage(start);
}
void Reset(){
    if(controller&&motor){
        Stage(initial);
        motor.enabled=input;
    }
    if(follow){follow.target=originalTarget;follow.zoom=zoom;follow.smoothTime=smooth;follow.Overview=overview;}
    File.WriteAllText(Path.Combine(dir,"orbit.csv"),lines.ToString());
}
void Frame(int n){
    if(!motor||!fountain||!controller.enabled||motor.GetComponent<ValeJourney>().Locked)
        throw new System.Exception("Village test interrupted");
    V radial=V.ProjectOnPlane(player.position-center,V.up).normalized;
    V tangent=new V(-radial.z,0,radial.x);
    float speed=Min(motor.walk,3.0f);
    V velocity=n<15?-radial*speed:angle<360.2f&&n<233?(tangent-radial*.155f).normalized*speed:V.zero;
    V ahead=V.ProjectOnPlane(cam.transform.forward,V.up).normalized;
    Vector2 wish=new Vector2(V.Dot(velocity,cam.transform.right),V.Dot(velocity,ahead))/motor.walk;
    motor.Step(wish,false,false,false,tangent,dt);
    V p=player.position,q=V.ProjectOnPlane(p-center,V.up);
    float r=q.magnitude;
    float a=Atan2(q.x,-q.z)*Rad2Deg;
    angle+=DeltaAngle(prev,a);prev=a;
    if(controller.isGrounded)grounded++;
    if(r<targetR-controller.skinWidth-.015f)unsafeFrames++;
    minR=Min(minR,r);if(n>22)maxR=Max(maxR,r);
    lines.Append(n).Append(',').Append(Number(p.x)).Append(',').Append(Number(p.y)).Append(',').Append(Number(p.z))
        .Append(',').Append(Number(r)).Append(',').Append(Number(angle)).Append(',').Append(controller.isGrounded)
        .Append(',').Append(motor.heading).Append(',').Append(motor.state).Append('\n');
}
string Summary()=>"angleDeg="+Number(angle)+" minRadius="+Number(minR)+" maxRadiusAfterApproach="+Number(maxR)+
    " rim="+Number(rim)+" playerRadius="+Number(footprint)+" skin="+Number(controller.skinWidth)+
    " groundedFrames="+grounded+" belowClearanceFrames="+unsafeFrames;
motor.GetComponent<ValeJourney>().StartCoroutine(Capture(dir,240,Frame,Setup,Reset,Summary));
return dir;
