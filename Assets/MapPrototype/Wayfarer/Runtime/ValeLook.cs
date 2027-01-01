using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(120)]
public class ValeLook:MonoBehaviour {
    public ValeJourney game;
    public SpriteRenderer body;
    public Transform shadow;
    public ParticleSystem dust;
    public Animator animator;
    public float sample;
    public int direction=4,frame;
    public int[] counts={4,8,8,8,6,4};
    readonly Dictionary<int,Sprite> frames=new();
    DuelAudio sounds;
    void Start(){sounds=game.GetComponent<DuelAudio>();}
    int last=-1;float clock,travel;
    public Sprite Pose(int dir,int mode,int index){
        if(game.visitors&&mode==0&&dir==4)return game.visitors.Portrait();
        int armor=Mathf.Max(0,game.slots[1]);
        int key=(((armor*2+(game.slots[2]>=0?1:0))*2+(game.slots[0]>=0?1:0))*8+dir)*100+mode*10+index;
        if(!frames.TryGetValue(key,out var sp)){
            var p=new ValePixels();p.Draw(dir,mode,index,counts[mode],armor,game.slots[2]>=0,game.slots[0]>=0);
            sp=ValePixels.Wrap(p.Finish("Frame_"+key));frames[key]=sp;
        }
        return sp;
    }
    void OnDestroy(){foreach(var s in frames.Values)if(s){Destroy(s.texture);Destroy(s);}}
    void LateUpdate(){
        var m=game.motor;var cam=Camera.main;transform.rotation=cam.transform.rotation;
        int mode=(int)m.state;
        if(mode!=last){
            last=mode;clock=0;
            if(mode==4){if(sounds)sounds.Play("dodge",.34f,1.21f);dust.Emit(4);m.Combat.Pixels.Play("heavy-landing",m.transform.position,.54f,.38f,.8f);}
        }
        float speed=m.Velocity.magnitude;
        direction=(int)m.heading;
        if(mode==1||mode==2){
            clock+=Time.deltaTime*speed/(mode==1?2.34f:2.68f);travel+=speed*Time.deltaTime;
            if(travel>1.2f){travel=0;if(sounds)sounds.Play("step",mode==2?.14f:.09f,mode==2?1.1f:.98f,.16f);dust.Emit(1);m.Combat.Pixels.Play("heavy-landing",m.transform.position,.21f,.3f,.42f);}
        }else if(mode==3)clock=m.Combat.Age/(m.Combat.windup+m.Combat.active+m.Combat.recovery);
        else if(mode==4)clock=m.Dodge01;
        else clock+=Time.deltaTime/(mode==0?2.4f:.27f);
        animator.speed=0;
        animator.Play("Base Layer."+m.state,0,mode<3?Mathf.Repeat(clock,1):Mathf.Min(clock,.995f));
        animator.Update(0);
        frame=Mathf.Clamp(Mathf.RoundToInt(sample),0,counts[mode]-1);
        if(!sounds&&!game.visitors)body.sprite=Pose(direction,mode,frame);
        body.color=Color.Lerp(Color.white,new Color(1,.4f,.32f),game.health.Flash);
        FitGround();
    }
    public void FitGround(){
        var pos=game.motor.transform.position;
        float y=pos.y;
        if(Physics.Raycast(pos+Vector3.up*.18f,Vector3.down,out var hit,.8f,~0,QueryTriggerInteraction.Ignore))y=hit.point.y;
        if((pos-new Vector3(0,0,-42)).sqrMagnitude<4)y=Mathf.Max(.12f,y);
        else if(pos.sqrMagnitude<121)y=Mathf.Max(.078f,y);
        else y=Mathf.Max(y,.044f);
        shadow.position=new Vector3(pos.x,y+.008f,pos.z);transform.position=shadow.position;
    }
}
