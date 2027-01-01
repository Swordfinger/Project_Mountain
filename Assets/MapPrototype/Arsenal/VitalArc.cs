using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;

// Local +Z is the exposed side. Mesh is built once, then only rotated and scaled.
public sealed class VitalArc {
    readonly Mesh mesh=new Mesh{name="Faceted vital"};
    readonly MeshRenderer view;
    readonly List<V> verts=new();
    readonly List<Color> colors=new();
    readonly List<int> tris=new();
    Color[] alignedColors;
    bool lit;
    static V Rad(float deg,float r)=>Quaternion.Euler(0,deg,0)*V.forward*r;
    void Quad(V a,V b,V c,V d,Color col){
        int i=verts.Count;
        verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
        for(int k=0;k<4;k++)colors.Add(col);
        tris.Add(i);tris.Add(i+1);tris.Add(i+2);
        tris.Add(i+2);tris.Add(i+3);tris.Add(i);
    }
    void Arc(float start,float end,float inner,float outer,Color c){
        for(int i=0;i<24;i++){
            float a=Mathf.Lerp(start,end,i/24f),b=Mathf.Lerp(start,end,(i+1)/24f);
            Quad(Rad(a,inner),Rad(a,outer),Rad(b,outer),Rad(b,inner),c);
        }
    }
    void Gem(float width,float height,Color c){
        V p=V.forward*1.09f;
        Quad(p-V.right*width,p+V.forward*height,p+V.right*width,p-V.forward*height,c);
    }
    public VitalArc(Transform parent,Material ink){
        var go=new GameObject("Vital • approach sector");
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        view=go.AddComponent<MeshRenderer>();view.sharedMaterial=ink;view.sortingOrder=-2;
        Color shadow=new Color(.21f,.055f,.09f,.96f),ruby=new Color(1,.23f,.15f),
            gold=new Color(1,.72f,.24f),ivory=new Color(1,.98f,.79f);
        Arc(-45,45,.74f,1.19f,new Color(1,.27f,.11f,.22f));
        Arc(-45,45,.90f,1.17f,shadow);Arc(-43,43,.93f,1.14f,ruby);
        Arc(-41,41,1.046f,1.127f,gold);Arc(-31,31,1.077f,1.121f,ivory);
        Arc(-43,-39,.77f,1.21f,gold);Arc(39,43,.77f,1.21f,gold);
        Gem(.225f,.32f,shadow);Gem(.182f,.27f,gold);Gem(.112f,.17f,ruby);Gem(.064f,.1f,ivory);
        alignedColors=colors.ToArray();
        for(int i=0;i<alignedColors.Length;i++){
            if(colors[i]==ruby)alignedColors[i]=new Color(.11f,.83f,.67f);
            else if(colors[i]==gold)alignedColors[i]=new Color(.72f,1,.82f);
        }
        mesh.SetVertices(verts);mesh.SetColors(colors);mesh.SetTriangles(tris,0);
        view.enabled=false;
    }
    public void Show(V side,float radius,bool aligned,bool visible){
        view.enabled=visible;
        if(!visible)return;
        if(aligned!=lit){
            lit=aligned;
            if(lit)mesh.colors=alignedColors;else mesh.SetColors(colors);
        }
        var tr=view.transform;
        tr.localPosition=V.up*.09f;
        tr.rotation=Quaternion.LookRotation(side);
        tr.localScale=V.one*radius*(aligned?1.04f+.025f*Mathf.Sin(Time.time*9):1);
    }
    public void Dispose()=>Object.Destroy(mesh);
}