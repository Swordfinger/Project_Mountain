using UnityEngine;
[DefaultExecutionOrder(100)]
public sealed class ElderVisual:MonoBehaviour {
    public SpriteRenderer portrait;
    public Transform socket,shadow;
    public ParticleSystem dust;
    public Sprite[] directional=new Sprite[8];
    public float stride,bob,lean;
    ElderMotor motor;
    ElderHealth health;
    Animator animator;
    Camera cam;
    Sprite original;
    Material ink,plain;
    MaterialPropertyBlock props;
    int played=-1;
    float gait;
    void Awake(){
        motor=GetComponentInParent<ElderMotor>();health=motor.GetComponent<ElderHealth>();
        animator=GetComponent<Animator>();cam=Camera.main;original=portrait.sprite;
        ink=portrait.sharedMaterial;plain=new Material(Shader.Find("Sprites/Default"));
        props=new MaterialPropertyBlock();
        var cards=SummitDepth.For(this);
        cards.Link(portrait,motor.transform);
        foreach(var sr in socket.GetComponentsInChildren<SpriteRenderer>(true))cards.Link(sr,motor.transform);
    }
    void OnDestroy(){if(plain)Destroy(plain);}
    void Update(){
        var mode=motor.state;float v=motor.Velocity.magnitude;
        if(played!=(int)mode){
            animator.CrossFadeInFixedTime("Base Layer."+mode,.055f);
            played=(int)mode;
            if(mode==ElderMotor.Mode.Dodge){dust.Emit(4);motor.Combat.Pixels.Play("heavy-landing",motor.transform.position,.54f,.38f,.8f);}
        }
        bool run=mode==ElderMotor.Mode.Run,walking=run||mode==ElderMotor.Mode.Walk;
        animator.speed=walking?Mathf.Clamp(v/(run?motor.run:motor.walk),.35f,1.3f):1;
        if(walking&&v>.5f){
            gait+=v*Time.deltaTime;
            if(gait>1.22f){gait=0;dust.Emit(1);motor.Combat.Pixels.Play("heavy-landing",motor.transform.position,.21f,.3f,.42f);}
        }
    }
    void LateUpdate(){
        transform.rotation=cam.transform.rotation;
        var combat=motor.Combat;
        var custom=directional.Length>(int)motor.heading?directional[(int)motor.heading]:null;
        float side=Vector3.Dot(cam.transform.right,motor.Face)>0?1:-1;
        portrait.sprite=custom?custom:original;
        portrait.sharedMaterial=custom?plain:ink;
        // Reflect the child only, keeping the controller and the camera axes fixed.
        float sign=custom?1:-side;
        portrait.transform.localScale=new Vector3(sign,1,1);
        portrait.transform.localRotation=Quaternion.Euler(0,0,lean*side);
        portrait.transform.localPosition=new Vector3(0,bob,0);
        props.SetFloat("_Stride",custom?0:stride);props.SetFloat("_Sway",custom?0:stride+.28f*Mathf.Sin(Time.time*2));
        props.SetFloat("_Flash",health.Flash);portrait.SetPropertyBlock(props);
        var grip=portrait.transform.TransformPoint(new Vector3(.155f,1.07f,-.04f));
        var aim=Quaternion.AngleAxis((combat.Sweep-.5f)*combat.angle,Vector3.up)*combat.Aim;
        var rest=transform.rotation*Quaternion.Euler(0,0,side*43);
        socket.position=Vector3.Lerp(grip,motor.transform.position+Vector3.up*.91f+aim*.30f,combat.Pose);
        socket.rotation=Quaternion.Slerp(rest,Quaternion.FromToRotation(Vector3.up,aim),combat.Pose);
        float ground=motor.transform.position.y;
        if(Physics.Raycast(motor.transform.position+Vector3.up*.2f,Vector3.down,out var h,1,~0,QueryTriggerInteraction.Ignore))ground=h.point.y;
        if((motor.transform.position-new Vector3(0,0,-42)).sqrMagnitude<4)ground=Mathf.Max(.12f,ground);
        else if(motor.transform.position.sqrMagnitude<121)ground=Mathf.Max(.078f,ground);
        else ground=Mathf.Max(ground,.044f);
        shadow.position=new Vector3(transform.position.x,ground+.008f,transform.position.z);
        transform.position=shadow.position;
    }
}
