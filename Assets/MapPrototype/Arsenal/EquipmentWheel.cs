using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// The wheel owns only its slow motion. Local hit stop never writes global time.
public sealed class FocusClock {
    float before,fixedBefore,applied;
    bool held;
    public void Acquire(float scale){
        if(held)return;
        before=Time.timeScale;fixedBefore=Time.fixedDeltaTime;held=true;
        applied=before*scale;
        Time.timeScale=applied;Time.fixedDeltaTime=fixedBefore*scale;
    }
    public void Restore(){
        if(!held)return;
        if(Approximately(Time.timeScale,applied))Time.timeScale=before;
        Time.fixedDeltaTime=fixedBefore;held=false;
    }
}
public sealed class EquipmentWheel {
    readonly DuelHero h;
    readonly FocusClock clock=new();
    readonly ArsenalPalette lib;
    public bool open,center;
    public int selected=-1;
    public int count=>h.rules.arms.Length;
    public float shown;
    public string notice="";
    float warn;
    public EquipmentWheel(DuelHero hero){h=hero;lib=h.fx.palette;}
    public bool Owned(int id)=>id>=0&&id<count&&h.OwnsWeapon(id);
    public void Close(){
        clock.Restore();open=false;selected=-1;notice="";
    }
    public void Point(Vector2 offset){
        center=offset.sqrMagnitude<lib.deadZone*lib.deadZone;
        if(center)return;
        float a=Repeat(Atan2(offset.x,offset.y)*Rad2Deg,360),step=360f/count;
        if(selected>=0&&Abs(DeltaAngle(selected*step,a))<step*.5f+lib.hysteresis)return;
        selected=RoundToInt(a/step)%count;notice="";
    }
    public bool Input(Keyboard k,Mouse m,bool requested=false){
        bool toggle=requested||k.rKey.wasPressedThisFrame;
        bool allowed=h.Free&&!h.v.guard&&h.motor.state!=ValeMotor.Mode.Hit&&!h.bag
            &&h.inv.page==ValeJourney.Page.World&&Time.timeScale>0;
        if(!open){
            if(!toggle||!allowed||count==0)return false;
            h.sounds.Play("open",.32f,1,.06f,true);open=true;center=true;selected=-1;shown=0;
            clock.Acquire(lib.focusSpeed);return true;
        }
        if(!allowed||toggle||k.escapeKey.wasPressedThisFrame||m.rightButton.wasPressedThisFrame){
            Close();return true;
        }
        shown=MoveTowards(shown,1,Time.unscaledDeltaTime*9);
        warn-=Time.unscaledDeltaTime;if(warn<=0)notice="";
        float scale=Min(Screen.width/960f,Screen.height/540f);
        int before=selected;
        Point((m.position.ReadValue()-new Vector2(Screen.width,Screen.height)*.5f)/Max(.01f,scale));
        if(selected!=before&&!center)h.sounds.Play("select",.18f,1,.065f,true);
        if(!m.leftButton.wasPressedThisFrame)return true;
        if(center||!Owned(selected)){
            warn=1;notice=center?"移出中心再确认":"到展台按 E 拾取";return true;
        }
        int id=selected;
        Close();
        if(id!=h.arm&&h.Equip(id))h.Tell("已装备  "+h.w.item.title);
        return true;
    }
}
