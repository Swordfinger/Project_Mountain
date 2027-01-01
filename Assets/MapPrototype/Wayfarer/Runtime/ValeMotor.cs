using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController),typeof(ValeCombat),typeof(ValeHealth))]
public sealed class ValeMotor:MonoBehaviour {
    public enum Heading {North,NorthEast,East,SouthEast,South,SouthWest,West,NorthWest}
    public enum Mode {Idle,Walk,Run,Attack,Dodge,Hit}
    public float walk=3,run=5,acceleration=20,gravity=-9.81f;
    public float distance=2.5f,duration=.25f,cooldown=.8f;
    public InputActionAsset controls;
    public Transform interactionPoint;
    public UnityEngine.Events.UnityEvent interact;
    public Heading heading;
    public Mode state;
    public Vector3 Face {get;private set;}=Vector3.back;
    public Vector3 Velocity {get;private set;}
    public float Dodge01=>Mathf.Clamp01(1-dashLeft/duration);
    public bool Grounded=>body.isGrounded;
    public ValeCombat Combat {get;private set;}
    public CharacterController body {get;private set;}
    InputActionMap map;
    InputAction move,sprint,attack,dodge,use;
    float vertical,lockout,dashLeft,hitLeft;
    public float DodgeRemaining=>Mathf.Max(0,lockout);
    public bool CanDodge=>lockout<=0&&dashLeft<=0&&hitLeft<=0&&!Combat.Busy;
    Vector3 dash,velocity;
    Camera cam;
    void Awake(){
        body=GetComponent<CharacterController>();Combat=GetComponent<ValeCombat>();cam=Camera.main;
        map=controls.FindActionMap("Player",true).Clone();
        move=map["Move"];sprint=map["Sprint"];attack=map["Attack"];dodge=map["Jump"];use=map["Interact"];
    }
    void OnEnable()=>map.Enable();
    void OnDisable()=>map.Disable();
    public void ResetMotion(){
        hitLeft=dashLeft=lockout=vertical=0;
        velocity=Velocity=dash=Vector3.zero;
        state=Mode.Idle;
        Combat.Cancel();
    }
    public void Flinch(){hitLeft=.27f;dashLeft=0;Combat.Cancel();}
    Vector3 Pointer(){
        if(Mouse.current==null)return Face;
        var pos=Mouse.current.position.ReadValue();
        if(!cam.pixelRect.Contains(pos))return Face;
        Ray ray=cam.ScreenPointToRay(pos);
        if(Physics.Raycast(ray,out var hit,100,~0,QueryTriggerInteraction.Ignore)&&hit.collider.TryGetComponent(out ValeHealth health)&&health.training)
            return Vector3.ProjectOnPlane(health.transform.position-transform.position,Vector3.up).normalized;
        var floor=new Plane(Vector3.up,transform.position);
        if(!floor.Raycast(ray,out var at))return Face;
        Vector3 aim=ray.GetPoint(at)-transform.position;aim.y=0;
        return aim.sqrMagnitude>.01f?aim.normalized:Face;
    }
    void Update(){
        if(GetComponent<ValeJourney>().Locked){velocity=Velocity=Vector3.zero;state=Mode.Idle;return;}
        bool overview=cam.GetComponent<ElderFollow>().Overview;
        
        Step(overview?Vector2.zero:move.ReadValue<Vector2>(),sprint.IsPressed()||Keyboard.current?.rightShiftKey.isPressed==true,
             !overview&&attack.WasPressedThisFrame(),!overview&&dodge.WasPressedThisFrame(),Pointer(),Time.deltaTime);
    }
    public void Step(Vector2 input,bool running,bool strike,bool evade,Vector3 aim,float dt,float pace=1){
        if(dt<=0)return;
        Vector3 front=Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;
        Vector3 wish=Vector3.ClampMagnitude(front*input.y+cam.transform.right*input.x,1);
        lockout-=dt;hitLeft-=dt;
        if(hitLeft<=0&&!Combat.Busy&&dashLeft<=0){
            if(wish.sqrMagnitude>.001f)Face=wish.normalized;
            if(evade&&lockout<=0){
                if(wish.sqrMagnitude<.001f&&aim.sqrMagnitude>.001f)Face=aim.normalized;
                dash=Face;dashLeft=duration;lockout=cooldown;velocity=Vector3.zero;}
            else if(strike){if(aim.sqrMagnitude>.001f)Face=aim.normalized;Combat.Begin(Face);}
        }
        float a=Vector3.SignedAngle(front,Face,Vector3.up);
        heading=(Heading)((Mathf.RoundToInt(a/45)+8)%8);
        interactionPoint.localPosition=Face+Vector3.up;
        Vector3 goal=wish*((running?run:walk)*pace);
        velocity=Vector3.MoveTowards(velocity,goal,acceleration*dt);
        Vector3 delta=velocity*dt;
        if(hitLeft>0){state=Mode.Hit;delta=Vector3.zero;}
        else if(dashLeft>0){
            state=Mode.Dodge;delta=dash*(distance*Mathf.Min(dashLeft,dt)/duration);dashLeft=Mathf.Max(0,dashLeft-dt);
        }else if(Combat.Busy){state=Mode.Attack;delta*=Combat.moveFraction;Combat.Step(dt);}
        else state=velocity.magnitude<.05f?Mode.Idle:running?Mode.Run:Mode.Walk;
        vertical=Grounded&&vertical<0?-2:Mathf.Max(-32,vertical+gravity*dt);
        var start=transform.position;
        SummitMotion.Move(body,delta+Vector3.up*vertical*dt);
        Velocity=Vector3.ProjectOnPlane(transform.position-start,Vector3.up)/dt;
    }
}

