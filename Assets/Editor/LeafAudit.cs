using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Collections;
public static class LeafAudit {
 public static void Run(){
 var before=AssetDatabase.GetDependencies(HorizonEditor.Main,true);var after=AssetDatabase.GetDependencies(LeafEditor.Main,true);
 File.WriteAllLines(Path.Combine(LeafSurvey.Root,"Reports/dependencies-removed.txt"),before.Except(after));File.WriteAllLines(Path.Combine(LeafSurvey.Root,"Reports/dependencies-added.txt"),after.Except(before));
 EditorSceneManager.OpenScene(LeafEditor.Main);var pairs=LeafEditor.Pairs();if(pairs.Count!=16)throw new Exception("unexpected tree count "+pairs.Count);
 var rows=new List<string>{"mesh,vertices,triangles,minimum_triangle_area,minimum_normal_length,minimum_tangent_length,uv_degenerate_faces,mesh_editor_bytes,index_vertex_bytes"};
 foreach(var mesh in pairs.Select(p=>p.fresh).Distinct()){
 using var snapshot=MeshUtility.AcquireReadOnlyMeshData(mesh);var d=snapshot[0];
 using var v=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var n=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var uv=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp);using var t=new NativeArray<Vector4>(d.vertexCount,Allocator.Temp);d.GetVertices(v);d.GetNormals(n);d.GetUVs(0,uv);d.GetTangents(t);
 double minArea=double.MaxValue;float minN=float.MaxValue,minT=float.MaxValue;int badUV=0,total=0;
 for(int i=0;i<v.Length;i++){if(!float.IsFinite(v[i].sqrMagnitude+n[i].sqrMagnitude+uv[i].sqrMagnitude+t[i].sqrMagnitude))throw new Exception("Non-finite "+mesh.name+" vertex "+i);minN=Mathf.Min(minN,n[i].magnitude);minT=Mathf.Min(minT,new Vector3(t[i].x,t[i].y,t[i].z).magnitude);}
 for(int s=0;s<d.subMeshCount;s++){
 using var ids=new NativeArray<int>(d.GetSubMesh(s).indexCount,Allocator.Temp);d.GetIndices(ids,s);total+=ids.Length/3;
 for(int j=0;j<ids.Length;j+=3){int a=ids[j],b=ids[j+1],c=ids[j+2];var x=v[b]-v[a];var y=v[c]-v[a];double cx=(double)x.y*y.z-(double)x.z*y.y,cy=(double)x.z*y.x-(double)x.x*y.z,cz=(double)x.x*y.y-(double)x.y*y.x;double area=.5*Math.Sqrt(cx*cx+cy*cy+cz*cz);minArea=Math.Min(area,minArea);if(area<1e-10)throw new Exception(mesh.name+" degenerate "+j/3);var ab=uv[b]-uv[a];var ac=uv[c]-uv[a];if(Mathf.Abs(ab.x*ac.y-ab.y*ac.x)<1e-9)badUV++;}
 }
 long bytes=0;for(int s=0;s<mesh.vertexBufferCount;s++)bytes+=(long)mesh.GetVertexBufferStride(s)*mesh.vertexCount;bytes+=mesh.GetIndexCount(0)*(mesh.indexFormat==UnityEngine.Rendering.IndexFormat.UInt16?2:4);
 rows.Add(FormattableString.Invariant($"{mesh.name},{mesh.vertexCount},{total},{minArea:G9},{minN:G9},{minT:G9},{badUV},{Profiler.GetRuntimeMemorySizeLong(mesh)},{bytes}"));
 if(minN<.9f||minT<.9f||badUV>0)throw new Exception(mesh.name+" attributes");
 }
 File.WriteAllLines(Path.Combine(LeafSurvey.Root,"Reports/geometry.csv"),rows);EditorApplication.Exit(0);
 }
}
