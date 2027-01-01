using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

// The aim plane is shared with the other weapons. The origin is always a real
// socket, sampled after the body, hand and follow camera have updated.
public sealed class StaffCast : System.IDisposable {
    const int Walls=1<<SummitMotion.Solid;
    const QueryTriggerInteraction Ignore=QueryTriggerInteraction.Ignore;
    readonly DuelHero h;
    readonly SummitStaffBeamFX effect;
    WeaponDefinition owner;
    V direction;
    float elapsed;
    bool endHit;
    public V LastOrigin {get;private set;}
    public V LastTarget {get;private set;}
    public V LastEnd {get;private set;}
    public float Length=>V.Distance(LastOrigin,LastEnd);
    public bool Blocked {get;private set;}
    public V Contact {get;private set;}
    public int Releases {get;private set;}
    public int Victims {get;private set;}
    public Color Crystal {get;private set;}
    public bool Active=>owner&&owner==h.w&&elapsed<owner.beamDuration;
    public bool Visible=>effect.Visible;
    public V Origin=>h.pose.CrystalEmissionPoint.position;
    public V Target=>h.point+V.up*h.rules.arcHeight;
    public StaffCast(DuelHero hero){
        h=hero;effect=new SummitStaffBeamFX(h.fx.transform,h.rules.ink);
    }
    public void Dispose()=>effect.Dispose();
    public void Stop(){owner=null;effect.Hide();}
    public void Advance(float dt){
        if(!owner)return;
        elapsed+=dt;
        if(!Active||h.v.hp<=0||h.v.lockTime>0||h.v.guard||h.arm!=1||h.motor.state==ValeMotor.Mode.Dodge)Stop();
    }
    public static bool Valid(V p)=>p.sqrMagnitude<1e10f;
    public bool Aim(Camera cam,Vector2 screen){
        if(!cam||!cam.pixelRect.Contains(screen)||DuelHUD.OverPanel(h,cam,screen))return false;
        Ray ray=cam.ScreenPointToRay(screen);
        float height=h.transform.position.y;
        V target;
        if(Physics.Raycast(ray,out var hit,cam.farClipPlane,~(1<<2),Ignore)){
            if(hit.collider.TryGetComponent<ArenaFoe>(out var e)&&e.Alive){
                h.point=e.transform.position;
                return true;
            }
            // The flat arena uses one combat height. For a raised walkable
            // surface re-intersect the same screen ray on its local plane.
            if(hit.normal.y>.75f&&hit.collider.gameObject.layer!=SummitMotion.Solid&&
               !(hit.collider is CharacterController))height=hit.point.y;
        }
        if(!new Plane(V.up,V.up*(height+h.rules.arcHeight)).Raycast(ray,out var along))return false;
        target=ray.GetPoint(along)-V.up*h.rules.arcHeight;
        if(!Valid(target))return false;
        h.point=target;return true;
    }

