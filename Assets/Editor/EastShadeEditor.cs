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
public static class EastShadeEditor {
 public const string Dir="Assets/EastShadeStudy/",Main="Assets/EastShadeStudy/MP1Visit.unity", Module="MP1 | east shade garden";
 public static string Root=>Environment.GetEnvironmentVariable("VT_EAST_SHADE");
 [Serializable] public class Box {public float x,X,y,Y,z,Z;}
 [Serializable] public class Shell {public Box[] contacts;}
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
  var sc=EditorSceneManager.OpenScene(GableApproachEditor.Product);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);
  sc=EditorSceneManager.OpenScene(Main);

  var root=new GameObject(Module);
  var pack=Read("exterior.meshbin");
  foreach(string key in pack.Keys.Select(k=>k.Split(new[]{"__"},StringSplitOptions.None)[0]).Distinct().ToArray()){
   var keys=pack.Keys.Where(k=>k.StartsWith(key+"__")).OrderBy(k=>k).ToArray();
   Material Find(string id)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/"+(id switch{
    "Brick"=>"AncestorStudy/Court brick","Stone"=>"R36/Ashlar","Wood"=>"CourtyardSky/Core Wood in daylight","Earth"=>"ApproachGrove/Soil","Leaf"=>"ArrivalMP1/Leaf",_=>throw new Exception(id)})+".mat");
   var mr=Place(root.transform,"Garden "+key,pack,keys,keys.Select(k=>Find(k.Substring(key.Length+2))).ToArray(),new Vector3(46,0,102-148));
   if(key!="Planting"){mr.gameObject.layer=10;mr.gameObject.AddComponent<MeshCollider>().sharedMesh=mr.GetComponent<MeshFilter>().sharedMesh;}
  }
  var grove=GameObject.Find("MP1 | processional grove");
  foreach(var (i,x,y,variant,yaw,scale) in new[]{(1,48.10f,102.24f,1,22f,.89f),(2,44.1f,105.4f,3,153f,.73f)}){
   var original=grove.GetComponentsInChildren<LODGroup>().First(g=>g.GetLODs()[0].renderers.Any(q=>q.name.StartsWith("Grove_"+variant+"_0_")));
   var t=UnityEngine.Object.Instantiate(original.gameObject,root.transform);t.name="Garden canopy "+i;t.transform.position=new(x,0,y-148);t.transform.rotation=Quaternion.Euler(0,-yaw,0);t.transform.localScale=Vector3.one*scale;t.layer=10;
   if(!t.GetComponent<Collider>()){var trunk=t.AddComponent<CapsuleCollider>();trunk.radius=.24f;trunk.height=3;trunk.center=new(0,1.5f,0);}
  }
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
 }
 public static void Export(){
  var target=NamedBuildTarget.Android;
  if(PlayerSettings.GetApplicationIdentifier(target)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android settings");
  var scenes=GableApproachEditor.Scenes.Select(path=>path==GableApproachEditor.Product?Main:path).ToArray();
  var folder=Environment.GetEnvironmentVariable("VT_GARDEN_GRADLE");
  if(string.IsNullOrEmpty(folder)||Directory.Exists(folder))throw new IOException("Fresh Gradle export required");
  int version=PlayerSettings.Android.bundleVersionCode;bool old=EditorUserBuildSettings.exportAsGoogleAndroidProject;
  try{
   EditorUserBuildSettings.exportAsGoogleAndroidProject=true;PlayerSettings.Android.bundleVersionCode=46;AssetDatabase.SaveAssets();
   var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.Android,scenes=scenes,locationPathName=folder,options=BuildOptions.Development});
   File.WriteAllText(Path.Combine(Root,"Reports/export.txt"),rep.summary.result+" errors="+rep.summary.totalErrors+" warnings="+rep.summary.totalWarnings+"\n"+string.Join("\n",scenes));
   if(rep.summary.result!=BuildResult.Succeeded)throw new Exception("Gradle export failed");
  }finally{EditorUserBuildSettings.exportAsGoogleAndroidProject=old;PlayerSettings.Android.bundleVersionCode=version;AssetDatabase.SaveAssets();}
 }
}
