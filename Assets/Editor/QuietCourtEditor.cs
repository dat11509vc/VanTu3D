using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine.Rendering;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class QuietCourtEditor {
 public const string Dir="Assets/QuietCourt/",Main="Assets/QuietCourt/MP1Visit.unity", Module="MP1 | rear court HC2";
 public static string Root=>Environment.GetEnvironmentVariable("VT_QUIET_COURT");
 public static readonly string[] Scenes=NorthCourtEditor.Scenes.Select(p=>p==NorthCourtEditor.Main?Main:p).ToArray();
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
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(NorthCourtEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);
  sc=EditorSceneManager.OpenScene(Main);
  var root=new GameObject(Module);var pivot=new Vector3(0,0,59);root.transform.position=pivot;
  Material Mat(string key){
   var path=key switch{"Stone"=>"R36/Ashlar","Timber"=>"R36/Honey","Dark"=>"R36/Timber","Brick"=>"WestBays/W1 fired floor","Leaf"=>"ArrivalMP1/Leaf","Soil"=>"ApproachGrove/Soil",_=>throw new Exception(key)};
   return AssetDatabase.LoadAssetAtPath<Material>("Assets/"+path+".mat");
  }
  var land=Read("land.meshbin");var frames=Read("exterior.meshbin");
  MeshRenderer Part(string name,Dictionary<string,Piece> pack,params string[] ids)=>Place(root.transform,name,pack,ids,ids.Select(k=>Mat(k.Split(new[]{"__"},StringSplitOptions.None)[1])).ToArray(),pivot);
  var paving=Part("HC2 brick court and earth beds",land,"Court__Brick","Beds__Soil","Border__Stone");
  var bench=Part("HC2 timber seats on stone",frames,"Bench__Stone","Bench__Dark","Bench__Timber");
  var leaves=Part("HC2 planted foliage",land,"Plant__Leaf");
  foreach(var piece in new[]{paving,bench}){piece.gameObject.layer=10;piece.gameObject.AddComponent<MeshCollider>().sharedMesh=piece.GetComponent<MeshFilter>().sharedMesh;}
  var lod=leaves.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.085f,new Renderer[]{leaves})});lod.RecalculateBounds();
  var volumes=new List<Bounds>();
  foreach(var (x,variant,yaw,scale) in new[]{(-22f,1,42,.98f),(22f,3,215,1.04f)}){
   var model=sc.GetRootGameObjects().SelectMany(q=>q.GetComponentsInChildren<MeshFilter>(true)).First(q=>q.name==$"Grove_{variant}_0_Bark").transform.parent;
   var tree=UnityEngine.Object.Instantiate(model.gameObject,root.transform);tree.name="HC2 garden tree "+variant;tree.transform.position=new(x,.042f,57.3f);
   tree.transform.rotation=Quaternion.Euler(0,-yaw,0);tree.transform.localScale=Vector3.one*scale;tree.layer=10;
   var c=tree.GetComponent<CapsuleCollider>();if(!c)c=tree.AddComponent<CapsuleCollider>();c.radius=.24f;c.height=3;c.center=new(0,1.5f,0);
   volumes.Add(new Bounds(tree.transform.position+Vector3.up*1.55f,new(.48f,3.1f,.48f)));
  }
  foreach(float x in new[]{-9.5f,9.5f})foreach(float dx in new[]{-1.39f,1.39f}){
   volumes.Add(new Bounds(new(x+dx,.24f,60.02f),new(2.64f,.47f,.60f)));
   volumes.Add(new Bounds(new(x+dx,.65f,59.78f),new(2.64f,.47f,.21f)));
  }
  var app=UnityEngine.Object.FindAnyObjectByType<VanTu.UX00R02B.UXApp>();
  var guard=app.view.gameObject.AddComponent<RestPavilionCamera>();guard.app=app;guard.volumes=volumes.ToArray();
  EditorSceneManager.SaveScene(sc);EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=41;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_QuietCourt_v41_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }finally{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();}
 }
}
