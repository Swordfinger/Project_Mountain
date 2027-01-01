using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class CourtBatch:MonoBehaviour {
    Mesh runtime;
    void OnDestroy(){if(runtime)Destroy(runtime);}
    // Combine the static architecture only, keeping original transforms, colliders,
    // textured village prefabs and actor sprites independent.
    public static void Build(Transform ground){
        if(!ground)return;
        var groups=new Dictionary<Material,List<MeshRenderer>>();
        foreach(var src in ground.GetComponentsInChildren<MeshRenderer>()){
            if(!src.enabled||!src.sharedMaterial||src.sharedMaterials.Length!=1)continue;
            if(src.transform.parent!=ground&&src.transform.parent.name!="Paving")continue;
            if(!src.TryGetComponent(out MeshFilter mf)||!mf.sharedMesh||!mf.sharedMesh.isReadable)continue;
            if(!groups.TryGetValue(src.sharedMaterial,out var list))groups[src.sharedMaterial]=list=new List<MeshRenderer>();
            list.Add(src);
        }
        foreach(var entry in groups){
            var list=entry.Value;
            if(list.Count<4)continue;
            var instances=new CombineInstance[list.Count];
            for(int i=0;i<instances.Length;i++){
                instances[i].mesh=list[i].GetComponent<MeshFilter>().sharedMesh;
                instances[i].transform=ground.worldToLocalMatrix*list[i].transform.localToWorldMatrix;
            }
            var chunk=new GameObject("Court · "+entry.Key.name);
            chunk.transform.SetParent(ground,false);
            var mesh=new Mesh{name=chunk.name};
            chunk.AddComponent<CourtBatch>().runtime=mesh;
            mesh.CombineMeshes(instances,true,true);mesh.UploadMeshData(true);
            chunk.AddComponent<MeshFilter>().sharedMesh=mesh;
            var draw=chunk.AddComponent<MeshRenderer>();draw.sharedMaterial=entry.Key;
            draw.shadowCastingMode=list[0].shadowCastingMode;
            foreach(var src in list)src.enabled=false;
        }
    }
}
