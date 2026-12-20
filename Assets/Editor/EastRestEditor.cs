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
public static class EastRestEditor {
 public const string Dir="Assets/EastRest/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,GalleryCompletionEditor.Detail};
 public static string Root=>Environment.GetEnvironmentVariable("VT_EAST_REST");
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
 static Mesh FootContact(){
  var vs=new List<Vector3>();var indices=new List<int>();const int n=24;
  foreach(var (radius,height) in new[]{(.30f,.45f),(.30f,.52f),(.273f,.56f),(.245f,.60f),(.226f,.665f),(.202f,.666f),(.215f,.81f),(.222f,1.42f),(.196f,2.58f),(.18f,2.85f)}){
   int start=vs.Count;
   for(int k=0;k<n;k++){float theta=k*2*Mathf.PI/n;vs.Add(new Vector3(radius*Mathf.Cos(theta),height,radius*Mathf.Sin(theta)));
    if(start>0){int a=start-n+k,b=start-n+(k+1)%n;indices.AddRange(new[]{a,a+n,b+n,a,b+n,b});}}
  }
  for(int k=1;k<n-1;k++){int top=vs.Count-n;indices.AddRange(new[]{0,k,k+1,top,top+k+1,top+k});}
  var m=new Mesh{name="REST turned post contact"};m.SetVertices(vs);m.SetTriangles(indices,0);m.RecalculateBounds();string path=Dir+m.name+".asset";
  var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);return old;}AssetDatabase.CreateAsset(m,path);return m;
 }
 public static void Prepare(){
  var scene=EditorSceneManager.OpenScene(EastGalleryEditor.Main);
  if(!EditorSceneManager.SaveScene(scene,Main,true))throw new IOException("copy v36");
  scene=EditorSceneManager.OpenScene(Main);
  var root=new GameObject("MP1 | east rest pavilion").transform;var pivot=new Vector3(61,0,-2);root.position=pivot;
  var craft=Read("exterior.meshbin");var skin=Read("surfaces.bin");
  var pavers=Mat("Assets/WestBays/W1 fired floor.mat");
  MeshRenderer Group(string label,string prefix,params string[] finishes)=>Place(root,label,craft,finishes.Select(k=>prefix+"__"+k).ToArray(),finishes.Select(k=>k=="Pavers"?pavers:Wood(k)).ToArray(),pivot);
  var frame=Group("REST timber bays","RestFrame","Ashlar","Honey","Redwood","Timber");
  var seat=Group("REST window seat","RestSeat","Ashlar","Honey","Redwood","Timber");
  var path=Group("REST causeway stair and paving","RestWalk","Ashlar","Pavers");path.gameObject.layer=10;
  path.gameObject.AddComponent<MeshCollider>().sharedMesh=path.GetComponent<MeshFilter>().sharedMesh;
  var shell=Place(root,"REST ceramic and liner",skin,new[]{"Ceramic","Boards"},new[]{Mat("Assets/RoofCourses/Ceramic.mat"),Mat("Assets/RoofCourses/Lining.mat")},pivot);
  var deck=Place(root,"REST brick and border",skin,new[]{"Pavers","Ashlar"},new[]{pavers,Wood("Ashlar")},pivot);
  var far=new[]{"Clay","Granite","Timber"}.Select(k=>GameObject.Find("REST_E__"+k).GetComponent<MeshRenderer>()).ToArray();
  var lod=root.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.125f,new[]{frame,shell,deck}),new LOD(0,far)});lod.localReferencePoint=new(0,2.50f,0);lod.size=14f;
  var volumes=new List<Bounds>();
  void Box(string name,Vector3 pos,Vector3 size){var o=new GameObject(name);o.layer=10;o.transform.SetParent(root);o.transform.position=pos;o.AddComponent<BoxCollider>().size=size;volumes.Add(new Bounds(pos,size));}
  Box("REST seating contact",new(65.77f,.676f,-2),new(.626f,.452f,5.14f));
  Box("REST timber back",new(66.055f,1.524f,-2),new(.15f,1.99f,5.72f));
  var posts=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.enabled&&b.name.StartsWith("contact REST_E post")).ToArray();
  if(posts.Length!=6)throw new Exception("six original shafts");var profile=FootContact();foreach(var post in posts){
    var loc=post.bounds.center;post.enabled=false;volumes.Add(new Bounds(new(loc.x,1.65f,loc.z),new(.444f,2.4f,.444f)));
    var shoe=new GameObject("REST turned post");shoe.transform.SetParent(root);shoe.transform.position=new(loc.x,0,loc.z);shoe.layer=10;
    shoe.AddComponent<MeshCollider>().sharedMesh=profile;
  }
  var leaves=Mat(Dir+"Groundcover.mat");if(!leaves){leaves=new Material(Shader.Find("Universal Render Pipeline/Lit"));leaves.SetColor("_BaseColor",new Color(.112f,.196f,.068f).gamma);leaves.SetFloat("_Smoothness",.18f);AssetDatabase.CreateAsset(leaves,Dir+"Groundcover.mat");}
  var soil=Mat("Assets/ApproachGrove/Soil.mat");Place(root,"REST pocket planting",craft,new[]{"RestGarden__Leaves","RestGarden__Soil"},new[]{leaves,soil},pivot);
  var grove=GameObject.Find("MP1 | processional grove");var exemplar=grove.transform.Find("Canopy 3");if(!exemplar||!exemplar.GetComponentInChildren<MeshFilter>().sharedMesh.name.StartsWith("Grove_1_"))throw new Exception("tree source");
  var tree=UnityEngine.Object.Instantiate(exemplar.gameObject,root);tree.name="REST pocket tree";tree.transform.position=new(53.9f,.008f,139.4f-148);tree.transform.rotation=Quaternion.identity;tree.transform.localScale=Vector3.one*.46f;
  var trunk=tree.AddComponent<CapsuleCollider>();trunk.radius=.27f;trunk.height=4f;trunk.center=new(0,2,0);tree.layer=10;volumes.Add(new Bounds(new(53.9f,1f,-8.6f),new(.30f,2f,.30f)));
  // Protect the raised deck and both longitudinal members in shallow or downward orbits.
  volumes.Add(new Bounds(new(61,.225f,-2),new(12,.45f,8)));
  foreach(float z in new[]{-5f,1f}){
   volumes.Add(new Bounds(new(61,3.06f,z),new(10,.18f,.224f)));
   foreach(float x in new[]{56f,61f,66f}){
    // The outer frames have a knee on the side facing the middle bay.
    float from=x==56?x+.09f:x-.84f,to=x==66?x-.09f:x+.84f;
    volumes.Add(new Bounds(new((from+to)/2,2.76f,z),new(to-from,.42f,.205f)));
   }
  }
  // Bands follow the hipped underside. A camera inside may look through its open sides.
  float[] lo={2.74f,3.03f,3.38f,3.73f,4.12f};
  for(int i=0;i<5;i++){float x0=54+i,x1=68-i,z0=141+i-148,z1=151-i-148,h=lo[i];
   void Band(float x,float z,float w,float d)=>volumes.Add(new Bounds(new(x,(h+5)/2,z),new(w,5-h,d)));
   Band(61,z0+.5f,x1-x0,1);Band(61,z1-.5f,x1-x0,1);
   if(z1-z0>2){Band(x0+.5f,-2,1,z1-z0-2);Band(x1-.5f,-2,1,z1-z0-2);}
  }
  for(float x=56;x<=66;x+=5)volumes.Add(new Bounds(new(x,2.98f,-2),new(.30f,.26f,6.70f)));
  var app=UnityEngine.Object.FindAnyObjectByType<VanTu.UX00R02B.UXApp>();var roofCamera=app.view.gameObject.AddComponent<RestPavilionCamera>();roofCamera.app=app;roofCamera.volumes=volumes.ToArray();
  EditorSceneManager.SaveScene(scene);EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=37;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_EastRest_v37_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
