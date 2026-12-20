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
public static class EastWorksEditor {
 public const string Dir="Assets/EastWorks/",Main="Assets/EastWorks/MP1Visit.unity", Module="MP1 | east works porch";
 public static string Root=>Environment.GetEnvironmentVariable("VT_EAST_WORKS");
 public static readonly string[] Scenes=QuietCourtEditor.Scenes.Select(s=>s==QuietCourtEditor.Main?Main:s).ToArray();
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
  var sc=EditorSceneManager.OpenScene(QuietCourtEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);
  sc=EditorSceneManager.OpenScene(Main);

  var root=new GameObject(Module);var pivot=new Vector3(65,0,52);root.transform.position=pivot;
  string PathFor(string key)=>key switch{"Roof"=>"R36/Roof field","Soffit"=>"RoofCourses/Lining","Lime"=>"AncestorStudy/Limewash","Timber"=>"R36/Timber","Dark"=>"R36/Deepwood","Stone"=>"R36/Ashlar","Bronze"=>"R36/Bronze","Brick"=>"AncestorStudy/Court brick","Pavers"=>"WestBays/W1 fired floor",_=>throw new Exception(key)};
  var pack=Read("exterior.meshbin");
  MeshRenderer Part(string name,params string[] keys)=>Place(root.transform,name,pack,keys,keys.Select(k=>AssetDatabase.LoadAssetAtPath<Material>("Assets/"+PathFor(k.Split(new[]{"__"},StringSplitOptions.None)[1])+".mat")).ToArray(),pivot);
  Part("Service roof and lining","Works__Roof","Works__Soffit");
  Part("Perforated brickwork and walls","Works__Brick","Works__Lime","Works__Stone");
  Part("East working bay and transom","Works__Bronze","Works__Dark","Works__Timber");
  Part("Warehouse threshold and brick porch","WorksFloor__Stone","WorksFloor__Pavers");
  var ramp=Part("East loading ramp and turning square","Approach__Pavers","Approach__Stone");
  ramp.gameObject.layer=10;ramp.gameObject.AddComponent<MeshCollider>().sharedMesh=ramp.GetComponent<MeshFilter>().sharedMesh;
  var volumes=new List<Bounds>();
  void B(string name,float x,float X,float y,float Y,float z,float Z,bool solid=true){
   var bb=new Bounds(new((x+X)/2,(z+Z)/2,(y+Y)/2-148),new(X-x,Z-z,Y-y));volumes.Add(bb);
   if(!solid)return;
   var o=new GameObject(name);o.layer=10;o.transform.SetParent(root.transform,false);o.transform.position=bb.center;o.AddComponent<BoxCollider>().size=bb.size;
  }
  B("UT1 platform",55,75,194,206,0,.45f);
  B("UT1 west and side walls",55.93f,71.90f,194.65f,205.35f,.45f,3.05f);
  B("upper closed core",55.93f,71.90f,194.65f,205.35f,3.05f,5.50f,false);
  B("UT1 closed doors",71.77f,72.064f,198.42f,201.58f,.45f,3.39f);
  foreach(float y in new[]{195.04f,198.05f,201.95f,204.96f}){
   B("UT1 post foot",74.04f,74.45f,y-.205f,y+.205f,.45f,.67f);
   B("UT1 porch post",74.13f,74.36f,y-.115f,y+.115f,.67f,3.96f);
  }
  B("beam",74.09f,74.40f,194.75f,205.25f,3.20f,4.9f,false);
  B("turn",75,77.44f,199,201,-.02f,.45f,false);
  for(int i=0;i<8;i++)B("ramp",75.24f,77.44f,191.8f+.9f*i,192.7f+.9f*i,-.025f,.004f+.446f*(i+1)/8,false);
  foreach(var v in JsonUtility.FromJson<Shell>(File.ReadAllText(Path.Combine(Root,"Reports/roof.json"))).contacts)B("hip",v.x,v.X,v.y,v.Y,v.z,v.Z,false);
  var app=UnityEngine.Object.FindAnyObjectByType<VanTu.UX00R02B.UXApp>();
  var guard=app.view.gameObject.AddComponent<RestPavilionCamera>();guard.app=app;guard.volumes=volumes.ToArray();
  EditorSceneManager.SaveScene(sc);EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }

 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=42;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_EastWorks_v42_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }finally{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();}
 }
}
