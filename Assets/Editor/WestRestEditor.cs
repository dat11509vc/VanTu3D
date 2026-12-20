using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class WestRestEditor {
 public const string Dir="Assets/WestRest/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,GalleryCompletionEditor.Detail};
 public static string Root=>Environment.GetEnvironmentVariable("VT_WEST_REST");
 sealed class Piece {public Vector3[] v,n; public Vector2[] uv; public int[] ids;}
 static Dictionary<string,Piece> Read(string name){
  using var file=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules",name)));var result=new Dictionary<string,Piece>();
  int groups=file.ReadInt32();
  for(int g=0;g<groups;g++){var key=Encoding.UTF8.GetString(file.ReadBytes(file.ReadInt32()));int count=file.ReadInt32(),ni=file.ReadInt32();var mesh=new Piece{v=new Vector3[count],n=new Vector3[count],uv=new Vector2[count],ids=new int[ni]};
   for(int i=0;i<count;i++){var x=file.ReadSingle();var y=file.ReadSingle();var z=file.ReadSingle();mesh.v[i]=new(x,z,y-148);var a=file.ReadSingle();var b=file.ReadSingle();var c=file.ReadSingle();mesh.n[i]=new(a,c,b);mesh.uv[i]=new(file.ReadSingle(),file.ReadSingle());}
   for(int i=0;i<ni;i+=3){mesh.ids[i]=file.ReadInt32();mesh.ids[i+2]=file.ReadInt32();mesh.ids[i+1]=file.ReadInt32();}result.Add(key,mesh);
  }if(file.BaseStream.Position!=file.BaseStream.Length)throw new IOException(name);return result;
 }
 static MeshRenderer Place(Transform parent,string label,Dictionary<string,Piece> pieces,string[] keys,Material[] materials,Vector3 origin){
  if(materials.Any(m=>!m))throw new Exception("missing material: "+label);
  var m=new Mesh{name=label,indexFormat=IndexFormat.UInt32};var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var sub=new List<int[]>();var offsets=new List<int>();
  foreach(var k in keys){var part=pieces[k];int start=vertices.Count;vertices.AddRange(part.v.Select(v=>v-origin));normals.AddRange(part.n);uv.AddRange(part.uv);if(part.ids.Any(i=>i<0||i>=part.v.Length))throw new Exception("section indices "+k);sub.Add(part.ids);offsets.Add(start);}
  if(keys.All(k=>pieces[k].v.Length<=65535))m.indexFormat=IndexFormat.UInt16;
  m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uv);m.subMeshCount=sub.Count;for(int i=0;i<sub.Count;i++)m.SetTriangles(sub[i],i,false,offsets[i]);
  for(int i=0;i<sub.Count;i++)if(!m.GetTriangles(i,true).SequenceEqual(sub[i].Select(index=>index+offsets[i])))throw new Exception("base vertex round trip "+label);m.RecalculateBounds();m.RecalculateTangents();
  if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(label+" invalid tangents");m.UploadMeshData(true);
  var path=Dir+label+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);m=old;}else AssetDatabase.CreateAsset(m,path);
  var o=new GameObject(label);o.transform.SetParent(parent,false);o.transform.position=origin;o.AddComponent<MeshFilter>().sharedMesh=m;
  var renderer=o.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;return renderer;
 }
 static Material Mat(string path)=>AssetDatabase.LoadAssetAtPath<Material>(path);
 static Material Wood(string key)=>Mat("Assets/R36/"+key+".mat");
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(EastRestEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException("copy v37");var scene=EditorSceneManager.OpenScene(Main);
  var east=GameObject.Find("MP1 | east rest pavilion").transform;var root=new GameObject("MP1 | west rest bell terrace").transform;
  var pivot=new Vector3(-61,0,-2);root.position=pivot;
  MeshRenderer Shared(string name){
   var src=east.Find(name);if(!src)throw new Exception(name);var o=new GameObject("West "+name);o.transform.SetParent(root,false);
   o.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
   var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterials=src.GetComponent<MeshRenderer>().sharedMaterials;return mr;
  }
  var near=new[]{Shared("REST timber bays"),Shared("REST ceramic and liner"),Shared("REST brick and border")};
  var far=new[]{"Clay","Granite","Timber"}.Select(k=>GameObject.Find("REST_W__"+k).GetComponent<MeshRenderer>()).ToArray();
  var lod=root.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.125f,near),new LOD(0,far)});lod.localReferencePoint=new(0,2.5f,0);lod.size=14;
  var craft=Read("exterior.meshbin");var pavers=Mat("Assets/WestBays/W1 fired floor.mat");
  MeshRenderer Group(string label,string prefix,params string[] mats)=>Place(root,label,craft,mats.Select(k=>prefix+"__"+k).ToArray(),mats.Select(k=>k=="Pavers"?pavers:Wood(k)).ToArray(),pivot);
  Group("West twin resting seats","BellSeat","Honey","Timber","Redwood","Ashlar");
  Group("West framed wind back","BellScreen","Honey","Redwood","Timber");
  var path=Group("West stepped entry and bell terrace","BellWalk","Ashlar","Pavers");path.gameObject.layer=10;path.gameObject.AddComponent<MeshCollider>().sharedMesh=path.GetComponent<MeshFilter>().sharedMesh;
  var app=UnityEngine.Object.FindAnyObjectByType<VanTu.UX00R02B.UXApp>();var oldCam=app.view.GetComponent<RestPavilionCamera>();var volumes=new List<Bounds>();
  foreach(var b in oldCam.volumes){
   // Exclude the two E-specific bench boxes and the courtyard tree. The entire roof and six post axes are congruent.
   if(Mathf.Abs(b.center.x-65.77f)<.001f||Mathf.Abs(b.center.x-66.055f)<.001f||Mathf.Abs(b.center.x-53.9f)<.001f)continue;
   volumes.Add(new Bounds(b.center+Vector3.left*122,b.size));
  }
  if(volumes.Count!=oldCam.volumes.Length-3)throw new Exception("shared roof volume set");
  void Contact(string name,Bounds b){var o=new GameObject(name);o.layer=10;o.transform.SetParent(root);o.transform.position=b.center;o.AddComponent<BoxCollider>().size=b.size;volumes.Add(b);}
  foreach(float x in new[]{-63.5f,-58.5f}){
   Contact("West resting seat",new Bounds(new(x,.673f,.704f),new(4.14f,.446f,.648f)));
   Contact("West crest and back",new Bounds(new(x,1.16f,1f),new(3.94f,.62f,.165f)));
  }
  Contact("West panel back",new Bounds(new(-58.5f,1.835f,1.095f),new(4.54f,.85f,.154f)));
  volumes.Add(new Bounds(new(-58.5f,2.5475f,1.095f),new(4.82f,.095f,.153f)));
  foreach(float x in new[]{-60.77f,-58.5f,-56.23f})volumes.Add(new Bounds(new(x,1.555f,1.095f),new(.142f,1.99f,.154f)));
  var posts=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.enabled&&b.name.StartsWith("contact REST_W post")).ToArray();if(posts.Length!=6)throw new Exception("west post count");
  var sharedFoot=east.GetComponentsInChildren<MeshCollider>().First(c=>c.name=="REST turned post").sharedMesh;
  foreach(var post in posts){var c=post.bounds.center;post.enabled=false;var foot=new GameObject("West turned post");foot.layer=10;foot.transform.SetParent(root);foot.transform.position=new(c.x,0,c.z);foot.AddComponent<MeshCollider>().sharedMesh=sharedFoot;}
  void Low(float x,float y,float w,float d,float top)=>volumes.Add(new Bounds(new(x,top*.5f,y-148),new(w,top,d)));
  for(int n=0;n<6;n++)Low(-64.6f+n,140.10f,1,1.90f,(n+1)*.075f);
  Low(-58.15f,140.575f,1.9f,2.85f,.45f);
  for(int n=0;n<3;n++)Low(-54f-n*.40f,145.4f,.40f,2.1f,(n+1)*.15f);
  var camera=app.view.gameObject.AddComponent<RestPavilionCamera>();camera.app=app;camera.volumes=volumes.ToArray();
  var view=app.view.gameObject.AddComponent<WestBellView>();view.app=app;view.pavilion=camera;view.bronze=GameObject.Find("BellSkin__Cast").GetComponent<MeshRenderer>();
  EditorSceneManager.SaveScene(scene);EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=38;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_WestRest_v38_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
