using UnityEngine;
using V=UnityEngine.Vector3;
// One compact convex hull shared by the round surfaces of a single village.
// 64 sides, 252 triangles, no triangulation of decorative water or masonry.
sealed class VillageCollisionGeometry : MonoBehaviour {
    Mesh cylinder;
    public static Transform Part(GameObject parent,string label){
        var go=new GameObject(label){layer=parent.layer};
        go.transform.SetParent(parent.transform,false);
        return go.transform;
    }
    public void Disc(GameObject parent,string label,float radius,float low,float high){
        if(!cylinder)cylinder=MakeCylinder();
        var t=Part(parent,label);
        t.localPosition=V.up*low;
        t.localScale=new V(radius,high-low,radius);
        var c=t.gameObject.AddComponent<MeshCollider>();
        c.convex=true;
        c.sharedMesh=cylinder;
    }
    static Mesh MakeCylinder(){
        const int n=64;
        var v=new V[n*2];
        var indices=new int[12*(n-1)];
        int cursor=0;
        void Tri(int a,int b,int c){indices[cursor++]=a;indices[cursor++]=b;indices[cursor++]=c;}
        for(int i=0;i<n;i++){
            float a=2*Mathf.PI*i/n;
            v[i]=new V(Mathf.Sin(a),0,Mathf.Cos(a));
            v[i+n]=v[i]+V.up;
            int j=(i+1)%n;
            Tri(i,j,i+n);Tri(i+n,j,j+n);
            if(i>0&&j!=0){Tri(0,j,i);Tri(n,i+n,j+n);}
        }
        return new Mesh{name="Village solid cylinder",vertices=v,triangles=indices};
    }
    void OnDestroy(){if(cylinder)Destroy(cylinder);}
}
