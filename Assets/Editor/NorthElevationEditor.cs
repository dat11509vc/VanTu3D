using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;

public static class NorthElevationEditor {
 public const string Dir="Assets/NorthElevation/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close};
 public static string Root=>Environment.GetEnvironmentVariable("VT_NORTH_ELEVATION");
 public static void ConfigureScenes()=>EditorBuildSettings.scenes=Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
 static T Copy<T>(T asset) where T:UnityEngine.Object{
  if(!asset)throw new ArgumentNullException(nameof(asset));string src=AssetDatabase.GetAssetPath(asset),dst=Dir+Path.GetFileName(src);
  if(!File.Exists(dst)&&!AssetDatabase.CopyAsset(src,dst))throw new IOException(dst);
  return AssetDatabase.LoadAssetAtPath<T>(dst);
 }
 static Mesh Pack(Mesh src,List<string> sizes){
  using var snap=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(src);var d=snap[0];var used=new SortedSet<int>();var lists=new List<int[]>();
  for(int i=0;i<d.subMeshCount;i++){using var idx=new NativeArray<int>(d.GetSubMesh(i).indexCount,Allocator.Temp);d.GetIndices(idx,i);var a=idx.ToArray();used.UnionWith(a);lists.Add(a);}
  int[] sourceVerts=used.ToArray();int n=sourceVerts.Length;var remap=new int[d.vertexCount];
  for(int i=0;i<n;i++)remap[sourceVerts[i]]=i;
  var writable=Mesh.AllocateWritableMeshData(1);var dst=writable[0];dst.SetVertexBufferParams(n,src.GetVertexAttributes());
  long before=0,after=0;
  for(int stream=0;stream<src.vertexBufferCount;stream++){
   int stride=src.GetVertexBufferStride(stream);var original=d.GetVertexData<byte>(stream);var target=dst.GetVertexData<byte>(stream);before+=original.Length;after+=target.Length;
   for(int i=0;i<n;i++)NativeArray<byte>.Copy(original,sourceVerts[i]*stride,target,i*stride,stride);
  }
  int count=lists.Sum(x=>x.Length),cursor=0;bool shortIndex=n<=ushort.MaxValue;var format=shortIndex?IndexFormat.UInt16:IndexFormat.UInt32;
  dst.SetIndexBufferParams(count,format);var values=lists.SelectMany(t=>t).Select(v=>remap[v]).ToArray();if(shortIndex)dst.GetIndexData<ushort>().CopyFrom(values.Select(v=>(ushort)v).ToArray());else dst.GetIndexData<int>().CopyFrom(values);
  for(int i=0;i<count;i++)if(sourceVerts[values[i]]<0)throw new Exception("remap");
  dst.subMeshCount=lists.Count;for(int i=0;i<lists.Count;i++){dst.SetSubMesh(i,new SubMeshDescriptor(cursor,lists[i].Length),MeshUpdateFlags.DontRecalculateBounds);cursor+=lists[i].Length;}
  var result=new Mesh{name="MP1 "+src.name};Mesh.ApplyAndDisposeWritableMeshData(writable,result);result.bounds=src.bounds;before+=(long)count*(src.indexFormat==IndexFormat.UInt32?4:2);after+=(long)count*(shortIndex?2:4);
  using(var check=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(result)){
   var m=check[0];for(int i=0;i<lists.Count;i++){using var indices=new NativeArray<int>(lists[i].Length,Allocator.Temp);m.GetIndices(indices,i);for(int j=0;j<indices.Length;j++)if(sourceVerts[indices[j]]!=lists[i][j])throw new Exception("triangle "+i);}
   for(int s=0;s<src.vertexBufferCount;s++){int size=src.GetVertexBufferStride(s);var a=d.GetVertexData<byte>(s);var b=m.GetVertexData<byte>(s);for(int i=0;i<n;i++)for(int j=0;j<size;j++)if(a[sourceVerts[i]*size+j]!=b[i*size+j])throw new Exception("attribute stream");}
  }
  string path=Dir+result.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(result,old);UnityEngine.Object.DestroyImmediate(result);result=old;}else AssetDatabase.CreateAsset(result,path);
  sizes.Add($"{src.name},{d.vertexCount},{n},{count/3},{before},{after}");return result;
 }
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(NorthHallEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException("copy v17");sc=EditorSceneManager.OpenScene(Main);
  var study=EditorSceneManager.OpenScene(TerraceEditor.Main,OpenSceneMode.Additive);var trial=study.GetRootGameObjects().Select(o=>o.GetComponent<TerraceChoice>()).Single(o=>o);trial.Select(2);
  var originals=sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshFilter>(true)).Where(m=>m.GetComponent<MeshRenderer>()&&m.GetComponent<MeshRenderer>().enabled&&m.gameObject.activeInHierarchy).ToLookup(m=>m.name);
  var sizes=new List<string>{"mesh,source_vertices,packed_vertices,triangles,reference_stream_bytes,packed_stream_bytes"};
  for(int i=0;i<trial.receivers.Length;i++){var f=originals[trial.receivers[i].name].Single();if(f.sharedMesh!=trial.originals[i])throw new Exception("v17 surface "+f.name);f.sharedMesh=Pack(trial.retained[i],sizes);}
  var root=new GameObject("MP1 | finished north terrace");SceneManager.MoveGameObjectToScene(root,sc);
  foreach(var set in new[]{trial.skin,trial.edge}){
   set.transform.SetParent(null,true);SceneManager.MoveGameObjectToScene(set,sc);set.transform.SetParent(root.transform,true);set.SetActive(true);
  }
  EditorSceneManager.CloseScene(study,true);
  var meshes=new Dictionary<Mesh,Mesh>();
  Mesh Resolve(Mesh src){if(!meshes.TryGetValue(src,out var copy)){copy=Copy(src);meshes.Add(src,copy);}return copy;}
  foreach(var mf in root.GetComponentsInChildren<MeshFilter>())mf.sharedMesh=Resolve(mf.sharedMesh);
  foreach(var co in root.GetComponentsInChildren<MeshCollider>())co.sharedMesh=Resolve(co.sharedMesh);
  foreach(var ren in root.GetComponentsInChildren<MeshRenderer>()){
   ren.enabled=true;var src=ren.sharedMaterial;if(!AssetDatabase.GetAssetPath(src).StartsWith(TerraceEditor.Dir,StringComparison.Ordinal))continue;
   var mat=Copy(src);mat.shader=Copy(src.shader);
   foreach(string key in new[]{"_SkyField","_Bounce","_BaseMap","_BumpMap"}){var t=src.GetTexture(key);string path=t?AssetDatabase.GetAssetPath(t):"";
    if(path.StartsWith(TerraceEditor.Dir)||path.StartsWith("Assets/CentralBayLab/"))mat.SetTexture(key,Copy(t));}
   EditorUtility.SetDirty(mat);ren.sharedMaterial=mat;
  }
  var vis=root.AddComponent<NorthElevationVisibility>();vis.eye=UnityEngine.Object.FindAnyObjectByType<UXApp>().view.transform;vis.daylight=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.isActiveAndEnabled&&l.type==LightType.Directional);vis.additions=root.GetComponentsInChildren<MeshRenderer>(true);
  if(vis.additions.Length!=6||!root.transform.Find("RT1 terrace edge")||UnityEngine.Object.FindAnyObjectByType<TerraceChoice>())throw new Exception("scope");
  ConfigureScenes();EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/streams.csv"),sizes);
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  ConfigureScenes();var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.productName!="Vân Tự MP1"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("release config");int old=PlayerSettings.Android.bundleVersionCode;
  try{PlayerSettings.Android.bundleVersionCode=18;AssetDatabase.SaveAssets();var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_NorthElevation_v18_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors>0)throw new Exception("build v18");}
  catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
