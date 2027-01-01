using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Only foliage crossing the line of sight fades. Walls, buildings and all colliders
// retain their original depth and behaviour. No assets are written by this component.
[DefaultExecutionOrder(199)]
public sealed class GroveVeil:MonoBehaviour {
    sealed class Canopy {
        public MeshRenderer renderer;
        public Bounds bounds;
        public Material[] original;
        public Material[] sheer;
        public bool faded;
        public float delay;
    }
    readonly List<Canopy> trees=new();
    readonly Dictionary<Material,Material> copies=new();
    Camera cam;
    ElderFollow follow;
    public int Faded {get;private set;}
    void Awake(){
        cam=Camera.main;
        follow=cam.GetComponent<ElderFollow>();
        foreach(var r in FindObjectsByType<MeshRenderer>()){
            if(r.enabled&&r.name.StartsWith("Grove")&&r.gameObject.scene==gameObject.scene)
                trees.Add(new Canopy{renderer=r,bounds=r.bounds,original=r.sharedMaterials});
        }
    }
    Material Veiled(Material m){
        if(!m||!m.HasProperty("_BaseColor"))return m;
        if(copies.TryGetValue(m,out var transparent))return transparent;
        var copy=new Material(m){name="Canopy • "+m.name};
        copy.SetOverrideTag("RenderType","Transparent");
        copy.SetFloat("_Surface",1);
        copy.SetFloat("_ZWrite",0);
        copy.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);
        copy.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
        copy.SetFloat("_SrcBlendAlpha",(int)BlendMode.One);
        copy.SetFloat("_DstBlendAlpha",(int)BlendMode.OneMinusSrcAlpha);
        copy.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        copy.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        copy.SetShaderPassEnabled("DepthOnly",false);
        copy.SetShaderPassEnabled("DepthNormals",false);
        copy.renderQueue=(int)RenderQueue.Transparent-3;
        var color=copy.GetColor("_BaseColor");color.a=.18f;copy.SetColor("_BaseColor",color);
        copies.Add(m,copy);
        return copy;
    }
    void LateUpdate(){
        var tr=cam.transform;
        var up=tr.up;var forward=tr.forward;
        Vector3 pos=transform.position;
        var head=new Ray(pos+up*1.53f,-forward);
        var body=new Ray(pos+up*.58f,-forward);
        Faded=0;
        foreach(var a in trees){
            if(!a.renderer)continue;
            bool crosses=(!follow||!follow.Overview)&&a.bounds.SqrDistance(pos)<154&&
                (a.bounds.IntersectRay(head,out float dh)&&dh<14||a.bounds.IntersectRay(body,out float db)&&db<14);
            a.delay=crosses?.17f:Mathf.Max(0,a.delay-Time.deltaTime);
            bool show=a.delay>0;
            if(show)Faded++;
            if(show==a.faded)continue;
            if(show&&a.sheer==null)a.sheer=System.Array.ConvertAll(a.original,Veiled);
            a.renderer.sharedMaterials=show?a.sheer:a.original;
            a.faded=show;
        }
    }
    void OnDisable(){
        foreach(var a in trees)if(a.faded&&a.renderer){a.renderer.sharedMaterials=a.original;a.faded=false;}
    }
    void OnDestroy(){
        foreach(var item in copies.Values)Destroy(item);
    }
}
