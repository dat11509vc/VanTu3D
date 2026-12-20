using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class LakesideBellEditor {
 public const string Dir="Assets/LakesideBell/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,WestBaysEditor.Close};
 public static string Root=>Environment.GetEnvironmentVariable("VT_LAKESIDE_BELL");
 public static void ConfigureScenes()=>EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(WestConnectionEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException("copy v20");
  sc=EditorSceneManager.OpenScene(Main);
  var study=EditorSceneManager.OpenScene(BellEditor.Main,OpenSceneMode.Additive);
  var piece=study.GetRootGameObjects().Single(o=>o.name=="GChu1 | bell pavilion study");
  SceneManager.MoveGameObjectToScene(piece,sc);EditorSceneManager.CloseScene(study,true);piece.name="MP1 | GChu1 lakeside bell";
  if(piece.GetComponentsInChildren<MeshFilter>().Length!=14)throw new Exception("pavilion groups");
  foreach(string key in new[]{"Clay","Granite","Timber"})GameObject.Find("BELL__"+key).GetComponent<MeshRenderer>().enabled=false;
  var former=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c=>c.name.StartsWith("contact BELL ")).ToArray();
  if(former.Length!=7)throw new Exception("old colliders");foreach(var c in former)c.enabled=false;
  var filter=piece.transform.Find("BellCraft__Honey").GetComponent<MeshFilter>();
  var replacement=Honey();filter.sharedMesh=replacement;filter.GetComponent<MeshCollider>().sharedMesh=replacement;
  ConfigureScenes();EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 static Mesh Honey(){
  using var f=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules/exterior.meshbin")));
  int count=f.ReadInt32();
  for(int j=0;j<count;j++){
   string name=System.Text.Encoding.UTF8.GetString(f.ReadBytes(f.ReadInt32()));int nv=f.ReadInt32(),ni=f.ReadInt32();
   if(name!="BellCraft__Honey"){f.BaseStream.Seek(32L*nv+4L*ni,SeekOrigin.Current);continue;}
   var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var ix=new int[ni];
   for(int i=0;i<nv;i++){float x=f.ReadSingle(),y=f.ReadSingle(),z=f.ReadSingle(),a=f.ReadSingle(),b=f.ReadSingle(),c=f.ReadSingle();v[i]=new(x,z,y-148);n[i]=new(a,c,b);uv[i]=new(f.ReadSingle(),f.ReadSingle());}
   for(int i=0;i<ni;i+=3){ix[i]=f.ReadInt32();ix[i+2]=f.ReadInt32();ix[i+1]=f.ReadInt32();}
   var mesh=new Mesh{name=name,indexFormat=nv>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16,vertices=v,normals=n,uv=uv,triangles=ix};mesh.RecalculateBounds();mesh.RecalculateTangents();
   if(mesh.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception("tangents");
   mesh.UploadMeshData(true);string path=Dir+"Knees.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
   if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}
   AssetDatabase.CreateAsset(mesh,path);return mesh;
  }throw new Exception("missing Honey");
 }
 static Texture Map(string filename,string prior){
  string dest=Dir+filename;if(!File.Exists(dest)&&!AssetDatabase.CopyAsset("Assets/BellStudy/"+prior,dest))throw new IOException(dest);
  File.Copy(Path.Combine(Root,"Modules",filename),dest,true);AssetDatabase.ImportAsset(dest,ImportAssetOptions.ForceUpdate);
  return AssetDatabase.LoadAssetAtPath<Texture>(dest);
 }
 public static void Finish(){
  var scene=EditorSceneManager.OpenScene(Main);
  foreach(var info in new[]{("Pond__Water","Pond water.mat","_Horizon","Horizon.png"),("BellSkin__Cast","Cast bronze.mat","_Canopy","Canopy.exr")}){
   var ren=GameObject.Find(info.Item1).GetComponent<MeshRenderer>();string matPath=Dir+info.Item2;
   if(!File.Exists(matPath)&&!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(ren.sharedMaterial),matPath))throw new IOException(matPath);
   var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);var tex=Map(info.Item4,info.Item4);if(!mat.HasProperty(info.Item3)||!tex)throw new Exception(info.Item3);
   mat.SetTexture(info.Item3,tex);EditorUtility.SetDirty(mat);ren.sharedMaterial=mat;
  }
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  ConfigureScenes();var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.productName!="Vân Tự MP1"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("release config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=21;AssetDatabase.SaveAssets();var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_LakesideBell_v21_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);if(b.result!=BuildResult.Succeeded||b.totalErrors>0)throw new Exception("v21 build");
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