    // At short range rotate the staff to the side of the sight line instead
    // of shortening its sprite or placing the gem beyond the reticle.
    public static void Present(Transform hand,V grip,Quaternion rest,Transform gem,WeaponDefinition w,
                               Transform cam,V target,float elevation,float blend,float size){
        V sight=V.ProjectOnPlane(target-grip,cam.forward);
        V axis=sight.sqrMagnitude>.0001f?sight.normalized:cam.up;
        float near=1-SmoothStep(0,1,InverseLerp(.32f,2.2f,sight.magnitude));
        V sideways=V.Cross(cam.forward,axis);
        if(V.Dot(sideways,cam.up+cam.right*.08f)<0)sideways=-sideways;
        axis=V.Slerp(axis,sideways,near);
        hand.SetPositionAndRotation(grip,Quaternion.Slerp(rest,Quaternion.LookRotation(cam.forward,axis),blend));
        hand.localScale=V.one*size;
        gem.localPosition=w.crystalOffset;
        // Ortho projection: sliding along the view ray keeps every weapon pixel
        // on its painted grip while putting the real crystal at combat height.
        if(Abs(cam.forward.y)>.1f)
            hand.position+=cam.forward*((elevation-gem.position.y)/cam.forward.y*blend);
    }
    public static bool Sealed(V chest,V gem,float radius){
        V segment=gem-chest;
        return Physics.CheckSphere(gem,radius,Walls,Ignore)||
            (segment.sqrMagnitude>.00001f&&Physics.SphereCast(chest,radius,segment.normalized,out _,segment.magnitude,Walls,Ignore));
    }
    // Cast the same flat, full-width cross-section used by the mesh.
    // Offset the thin box back by its half-thickness so its front is at zero.
    static float Clip(V from,V dir,float max,float radius,out bool cover,out V contact){
        var rot=Quaternion.LookRotation(dir,V.up);
        V half=new V(radius,.045f,.001f);
        if(Physics.CheckBox(from,half,rot,Walls,Ignore)){
            cover=true;contact=from;return 0;
        }
        cover=Physics.BoxCast(from-dir*half.z,half,dir,out var hit,rot,max,Walls,Ignore);
        float length=cover?hit.distance:max;
        contact=cover?hit.point:from+dir*max;
        if(Physics.Raycast(from,dir,out var ray,length,Walls,Ignore)){
            cover=true;length=ray.distance;contact=ray.point;
        }
        return length;
    }
    void Spark(V at,V dir,Color c,float energy){
        h.fx.Emit(h.fx.palette.marks[3],at,V.zero,energy,energy,c,.13f,0,false,56);
        h.fx.Scatter(at,dir,c,energy>1?5:3);
        if(h.court)h.court.FlashAt(at,c,energy*2,2.6f,.18f);
    }
    public bool Release(Strike a,int damage){
        V from=Origin;
        var w=h.w;
        bool beam=a.kind==ArtKind.Beam,bolt=a.kind==ArtKind.Bolt;
        V target=beam?Target:h.goal+V.up*h.rules.arcHeight;
        V delta=target-from;
        float distance=delta.magnitude;
        if(!Valid(target)||!Valid(from)||(beam&&distance<Max(.001f,w.minimumCast))){
            h.Tell("请瞄准水晶之外");return false;
        }
        V dir=distance>.001f?delta/distance:h.locked;
        V chest=h.transform.position+V.up*h.rules.arcHeight;
        Crystal=w.CrystalColor;
        if(Sealed(chest,from,bolt?h.rules.boltRadius:.055f)){
            h.Tell("杖尖受阻");Spark(chest,-dir,Crystal,.74f);return false;
        }
        LastOrigin=from;LastTarget=target;Blocked=false;Victims=0;
        float length=Min(a.reach,distance);
        if(beam){
            length=Clip(from,dir,length,w.beamWidth*.5f,out bool cover,out V contact);Blocked=cover;Contact=contact;
            if(length<.001f||!h.v.Spend(a.st,a.mp)){h.Tell(length<.001f?"杖尖受阻":h.v.last);return false;}
            h.cooldown[h.arm*4+h.slot]=a.cd;
        }
        LastEnd=from+dir*length;
        Releases++;
        Spark(from,dir,Crystal,beam?1.25f:.78f);
        if(bolt){
            h.shots.Fire(a,from,dir,damage,null,Crystal);
        }else if(beam){
            owner=w;elapsed=0;direction=dir;
            float radius=w.beamWidth*.5f;
            endHit=Blocked;
            foreach(var e in h.enemies){
                if(!e||!e.Alive||h.wave.Contains(e))continue;
                V to=e.transform.position+V.up*h.rules.arcHeight;
                V q=to-from;float along=V.Dot(q,dir);
                if(along<0||along>length+.0001f||(q-dir*along).sqrMagnitude>radius*radius)continue;
                if(Physics.Linecast(from,to,Walls,Ignore))continue;
                h.wave.Add(e);Victims++;
                e.Strike(damage,a.posture,dir,0,-dir);
                Spark(from+dir*along,-dir,Crystal,.75f);
                if(length-along<.4f)endHit=true;
            }
            if(Blocked)Spark(Contact,-dir,Crystal,1.15f);
        }else if(a.kind==ArtKind.Frost){
            if(Physics.Linecast(from,target,out var hit,Walls,Ignore)){
                Blocked=true;LastEnd=hit.point;Spark(hit.point,-dir,Crystal,.85f);return false;
            }
            h.fx.Filament(from,target,Crystal,.32f,.18f);
        }else if(a.kind==ArtKind.Pulse)h.fx.Filament(from,chest,Crystal,.45f,.16f);
        return true;
    }
    public void Draw(Camera cam){
        if(!Active){Stop();return;}
        V at=Origin;
        if(Sealed(h.transform.position+V.up*h.rules.arcHeight,at,.055f)){Stop();return;}
        float length=Clip(at,direction,Length,owner.beamWidth*.5f,out bool wall,out _);
        effect.Draw(at,at+direction*length,Crystal,owner.beamWidth,elapsed/owner.beamDuration,endHit||wall,cam);
    }
}
