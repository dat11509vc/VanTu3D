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
public static class GalleryCompletionEditor {
 public const string Dir="Assets/GalleryCompletion/",Main=Dir+"MP1Visit.unity",Detail=Dir+"W1Frame.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,Detail};
 public static string Root=>Environment.GetEnvironmentVariable("VT_GALLERY");
 sealed class Piece {public Vector3[] v,n; public Vector2[] uv; public int[] ids;}
 static Dictionary<string,Piece> Read(string name){
  using var file=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules",name)));var result=new Dictionary<string,Piece>();
  int groups=file.ReadInt32();
  for(int g=0;g<groups;g++){var key=Encoding.UTF8.GetString(file.ReadBytes(file.ReadInt32()));int count=file.ReadInt32(),ni=file.ReadInt32();var mesh=new Piece{v=new Vector3[count],n=new Vector3[count],uv=new Vector2[count],ids=new int[ni]};
   for(int i=0;i<count;i++){var x=file.ReadSingle();var y=file.ReadSingle();var z=file.ReadSingle();mesh.v[i]=new(x,z,y-148);var a=file.ReadSingle();var b=file.ReadSingle();var c=file.ReadSingle();mesh.n[i]=new(a,c,b);mesh.uv[i]=new(file.ReadSingle(),file.ReadSingle());}
   for(int i=0;i<ni;i+=3){mesh.ids[i]=file.ReadInt32();mesh.ids[i+2]=file.ReadInt32();mesh.ids[i+1]=file.ReadInt32();}result.Add(key,mesh);
  }if(file.BaseStream.Position!=file.BaseStream.Length)throw new IOException(name);return result;
 }
 static void Replace(Transform root,string target,string label,Dictionary<string,Piece> pieces,string[] keys,string[] finishes){
  var filter=root.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name==target);
  var materials=finishes.Select(k=>root.GetComponentsInChildren<MeshRenderer>(true).Single(m=>m.name==k).sharedMaterial).ToArray();
  var m=new Mesh{name=label,indexFormat=IndexFormat.UInt32};var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var sub=new List<int[]>();var offsets=new List<int>();
  foreach(var k in keys){var part=pieces[k];int start=vertices.Count;vertices.AddRange(part.v);normals.AddRange(part.n);uv.AddRange(part.uv);if(part.ids.Any(i=>i<0||i>=part.v.Length))throw new Exception("section indices "+k);sub.Add(part.ids);offsets.Add(start);}
  if(keys.All(k=>pieces[k].v.Length<=65535))m.indexFormat=IndexFormat.UInt16;
  m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uv);m.subMeshCount=sub.Count;for(int i=0;i<sub.Count;i++)m.SetTriangles(sub[i],i,false,offsets[i]);
  for(int i=0;i<sub.Count;i++)if(!m.GetTriangles(i,true).SequenceEqual(sub[i].Select(index=>index+offsets[i])))throw new Exception("base vertex round trip "+label);m.RecalculateBounds();m.RecalculateTangents();
  if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(label+" invalid tangents");m.UploadMeshData(true);
  var path=Dir+label+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);m=old;}else AssetDatabase.CreateAsset(m,path);
  filter.sharedMesh=m;filter.GetComponent<MeshRenderer>().sharedMaterials=materials;filter.name=label;
 }
 public static void Prepare(){
  var close=EditorSceneManager.OpenScene(WestBaysEditor.Close);if(!EditorSceneManager.SaveScene(close,Detail,true))throw new Exception("gallery copy");
  close=EditorSceneManager.OpenScene(Detail);var kit=close.GetRootGameObjects().Single().transform;
  var surface=Read("surfaces.bin");Replace(kit,"Retained__Clay","Outer roof and soffit",surface,new[]{"Ceramic","Boards"},new[]{"Gallery__Ceramic","Gallery__Boards"});
  Replace(kit,"Retained__Granite","Outer floor and border",surface,new[]{"Ashlar","Pavers"},new[]{"Gallery__Ashlar","Gallery__Pavers"});
  var keys=new[]{"Ashlar","Honey","Redwood","Timber"};
  Replace(kit,"Retained__Timber","Outer frame",Read("exterior.meshbin"),keys.Select(k=>"GalleryFrame__"+k).ToArray(),keys.Select(k=>"WestCraft__"+k).ToArray());
  EditorSceneManager.SaveScene(close);
  var scene=EditorSceneManager.OpenScene(WestWelcomeEditor.Main);if(!EditorSceneManager.SaveScene(scene,Main,true))throw new IOException("main copy");
  scene=EditorSceneManager.OpenScene(Main);
  var contacts=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.enabled&&b.name.StartsWith("contact GALLERY_W column")).ToArray();
  if(contacts.Length!=14)throw new Exception("outer contacts "+contacts.Length);
  var shape=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/WestGalleryStudy/Garden column contact.asset");
  foreach(var box in contacts){var pos=box.bounds.center;box.enabled=false;var shoe=new GameObject("Outer gallery shoe");shoe.layer=box.gameObject.layer;shoe.transform.position=new Vector3(pos.x,0,pos.z);shoe.transform.SetParent(box.transform,true);shoe.AddComponent<MeshCollider>().sharedMesh=shape;}
  var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
  var volumes=clearance.gateEnvelopes.ToList();
  for(int y=108;y<=158;y+=5){
   foreach(float x in new[]{-50.5f,-45.5f})volumes.Add(new Bounds(new Vector3(x,1.76f,y-148),new Vector3(.392f,3.22f,.392f)));
   volumes.Add(new Bounds(new Vector3(-48,3.405f,y-148),new Vector3(5.78f,.27f,.28f)));
  }
  clearance.gateEnvelopes=volumes.ToArray();
  EditorSceneManager.SaveScene(scene);EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=35;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Gallery_v35_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
