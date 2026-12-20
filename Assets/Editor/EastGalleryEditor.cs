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
public static class EastGalleryEditor {
 public const string Dir="Assets/EastGallery/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,GalleryCompletionEditor.Detail};
 public static string Root=>Environment.GetEnvironmentVariable("VT_EAST_GALLERY");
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
  var scene=EditorSceneManager.OpenScene(GalleryCompletionEditor.Main);
  if(!EditorSceneManager.SaveScene(scene,Main,true))throw new IOException("copy v35");
  scene=EditorSceneManager.OpenScene(Main);
  var app=UnityEngine.Object.FindAnyObjectByType<VanTu.UX00R02B.UXApp>();
  if(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length!=0)throw new Exception("expected silent v35 scene");
  app.view.gameObject.AddComponent<AudioListener>();
  if(app.bell.position!=new Vector3(50,0,0))throw new Exception("interaction origin");
  var proxy=new[]{"Clay","Granite","Timber"}.Select(k=>GameObject.Find("GALLERY_E__"+k).GetComponent<MeshRenderer>()).ToArray();
  var root=new GameObject("MP1 | east gallery four bays").transform;root.position=new(48,0,0);
  var craft=Read("exterior.meshbin");var skin=Read("surfaces.bin");
  MeshRenderer Group(string label,string prefix,string[] finishes,Transform parent,Vector3 pivot)=>Place(parent,label,craft,finishes.Select(k=>prefix+"__"+k).ToArray(),finishes.Select(Wood).ToArray(),pivot);
  var frame=Group("East four timber frames","EastFrame",new[]{"Ashlar","Honey","Redwood","Timber"},root,root.position);
  var roof=Place(root,"East ceramic and soffit",skin,new[]{"Ceramic","Boards"},new[]{Mat("Assets/RoofCourses/Ceramic.mat"),Mat("Assets/RoofCourses/Lining.mat")},root.position);
  var floor=Place(root,"East fired floor",skin,new[]{"Pavers","Ashlar"},new[]{Mat("Assets/WestBays/W1 fired floor.mat"),Wood("Ashlar")},root.position);
  var lod=root.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.22f,new[]{frame,roof,floor}),new LOD(0,proxy)});lod.localReferencePoint=new(0,2.50f,0);lod.size=20f;
  var bench=Group("East courtyard seat","EastSeat",new[]{"Ashlar","Honey","Timber"},root,new(50.27f,.15f,-7.35f));
  // The actor still taps a child collider of UXApp.bell. Only the old toy meshes are replaced.
  foreach(var old in app.bell.GetComponentsInChildren<MeshRenderer>()){old.enabled=false;var c=old.GetComponent<Collider>();if(!c)throw new Exception(old.name);c.enabled=false;}
  var joint=new GameObject("East hanging bell").transform;joint.SetParent(app.bell,false);
  var shell=Group("East visitor bronze","EastBell",new[]{"Bronze","Brass","Timber"},joint,new(49.84f,0,0));
  var tongue=Group("East striking tongue","EastClapper",new[]{"Timber"},joint,new(49.84f,2.50f,0));
  shell.gameObject.AddComponent<MeshCollider>().sharedMesh=shell.GetComponent<MeshFilter>().sharedMesh;
  var swing=joint.gameObject.AddComponent<GalleryBellTongue>();swing.app=app;swing.tongue=tongue.transform;
  const string soundPath=Dir+"Visitor bell.wav";
  File.Copy(Path.Combine(Root,"Modules/visitor-bell.wav"),soundPath,true);AssetDatabase.ImportAsset(soundPath);
  var importer=(AudioImporter)AssetImporter.GetAtPath(soundPath);var sample=importer.defaultSampleSettings;sample.loadType=AudioClipLoadType.DecompressOnLoad;sample.compressionFormat=AudioCompressionFormat.Vorbis;sample.quality=.70f;importer.defaultSampleSettings=sample;importer.forceToMono=true;importer.SaveAndReimport();
  var sound=new GameObject("Voice of east bell");sound.transform.SetParent(joint);sound.transform.position=new(49.84f,2.12f,0);
  var voice=sound.AddComponent<AudioSource>();voice.playOnAwake=false;voice.loop=false;voice.spatialBlend=1;voice.volume=.48f;voice.dopplerLevel=0;voice.rolloffMode=AudioRolloffMode.Linear;voice.minDistance=1.8f;voice.maxDistance=19;voice.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(soundPath);swing.strike=voice;
  if(!voice.clip||voice.clip.channels!=1)throw new Exception("east bell audio");
  var volumes=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>().gateEnvelopes.ToList();
  void Box(string name,Vector3 pos,Vector3 size){
   var o=new GameObject(name);o.layer=10;o.transform.SetParent(root);o.transform.position=pos;o.AddComponent<BoxCollider>().size=size;volumes.Add(new Bounds(pos,size));
  }
  Box("East seat planks",new(50.27f,.37f,-7.35f),new(.57f,.438f,3.26f));
  Box("East back rail",new(50.56f,.819f,-7.35f),new(.145f,.458f,2.84f));
  var shoes=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/WestGalleryStudy/Garden column contact.asset");
  var prior=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.enabled&&b.name.StartsWith("contact GALLERY_E column")).ToArray();if(prior.Length!=10)throw new Exception("east feet "+prior.Length);
  foreach(var b in prior){var p=b.bounds.center;b.enabled=false;var o=new GameObject("East gallery shoe");o.layer=b.gameObject.layer;o.transform.SetParent(root);o.transform.position=new(p.x,0,p.z);o.AddComponent<MeshCollider>().sharedMesh=shoes;volumes.Add(new Bounds(new(p.x,1.76f,p.z),new(.392f,3.22f,.392f)));}
  for(int z=-10;z<=10;z+=5)volumes.Add(new Bounds(new(48,3.405f,z),new(5.78f,.27f,.28f)));
  volumes.Add(new Bounds(new(49.84f,2.24f,0),new(.74f,1.34f,.74f)));
  // On the E1 southern approach, the follower can extend into D2's closed rear wall.
  var deputy=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.enabled&&(b.name.StartsWith("contact D2-R1_Wall")||b.name.StartsWith("contact D2-R1_Column_")&&b.name.EndsWith("_3"))).ToArray();
  if(deputy.Length!=9)throw new Exception("D2 rear and flank envelopes "+deputy.Length);
  volumes.AddRange(deputy.Select(b=>b.bounds));
  UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>().gateEnvelopes=volumes.ToArray();
  EditorSceneManager.SaveScene(scene);EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=36;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_EastGallery_v36_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
