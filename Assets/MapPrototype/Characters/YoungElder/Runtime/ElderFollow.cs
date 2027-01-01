using UnityEngine;
using UnityEngine.InputSystem;
// Extends the village's overview, cave framing and wheel zoom on its single camera.
[DefaultExecutionOrder(50)]
public sealed class ElderFollow:MonoBehaviour {
    public Transform target;
    public float zoom=10,smoothTime=.2f;
    public bool Overview,occluded;
    Camera view;
    Vector3 current,speed;
    void Awake(){view=GetComponent<Camera>();current=target.position;}
    void LateUpdate(){
        if(Time.timeScale<=0)return;
        if(Keyboard.current?.tabKey.wasPressedThisFrame==true)Overview=!Overview;
        if(Mouse.current!=null)zoom=Mathf.Clamp(zoom-Mouse.current.scroll.ReadValue().y*.01f,3,20);
        Vector3 p=target.position;
        current=Vector3.SmoothDamp(current,p,ref speed,smoothTime);
        float cave=Overview?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(14,5,Vector3.Distance(current,new Vector3(35,1,-36))));
        transform.rotation=Quaternion.Euler(45-25*cave,124*cave,0);
        view.orthographicSize=Overview?Mathf.Max(42,53/view.aspect):Mathf.Lerp(zoom,7,cave);
        float x=Mathf.Max(0,50-zoom*view.aspect),z=50-zoom*1.4142f;
        Vector3 focus=new Vector3(Mathf.Clamp(current.x,-x,x),current.y,Mathf.Clamp(current.z+1.4f,-z,z));
        focus=Overview?Vector3.up:Vector3.Lerp(focus,new Vector3(35,2,-36),cave);
        transform.position=focus-transform.forward*(Overview?95:34);
        occluded=Physics.Raycast(p,-transform.forward,32,~0,QueryTriggerInteraction.Ignore);
    }
}
