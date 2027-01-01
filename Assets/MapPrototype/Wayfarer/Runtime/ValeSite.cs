using UnityEngine;
public class ValeSite:MonoBehaviour {
    public int[] loot;
    public Transform lid,sign;
    public bool opened;
    public void Open(){opened=true;lid.localRotation=Quaternion.Euler(-76,0,0);sign.gameObject.SetActive(false);}
    void Awake(){
        if(lid)return;
        var r=GetComponent<SpriteRenderer>();var p=new GameObject("Portrait").AddComponent<SpriteRenderer>();
        p.transform.SetParent(transform,false);p.sprite=r.sprite;p.sharedMaterial=r.sharedMaterial;r.enabled=false;portrait=p.transform;SummitDepth.For(this).Link(p,transform);
    }
    Transform portrait;
    void LateUpdate(){if(portrait)portrait.rotation=Camera.main.transform.rotation;if(sign){sign.rotation=Camera.main.transform.rotation;var p=sign.localPosition;p.y=(lid?1.98f:2.56f)+.084f*Mathf.Sin(Time.time*3);sign.localPosition=p;}}
}
