using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
public static partial class Ensemble {
    public static void Inventory(){
        var sc=EditorSceneManager.OpenScene(Main);
        var rows=new List<string>{"module,mesh_assets,renderers_including_LODs,vertices_in_unique_meshes,triangles_in_unique_meshes,vertex_and_index_payload_bytes,materials"};
        foreach(var (id,name) in new[]{("G1","G1 | timber gate under review"),("W1","West gallery | three bays under review"),("GChu1","GChu1 | bell pavilion study"),("NT1","NT1 | rear court proposal")}){
            var root=Named(sc,name);var meshes=root.GetComponentsInChildren<MeshFilter>(true).Select(o=>o.sharedMesh).Where(m=>m!=null).Distinct().ToList();
            if(id=="G1")meshes.Add(Named(sc,"GATE__Clay").GetComponent<MeshFilter>().sharedMesh);
            long bytes=0,triangles=0,vertices=0;
            foreach(var m in meshes){
                vertices+=m.vertexCount;for(int i=0;i<m.vertexBufferCount;i++)bytes+=(long)m.vertexCount*m.GetVertexBufferStride(i);
                for(int s=0;s<m.subMeshCount;s++){if(m.GetTopology(s)!=MeshTopology.Triangles)throw new Exception(m.name);var count=m.GetIndexCount(s);triangles+=count/3;bytes+=count*(m.indexFormat==IndexFormat.UInt32?4:2);}
            }
            var renderers=root.GetComponentsInChildren<MeshRenderer>(true).ToList();if(id=="G1")renderers.Add(Named(sc,"GATE__Clay").GetComponent<MeshRenderer>());
            rows.Add(string.Join(",",id,meshes.Count,renderers.Count,vertices,triangles,bytes,renderers.SelectMany(m=>m.sharedMaterials).Distinct().Count()));
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/inventory.csv"),rows);
    }
}
