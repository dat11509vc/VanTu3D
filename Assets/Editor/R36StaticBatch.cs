using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
public static class R36StaticBatch {
    static string Sector(string name){
        if(name.StartsWith("Lower")||name.StartsWith("Middle")||name.StartsWith("Upper")||name.StartsWith("Ridge"))return "Roofs";
        if(name.StartsWith("Terrace"))return "Stonework";
        if(name.StartsWith("East")||name.StartsWith("North")||name.StartsWith("West")||name.StartsWith("PostReturn"))return "Returns";
        return "Front";
    }
    public static List<Mesh> Fold(GameObject root){
        var filters=root.GetComponentsInChildren<MeshFilter>().Where(f=>!f.GetComponent<LODGroup>()).ToArray();
        var groups=filters.GroupBy(f=>(Sector(f.name),f.GetComponent<MeshRenderer>().sharedMaterial));var output=new List<Mesh>();
        foreach(var group in groups){var batch=group.ToArray();string name=group.Key.Item1+"_"+System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(group.Key.Item2));
            var sum=batch.Sum(f=>f.sharedMesh.vertexCount);var dst=new Mesh{name=name,indexFormat=sum>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            dst.CombineMeshes(batch.Select(f=>new CombineInstance{mesh=f.sharedMesh,subMeshIndex=0,transform=Matrix4x4.identity}).ToArray(),true,false);dst.RecalculateBounds();AssetDatabase.CreateAsset(dst,"Assets/R36/Fold_"+name+".asset");
            var go=new GameObject(name);go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=dst;go.AddComponent<MeshRenderer>().sharedMaterial=group.Key.Item2;
            foreach(var f in batch)Object.DestroyImmediate(f.gameObject);output.Add(dst);
        }return output;
    }
}


