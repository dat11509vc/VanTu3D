using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
public static partial class WestWelcomeEditor{
 static void LineSoffit(){
  var owner=GameObject.Find("WELCOME__Clay").GetComponent<MeshFilter>();var old=owner.sharedMesh;
  using var snap=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(old);var d=snap[0];if(d.subMeshCount!=1)throw new Exception("roof source");
  using var pos=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var ns=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var uv=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp);using var ix=new NativeArray<int>(d.GetSubMesh(0).indexCount,Allocator.Temp);
  d.GetVertices(pos);d.GetNormals(ns);d.GetUVs(0,uv);d.GetIndices(ix,0);
  var remap=new Dictionary<(int,int),int>();var vs=new List<Vector3>();var normals=new List<Vector3>();var st=new List<Vector2>();var faces=new[]{new List<int>(),new List<int>()};
  for(int i=0;i<ix.Length;i+=3){
   Vector3 N=Vector3.Cross(pos[ix[i+1]]-pos[ix[i]],pos[ix[i+2]]-pos[ix[i]]).normalized;
   bool board=N.y<-.2f;int axis=board?(Mathf.Abs(N.x)>Mathf.Abs(N.z)?1:2):0;
   for(int j=0;j<3;j++){
    int source=ix[i+j];if(!remap.TryGetValue((source,axis),out int dest)){
     dest=vs.Count;remap[(source,axis)]=dest;vs.Add(pos[source]);normals.Add(ns[source]);var q=owner.transform.TransformPoint(pos[source]);
     st.Add(!board?uv[source]:new Vector2((axis==1?q.x+63:q.z+122)/1.04f,(axis==1?q.z+122:q.x+63)/4.7f));
    }
    faces[board?1:0].Add(dest);
   }
  }
  if(faces[1].Count!=552*3||ix.Length!=1200*3)throw new Exception("roof partition "+faces[1].Count);
  var mesh=new Mesh{name="WP1 roof and soffit"};mesh.SetVertices(vs);mesh.SetNormals(normals);mesh.SetUVs(0,st);mesh.subMeshCount=2;
  mesh.SetTriangles(faces[0],0);mesh.SetTriangles(faces[1],1);mesh.RecalculateTangents();mesh.RecalculateBounds();
  owner.sharedMesh=Store(mesh);var rr=owner.GetComponent<MeshRenderer>();rr.sharedMaterials=new[]{rr.sharedMaterial,AssetDatabase.LoadAssetAtPath<Material>("Assets/RoofCourses/Lining.mat")};
  File.WriteAllText(Path.Combine(Root,"Reports/lining.txt"),$"Downward faces {faces[1].Count/3}. Other faces {faces[0].Count/3}. Position, winding and normals copied from the original indices; upward and edge UVs copied.");
 }
}
