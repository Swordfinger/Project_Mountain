using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;

// The projected card stays camera-facing, the depth of each opaque pixel
// belongs to the actor. Effects, water, health bars and shadows keep their shaders.
[DefaultExecutionOrder(245)]
public sealed class SummitDepth : MonoBehaviour {
    struct Part {public SpriteRenderer view;public Transform feet;public bool staff;}
    readonly List<Part> parts=new();
    Material card;
    MaterialPropertyBlock block;
    static readonly int Anchor=Shader.PropertyToID("_Foot"), Tint=Shader.PropertyToID("_Tint"), Crystal=Shader.PropertyToID("_Crystal");
    DuelHero hero;
    public static SummitDepth For(Component owner){
        return owner.TryGetComponent<SummitDepth>(out var d)?d:owner.gameObject.AddComponent<SummitDepth>();
    }
    void Awake(){
        block=new MaterialPropertyBlock();
        hero=GetComponent<DuelHero>();
        card=new Material(Resources.Load<Shader>("FootDepth")){name="Foot depth • cutout"};
    }
    public void Link(SpriteRenderer sr,Transform foot,bool staff=false){
        if(!sr||!foot)return;
        sr.sharedMaterial=card;sr.spriteSortPoint=SpriteSortPoint.Pivot;
        parts.Add(new Part{view=sr,feet=foot,staff=staff});
    }
    void LateUpdate(){
        foreach(var part in parts){
            var sr=part.view;
            if(!sr||!part.feet||!sr.enabled||!sr.gameObject.activeInHierarchy)continue;
            if(sr.sharedMaterial!=card&&sr.sharedMaterial&&sr.sharedMaterial.shader.name=="YoungElder/Ink")continue;
            if(sr.sharedMaterial!=card)sr.sharedMaterial=card;
            var p=part.feet.position;
            sr.GetPropertyBlock(block);
            float order=Mathf.Clamp(sr.sortingOrder,-5,5)*.002f;
            block.SetVector(Anchor,new Vector4(p.x,p.y,p.z,order));
            var tint=sr.color;
            block.SetVector(Tint,(Vector4)(QualitySettings.activeColorSpace==ColorSpace.Linear?tint.linear:tint));
            Vector4 gem=Vector4.zero;
            if(part.staff&&hero&&hero.arm==1&&hero.w){
                Color c=hero.w.CrystalColor;
                if(QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;
                gem=new Vector4(c.r,c.g,c.b,1+hero.pose.Charge01*.52f);
            }
            block.SetVector(Crystal,gem);
            sr.SetPropertyBlock(block);
        }
    }
    void OnDestroy(){if(card)Destroy(card);}
}