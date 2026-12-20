using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
public static partial class ContinuityEditor {
 sealed class Data {public Vector3[] v,n;public Vector4[] t;public Vector2[] uv;public int[] ix;}
 static Data Read(Mesh m){
  if(m.subMeshCount!=1||m.GetVertexAttributes().Any(a=>!new[]{VertexAttribute.Position,VertexAttribute.Normal,VertexAttribute.Tangent,VertexAttribute.TexCoord0}.Contains(a.attribute)))throw new Exception("Unexpected vertex layout "+m.name);
  using var snapshot=MeshUtility.AcquireReadOnlyMeshData(m);var d=snapshot[0];int count=d.vertexCount;
  using var v=new NativeArray<Vector3>(count,Allocator.Temp);using var n=new NativeArray<Vector3>(count,Allocator.Temp);using var t=new NativeArray<Vector4>(count,Allocator.Temp);using var uv=new NativeArray<Vector2>(count,Allocator.Temp);using var ix=new NativeArray<int>(d.GetSubMesh(0).indexCount,Allocator.Temp);
  d.GetVertices(v);d.GetNormals(n);d.GetTangents(t);d.GetUVs(0,uv);d.GetIndices(ix,0,true);return new Data{v=v.ToArray(),n=n.ToArray(),t=t.ToArray(),uv=uv.ToArray(),ix=ix.ToArray()};
 }
 static Mesh Store(string name,params Data[] parts){
  var v=new List<Vector3>();var n=new List<Vector3>();var t=new List<Vector4>();var uv=new List<Vector2>();var ix=new List<int>();
  foreach(var p in parts){var map=new Dictionary<int,int>();int start=ix.Count;
   foreach(int i in p.ix){if(!map.TryGetValue(i,out int j)){j=v.Count;map[i]=j;v.Add(p.v[i]);n.Add(p.n[i]);t.Add(p.t[i]);uv.Add(p.uv[i]);}ix.Add(j);}
   for(int k=0;k<p.ix.Length;k++){int i=p.ix[k],j=ix[start+k];if(v[j]!=p.v[i]||n[j]!=p.n[i]||t[j]!=p.t[i]||uv[j]!=p.uv[i])throw new Exception("changed indexed attribute");}
  }
  var m=new Mesh{name=name,indexFormat=v.Count<=65535?IndexFormat.UInt16:IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetTangents(t);m.SetUVs(0,uv);m.SetTriangles(ix,0);m.RecalculateBounds();m.UploadMeshData(true);
  var prior=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+name+".asset");if(prior){EditorUtility.CopySerialized(m,prior);UnityEngine.Object.DestroyImmediate(m);return prior;}AssetDatabase.CreateAsset(m,Dir+name+".asset");return m;
 }
 public static void Prepare(){
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(LotusMiddleEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);sc=EditorSceneManager.OpenScene(Main);
  var filters=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshFilter>(true);var wood=filters.Single(f=>f.name=="Facade__Wood"&&f.GetComponent<MeshRenderer>().enabled);var honey=filters.Single(f=>f.name=="Facade__Honey"&&f.GetComponent<MeshRenderer>().enabled);
  if(wood.transform.localToWorldMatrix!=Matrix4x4.identity||honey.transform.localToWorldMatrix!=Matrix4x4.identity)throw new Exception("transform");
  var w=Read(wood.sharedMesh);var h=Read(honey.sharedMesh);int oldWood=w.ix.Length/3,oldHoney=h.ix.Length/3;long oldMemory=Profiler.GetRuntimeMemorySizeLong(wood.sharedMesh)+Profiler.GetRuntimeMemorySizeLong(honey.sharedMesh);
  var keep=new List<int>();int removed=0;var report=new List<string>{"source_triangle,a_x,a_y,a_z,b_x,b_y,b_z,c_x,c_y,c_z"};
  for(int i=0;i<w.ix.Length;i+=3){bool cut=false;foreach(int bay in Bays)foreach(var(y,Y)in new[]{(166.27f,170.13f),(170.27f,173.13f)})cut|=Enumerable.Range(0,3).All(j=>InPanel(w.v[w.ix[i+j]],bay,y,Y));
   if(cut){removed++;var pts=Enumerable.Range(0,3).SelectMany(j=>new[]{w.v[w.ix[i+j]].x,w.v[w.ix[i+j]].z+148,w.v[w.ix[i+j]].y});report.Add((i/3)+","+string.Join(",",pts.Select(x=>x.ToString("R",System.Globalization.CultureInfo.InvariantCulture))));}
   else keep.AddRange(new[]{w.ix[i],w.ix[i+1],w.ix[i+2]});
  }if(removed!=96)throw new Exception("source panels "+removed);w.ix=keep.ToArray();File.WriteAllLines(Path.Combine(Root,"Reports/replaced-faces.csv"),report);
  using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules/outer.bin")));if(rd.ReadInt32()!=1)throw new Exception("groups");rd.ReadBytes(rd.ReadInt32());int nv=rd.ReadInt32(),ni=rd.ReadInt32();var vv=new Vector3[nv];var nn=new Vector3[nv];var uu=new Vector2[nv];var ids=new int[ni];
  for(int j=0;j<nv;j++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();vv[j]=new(x,z,y-148);nn[j]=new(a,c,b);uu[j]=new(rd.ReadSingle(),rd.ReadSingle());}
  for(int j=0;j<ni;j+=3){ids[j]=rd.ReadInt32();ids[j+2]=rd.ReadInt32();ids[j+1]=rd.ReadInt32();}if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("trailing binary");
  // Parameterize each replacement on the exact source stock extrema in Unity-local float32.
  // Site coordinates around y=170 m lose precision when reduced to y-148 after export.
  // This map is defined by the original closed stock, not a larger QA tolerance.
  var sourceStock=Read(wood.sharedMesh);var anchorRows=new List<string>{"bay,y,Y,max_delta_m"};
  foreach(int bay in Bays)foreach(var(y,Y)in new[]{(166.27f,170.13f),(170.27f,173.13f)}){
   var oldPoints=new List<Vector3>();for(int i=0;i<sourceStock.ix.Length;i+=3)if(Enumerable.Range(0,3).All(j=>InPanel(sourceStock.v[sourceStock.ix[i+j]],bay,y,Y)))oldPoints.AddRange(Enumerable.Range(0,3).Select(j=>sourceStock.v[sourceStock.ix[i+j]]));
   var affected=Enumerable.Range(0,nv).Where(i=>InPanel(vv[i],bay,y,Y)).ToArray();var oldMin=new Vector3(oldPoints.Min(p=>p.x),oldPoints.Min(p=>p.y),oldPoints.Min(p=>p.z));var oldMax=new Vector3(oldPoints.Max(p=>p.x),oldPoints.Max(p=>p.y),oldPoints.Max(p=>p.z));
   var newMin=new Vector3(affected.Min(i=>vv[i].x),affected.Min(i=>vv[i].y),affected.Min(i=>vv[i].z));var newMax=new Vector3(affected.Max(i=>vv[i].x),affected.Max(i=>vv[i].y),affected.Max(i=>vv[i].z));float delta=0;
   float Anchor(float x,float a,float b,float A,float B)=>x==a?A:x==b?B:(float)(A+((double)x-a)/(b-a)*((double)B-A));
   foreach(int i in affected){var p=vv[i];vv[i]=new(Anchor(p.x,newMin.x,newMax.x,oldMin.x,oldMax.x),Anchor(p.y,newMin.y,newMax.y,oldMin.y,oldMax.y),Anchor(p.z,newMin.z,newMax.z,oldMin.z,oldMax.z));delta=Mathf.Max(delta,Vector3.Distance(p,vv[i]));}
   anchorRows.Add(FormattableString.Invariant($"{bay},{y:R},{Y:R},{delta:R}"));
  }
  File.WriteAllLines(Path.Combine(Root,"Reports/source-coordinate-anchor.csv"),anchorRows);
  var module=new Mesh{name="Eight outer soffits",vertices=vv,normals=nn,uv=uu,triangles=ids};module.RecalculateBounds();module.RecalculateTangents();
  if(module.tangents.Any(t=>!float.IsFinite(t.sqrMagnitude)||new Vector3(t.x,t.y,t.z).magnitude<.9f))throw new Exception("tangent");
  double minArea=double.PositiveInfinity;for(int i=0;i<ids.Length;i+=3){double area=Vector3.Cross(vv[ids[i+1]]-vv[ids[i]],vv[ids[i+2]]-vv[ids[i]]).magnitude*.5;minArea=Math.Min(minArea,area);}if(minArea<1e-8)throw new Exception("float32 area");
  var oldW=wood.sharedMesh;var oldH=honey.sharedMesh;wood.sharedMesh=Store("Frame without outer stock",w);honey.sharedMesh=Store("Honey full front soffits",h,Read(module));
  File.WriteAllText(Path.Combine(Root,"Reports/mesh-cost.json"),$"{{\"wood_before\":{oldWood},\"honey_before\":{oldHoney},\"removed\":{removed},\"inserted\":{ni/3},\"wood_after\":{wood.sharedMesh.GetIndexCount(0)/3},\"honey_after\":{honey.sharedMesh.GetIndexCount(0)/3},\"mesh_memory_before_editor\":{oldMemory},\"mesh_memory_after_editor\":{Profiler.GetRuntimeMemorySizeLong(wood.sharedMesh)+Profiler.GetRuntimeMemorySizeLong(honey.sharedMesh)},\"minimum_float32_triangle_area\":{minArea.ToString("R",System.Globalization.CultureInfo.InvariantCulture)}}}");
  File.WriteAllLines(Path.Combine(Root,"Reports/swap-paths.txt"),new[]{AssetDatabase.GetAssetPath(oldW),AssetDatabase.GetAssetPath(oldH),AssetDatabase.GetAssetPath(wood.sharedMesh),AssetDatabase.GetAssetPath(honey.sharedMesh)});
  UnityEngine.Object.DestroyImmediate(module);EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
}
