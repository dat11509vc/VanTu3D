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
public static class NorthCourtEditor {
 public const string Dir="Assets/NorthCourt/",Main="Assets/NorthCourt/MP1Visit.unity", Module=NorthwestEditor.Module;
 public static string Root=>Environment.GetEnvironmentVariable("VT_NORTH_COURT");
 public static readonly string[] Scenes=VisitorServiceEditor.Scenes.Select(p=>p==VisitorServiceEditor.Main?Main:p).ToArray();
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
  var sc=EditorSceneManager.OpenScene(VisitorServiceEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);
  sc=EditorSceneManager.OpenScene(Main);
  var archive=EditorSceneManager.OpenScene(NorthwestEditor.Main,OpenSceneMode.Additive);
  var module=archive.GetRootGameObjects().Single(o=>o.name==Module);
  SceneManager.MoveGameObjectToScene(module,sc);
  EditorSceneManager.CloseScene(archive,true);
  var renderers=module.GetComponentsInChildren<MeshRenderer>();
  if(renderers.Length!=8 || renderers.Any(o=>!o.sharedMaterial || o.GetComponent<MeshCollider>().sharedMesh!=o.GetComponent<MeshFilter>().sharedMesh))throw new Exception("NW1 dependencies");
  var pieces=Read("exterior.meshbin");
  var pivot=new Vector3(-63,0,50);
  var detail=new GameObject("NW1 | doorway and garden framing");detail.transform.SetParent(module.transform,false);detail.transform.position=pivot;
  Material Finish(string key)=> key=="Bronze"?AssetDatabase.LoadAssetAtPath<Material>("Assets/R36/Bronze.mat"):renderers.Single(rr=>rr.name=="NW1 "+key).sharedMaterial;
  MeshRenderer Part(string name,string zone,params string[] keys)=>Place(detail.transform,name,pieces,keys.Select(k=>zone+"__"+k).ToArray(),keys.Select(Finish).ToArray(),pivot);
  var door=Part("NW1 framed service entrance","NWPortal","Bronze","Stone","Wood","Frame");
  door.gameObject.layer=10;door.gameObject.AddComponent<MeshCollider>().sharedMesh=door.GetComponent<MeshFilter>().sharedMesh;
  var garden=Part("NW1 garden soffit","NWScreen","Frame","Wood");
  var lod=detail.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.085f,new[]{door,garden})});lod.localReferencePoint=new Vector3(0,2.5f,0);lod.size=24;
  var app=UnityEngine.Object.FindAnyObjectByType<VanTu.UX00R02B.UXApp>();
  var guard=app.view.gameObject.AddComponent<RestPavilionCamera>();guard.app=app;
  var bounds=new List<Bounds>();
  void B(float x,float X,float y,float Y,float lo,float hi)=>bounds.Add(new Bounds(new((x+X)/2,(lo+hi)/2,(y+Y)/2-148),new(X-x,hi-lo,Y-y)));
  B(-73.82f,-53.45f,191.70f,204.30f,.45f,4.46f);B(-51.85f,-51.45f,191.95f,204.05f,.45f,3.60f);
  B(-73.92f,-73.50f,196.50f,199.50f,3.14f,3.46f);
  B(-77,-75,197,199,0,.45f);for(int i=0;i<8;i++)B(-77,-75,190.6f+.8f*i,191.4f+.8f*i,0,.012f+.438f*(i+1)/8);
  B(-75,-51,191,205,0,.45f);B(-76,-50,190,206,3.85f,7);
  guard.volumes=bounds.ToArray();
  EditorSceneManager.SaveScene(sc);EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=40;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_NorthCourt_v40_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }finally{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();}
 }
}
