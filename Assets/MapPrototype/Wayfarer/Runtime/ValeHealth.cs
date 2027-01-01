using UnityEngine;
public sealed class ValeHealth : MonoBehaviour {
    public int maximum=100,defense;
    public void SetLimit(int cap){HP=Mathf.Clamp(HP+cap-maximum,HP==0?0:1,cap);maximum=cap;}
    public bool training;
    public int HP {get;private set;}
    public int Hits {get;private set;}
    public float Flash => Mathf.Clamp01(1-(Time.time-last)/.19f);
    float last=-20;
    int loss;
    Renderer[] wood;
    MaterialPropertyBlock block;
    void Awake(){
        HP=maximum;
        if(training){wood=GetComponentsInChildren<Renderer>();block=new MaterialPropertyBlock();}
    }
    public void Hit(int points){
        if(HP<=0||points<=0)return;
        loss=Mathf.Min(Mathf.Max(1,points-defense),HP);HP-=loss;Hits++;last=Time.time;
        if(TryGetComponent(out ValeMotor motor))motor.Flinch();
    }
    void Update(){
        if(!training)return;
        if(HP==0&&Time.time-last>1.35f)HP=maximum;
        if(Time.time-last<.32f||block!=null&&!block.isEmpty){
            foreach(var r in wood){
                block.Clear();
                if(Flash>0)block.SetColor("_BaseColor",Color.Lerp(r.sharedMaterial.color,Color.white,Flash));
                r.SetPropertyBlock(block);
            }
        }
    }
    void OnGUI(){
        if(!training||!Camera.main)return;
        var game=Object.FindAnyObjectByType<ValeJourney>();if(game&&game.Locked)return;
        var cam=Camera.main;var w=transform.position+Vector3.up*2.86f;
        var p=cam.WorldToScreenPoint(w);
        if(p.z<=0||cam.orthographicSize>25||Physics.Raycast(w,-cam.transform.forward,30,~0,QueryTriggerInteraction.Ignore))return;
        var old=GUI.color;var x=p.x;var y=Screen.height-p.y;
        float width=Mathf.Clamp(Screen.height/cam.orthographicSize*.85f,46,110);
        GUI.color=new Color(.14f,.085f,.06f,.9f);
        GUI.DrawTexture(new Rect(x-width/2-2,y-2,width+4,10),Texture2D.whiteTexture);
        GUI.color=Color.Lerp(new Color(.88f,.24f,.12f),Color.white,Flash);
        GUI.DrawTexture(new Rect(x-width/2,y,width*HP/maximum,6),Texture2D.whiteTexture);
        float age=Time.time-last;
        if(age<.85f){
            GUI.color=Color.white;
            var style=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            var rect=new Rect(x-40,y-36-age*38,80,32);
            style.normal.textColor=Color.black;GUI.Label(rect,"−"+loss,style);
            rect.y-=2;style.normal.textColor=new Color(1,.89f,.48f);GUI.Label(rect,"−"+loss,style);
        }
        GUI.color=old;
    }
}

