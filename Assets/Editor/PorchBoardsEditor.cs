using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
public static class PorchBoardsEditor {
 public const string Dir="Assets/PorchBoards/",Main=Dir+"MP1Visit.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_PORCH_BOARDS");
 public static readonly string[] Scenes=NorthCornersEditor.Scenes.Select(p=>p==NorthCornersEditor.Main?Main:p).ToArray();
 static readonly VertexAttribute[] Channels={VertexAttribute.Position,VertexAttribute.Normal,VertexAttribute.Tangent,VertexAttribute.TexCoord0};
 static Mesh Merge(string name,params Mesh[] parts){
  var vs=new List<Vector3>();var ns=new List<Vector3>();var uv=new List<Vector2>();var ts=new List<Vector4>();var ix=new List<int>();var rows=new List<string>();
  foreach(var src in parts){
   if(src.subMeshCount!=1||src.GetVertexAttributes().Any(a=>!Channels.Contains(a.attribute)))throw new Exception("mesh layout "+src.name);
   using var snap=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(src);var d=snap[0];int n=d.vertexCount;
   using var v=new NativeArray<Vector3>(n,Allocator.Temp);using var no=new NativeArray<Vector3>(n,Allocator.Temp);using var t=new NativeArray<Vector4>(n,Allocator.Temp);using var u=new NativeArray<Vector2>(n,Allocator.Temp);
   using var ids=new NativeArray<int>(d.GetSubMesh(0).indexCount,Allocator.Temp);d.GetIndices(ids,0,true);d.GetVertices(v);d.GetNormals(no);d.GetTangents(t);d.GetUVs(0,u);
   var map=new Dictionary<int,int>();int start=ix.Count;
   foreach(int i in ids){if(!map.TryGetValue(i,out int j)){j=vs.Count;map[i]=j;vs.Add(v[i]);ns.Add(no[i]);ts.Add(t[i]);uv.Add(u[i]);}ix.Add(j);}
   for(int k=0;k<ids.Length;k++){int i=ids[k],j=ix[start+k];if(!vs[j].Equals(v[i])||!ns[j].Equals(no[i])||!ts[j].Equals(t[i])||!uv[j].Equals(u[i]))throw new Exception("changed indexed attribute "+src.name);}
   rows.Add($"{src.name},{n},{map.Count},{ids.Length/3}");
  }
  var mesh=new Mesh{name=name,indexFormat=vs.Count<=65535?IndexFormat.UInt16:IndexFormat.UInt32};
  mesh.SetVertices(vs);mesh.SetNormals(ns);mesh.SetTangents(ts);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);mesh.RecalculateBounds();
  if(!mesh.GetTriangles(0).SequenceEqual(ix)||!mesh.vertices.SequenceEqual(vs)||!mesh.normals.SequenceEqual(ns)||!mesh.tangents.SequenceEqual(ts)||!mesh.uv.SequenceEqual(uv))throw new Exception(name);
  File.WriteAllLines(Path.Combine(Root,"Reports",name+".csv"),new[]{"source,source_vertices,used_vertices,triangles"}.Concat(rows));
  mesh.UploadMeshData(true);string path=Dir+name+".asset";var prior=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if(prior){EditorUtility.CopySerialized(mesh,prior);UnityEngine.Object.DestroyImmediate(mesh);return prior;}AssetDatabase.CreateAsset(mesh,path);return mesh;
 }
 public static void Prepare(){
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(NorthCornersEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);
  sc=EditorSceneManager.OpenScene(Main);var batch=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshFilter>(true);
  var wood=batch.Single(m=>m.name=="Facade__Wood"&&m.GetComponent<MeshRenderer>().enabled);var honey=batch.Single(m=>m.name=="Facade__Honey"&&m.GetComponent<MeshRenderer>().enabled);
  var cleaned=AssetDatabase.LoadAssetAtPath<Mesh>(BoardEditor.Dir+"Facade verified ledger copy.asset");var boards=AssetDatabase.LoadAssetAtPath<Mesh>(BoardEditor.Dir+"Planed fields.asset");
  if(!cleaned||!boards||boards.GetIndexCount(0)!=3528||honey.transform.localToWorldMatrix!=Matrix4x4.identity||honey.GetComponent<MeshRenderer>().sharedMaterial!=AssetDatabase.LoadAssetAtPath<Material>("Assets/CourtyardSky/Core Honey in daylight.mat"))throw new Exception("source, placement or material");
  var bounds=honey.sharedMesh.bounds;var walls=Merge("Porch frame",cleaned);var field=Merge("Honey porch boards",honey.sharedMesh,boards);
  if(!bounds.Contains(field.bounds.min)||!bounds.Contains(field.bounds.max))Debug.Log("Combined facade bounds: "+bounds+" -> "+field.bounds);
  wood.sharedMesh=walls;honey.sharedMesh=field;
  EditorSceneManager.SaveScene(sc);EditorBuildSettings.scenes=Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=44;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_PorchBoards_v44_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }finally{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();}
 }
}
