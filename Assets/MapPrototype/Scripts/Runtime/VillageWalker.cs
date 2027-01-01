using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class VillageWalker : MonoBehaviour
{
    public Camera view;
    public float speed=7;
    CharacterController motor;
    bool overview;
    float zoom=13;
    void Awake(){ motor=GetComponent<CharacterController>(); }
    void Update(){
        var k=Keyboard.current;
        if(k==null)return;
        if(k.tabKey.wasPressedThisFrame)overview=!overview;
        if(Mouse.current!=null)zoom=Mathf.Clamp(zoom-Mouse.current.scroll.ReadValue().y*.01f,7,24);
        Vector3 d=new Vector3((k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0),0,
            (k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0));
        if(!overview)SummitMotion.Move(motor,(d.normalized*speed+Vector3.down*5)*Time.deltaTime);
    }
    void LateUpdate(){
        view.orthographicSize=overview?Mathf.Max(42,53/view.aspect):zoom;
        var p=transform.position;
        var focus=overview?Vector3.up:new Vector3(Mathf.Clamp(p.x,-34,34),1,Mathf.Clamp(p.z+3,-34,35));
        float cave=overview?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(15,5,Vector3.Distance(p,new Vector3(35,0,-36))));
        view.transform.rotation=Quaternion.Euler(46-26*cave,124*cave,0);
        focus=Vector3.Lerp(focus,new Vector3(35,2,-36),cave);
        view.orthographicSize=Mathf.Lerp(view.orthographicSize,8,cave);
        view.transform.position=focus-view.transform.forward*(overview?95:35);
    }
}
