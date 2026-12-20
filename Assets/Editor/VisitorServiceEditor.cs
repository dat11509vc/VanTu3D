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
public static class VisitorServiceEditor {
 public const string Dir="Assets/VisitorService/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,GalleryCompletionEditor.Detail};
 public static string Root=>Environment.GetEnvironmentVariable("VT_VISITOR_SERVICE");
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
 [Serializable]public class ContactSpec{public string tag;public float x,X,y,Y,z,Z;}
 [Serializable]public class Layout{public ContactSpec[] contacts;}
 public static void Prepare(){
  var before=EditorSceneManager.OpenScene(WestRestEditor.Main);if(!EditorSceneManager.SaveScene(before,Main,true))throw new IOException("copy v38");var scene=EditorSceneManager.OpenScene(Main);
  var root=new GameObject("MP1 | eastern visitor service").transform;var pivot=new Vector3(63,0,-122);root.position=pivot;
  var craft=Read("exterior.meshbin");var tile=Mat("Assets/WestBays/W1 fired floor.mat");
  MeshRenderer Part(string label,string prefix,params string[] materials)=>Place(root,label,craft,materials.Select(k=>prefix+"__"+k).ToArray(),materials.Select(k=>k=="Pavers"?tile:Wood(k)).ToArray(),pivot);
  Part("Service brick platform","VSFloor","Ashlar","Pavers");Part("Rendered service walls and doors","VSHouse","Ashlar","Bronze","Deepwood","Honey","Lime","Redwood","Timber");
  var porch=Part("West visitor verandah","VSPorch","Ashlar","Honey","Redwood","Timber");var far=Part("West verandah distance frame","VSFar","Timber");
  Part("Offset lobby screen","VSScreen","Ashlar","Honey","Redwood","Timber");
  var path=Part("Guest and service approaches","VSPaths","Ashlar","Pavers");path.gameObject.layer=10;path.gameObject.AddComponent<MeshCollider>().sharedMesh=path.GetComponent<MeshFilter>().sharedMesh;
  var original=GameObject.Find("WELCOME__Clay");var roof=new GameObject("Visitor service shared roof");roof.transform.SetParent(root);
  roof.transform.position=original.transform.position+Vector3.right*126;roof.transform.rotation=original.transform.rotation;roof.transform.localScale=original.transform.lossyScale;
  roof.AddComponent<MeshFilter>().sharedMesh=original.GetComponent<MeshFilter>().sharedMesh;var rr=roof.AddComponent<MeshRenderer>();rr.sharedMaterials=original.GetComponent<MeshRenderer>().sharedMaterials;
  if((rr.bounds.center-new Vector3(63,5.045f,-122)).magnitude>.03f||Mathf.Abs(rr.bounds.max.y-6.5f)>.001f)throw new Exception("roof bounds "+rr.bounds);
  var lod=root.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.105f,new[]{porch}),new LOD(0,new[]{far})});lod.localReferencePoint=new(0,3,0);lod.size=24;
  var volumes=new List<Bounds>();
  foreach(var spec in JsonUtility.FromJson<Layout>(File.ReadAllText(Path.Combine(Root,"Reports/layout.json"))).contacts){
   var size=new Vector3(spec.X-spec.x,spec.Z-spec.z,spec.Y-spec.y);var center=new Vector3((spec.x+spec.X)/2,(spec.z+spec.Z)/2,(spec.y+spec.Y)/2-148);
   var obj=new GameObject("VS | "+spec.tag);obj.layer=10;obj.transform.SetParent(root);obj.transform.position=center;obj.AddComponent<BoxCollider>().size=size;volumes.Add(new Bounds(center,size));
  }
  // Timber headers and ventilated openings constrain a camera boom even above head height.
  void CameraBox(float x,float X,float y,float Y,float z,float Z)=>volumes.Add(new Bounds(new((x+X)/2,(z+Z)/2,(y+Y)/2-148),new(X-x,Z-z,Y-y)));
  CameraBox(56.53f,56.99f,25.36f,29.26f,3.06f,3.20f);
  foreach(var (a,b) in new[]{(58.1f,60.05f),(63.4f,65.85f),(68.7f,71.15f)}){
   CameraBox(a-.10f,b+.10f,20.80f,21.22f,2.075f,3.06f);CameraBox(a-.10f,b+.10f,30.79f,31.21f,2.075f,3.06f);
  }
  CameraBox(72.79f,73.19f,26.76f,29.34f,2.10f,3.13f);
  CameraBox(72.26f,73.13f,22.37f,24.87f,3.03f,3.18f);
  CameraBox(74,77,22.60f,24.60f,0,.45f);
  for(int j=0;j<6;j++)CameraBox(75.10f,77,24.60f+j,25.60f+j,0,.45f-j*.075f);
  // Bound the hip from the outside in. Clear eye-level space stays open under the veranda.
  float[] heights={3.37f,3.65f,3.96f,4.31f,4.62f,5.01f,5.43f};
  for(int i=0;i<7;i++){
   float x0=51+i,x1=75-i,z0=19+i-148,z1=33-i-148,h=heights[i];
   void Band(float x,float z,float w,float d)=>volumes.Add(new Bounds(new(x,(h+6.5f)/2,z),new(w,6.5f-h,d)));
   Band(63,z0+.5f,x1-x0,1);Band(63,z1-.5f,x1-x0,1);if(z1-z0>2){Band(x0+.5f,-122,1,z1-z0-2);Band(x1-.5f,-122,1,z1-z0-2);}
  }
  volumes.Add(new Bounds(new(53.02f,3.52f,26-148),new(.45f,.40f,10.4f)));
  var app=UnityEngine.Object.FindAnyObjectByType<VanTu.UX00R02B.UXApp>();var guard=app.view.gameObject.AddComponent<RestPavilionCamera>();guard.app=app;guard.volumes=volumes.ToArray();
  EditorSceneManager.SaveScene(scene);EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=39;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_VisitorService_v39_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
