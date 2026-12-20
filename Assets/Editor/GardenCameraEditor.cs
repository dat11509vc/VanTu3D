using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class GardenCameraEditor {
 public const string Dir="Assets/GardenCamera/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,WestBaysEditor.Close};
 public static string Root=>Environment.GetEnvironmentVariable("VT_GARDEN_CAMERA");
 public static void ConfigureScenes()=>EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();
 public static void Prepare(){
  var scene=EditorSceneManager.OpenScene(SouthWingsEditor.Main);
  if(!EditorSceneManager.SaveScene(scene,Main,true))throw new IOException("copy approved scene");
  scene=EditorSceneManager.OpenScene(Main);
  var previous=UnityEngine.Object.FindAnyObjectByType<HallCameraClearance>();
  var fix=previous.gameObject.AddComponent<SiteCameraClearance>();
  fix.controller=previous.controller;fix.obstacles=previous.obstacles;
  var group=GameObject.Find("SC1 | garden walls only");
  // Split the visible wing into pier-width and span-width strips. Keep the extent
  // of the actual cap and stone foot, which exceed the movement collider.
  var points=group.GetComponentsInChildren<MeshFilter>().Where(f=>!f.name.Contains("FarScreen")).SelectMany(f=>f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v))).ToArray();
  var boxes=new System.Collections.Generic.List<Bounds>();
  foreach(float sign in new[]{-1f,1f})foreach(var xs in new[]{new[]{11f,14.6f,18.6f,22.6f,27.4f},new[]{32.6f,36.6f,40.6f,44.6f}}){
   var cuts=xs.SelectMany(x=>new[]{x-.401f,x+.401f}).ToArray();
   for(int i=1;i<cuts.Length;i++){
    float left=cuts[i-1],right=cuts[i];var vs=points.Where(v=>sign*v.x>=left&&sign*v.x<=right).ToArray();
    if(vs.Length==0)throw new Exception("empty span");
    var box=new Bounds(vs[0],Vector3.zero);foreach(var v in vs)box.Encapsulate(v);
    var lo=box.min;var hi=box.max;lo.y=0;lo.x=Mathf.Min(sign*left,sign*right);hi.x=Mathf.Max(sign*left,sign*right);box.SetMinMax(lo,hi);
    boxes.Add(box);
   }
  }
  if(boxes.Count!=32||points.Any(v=>!boxes.Any(b=>b.SqrDistance(v)<1e-8f)))throw new Exception("SC1 envelope coverage");
  // A long panel triangle can cross a strip without placing a vertex inside it.
  // Verify full triangle AABBs per intersecting strip, including cap overhangs.
  foreach(var mesh in group.GetComponentsInChildren<MeshFilter>().Where(f=>!f.name.Contains("FarScreen"))){
   var vs=mesh.sharedMesh.vertices.Select(v=>mesh.transform.TransformPoint(v)).ToArray();var tri=mesh.sharedMesh.triangles;
   for(int k=0;k<tri.Length;k+=3){
    var bounds=new Bounds(vs[tri[k]],Vector3.zero);bounds.Encapsulate(vs[tri[k+1]]);bounds.Encapsulate(vs[tri[k+2]]);
    for(int i=0;i<boxes.Count;i++){
     var box=boxes[i];var lo=box.min;var hi=box.max;
     if(bounds.max.x<lo.x||bounds.min.x>hi.x)continue;
     var widened=box;widened.SetMinMax(new(lo.x,Mathf.Min(lo.y,bounds.min.y),Mathf.Min(lo.z,bounds.min.z)),new(hi.x,Mathf.Max(hi.y,bounds.max.y),Mathf.Max(hi.z,bounds.max.z)));boxes[i]=widened;
    }
   }
  }
  fix.gateEnvelopes=boxes.ToArray();UnityEngine.Object.DestroyImmediate(previous);
  EditorSceneManager.SaveScene(scene);ConfigureScenes();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/envelopes.csv"),new[]{"x_min,x_max,y_min,y_max,z_min,z_max"}.Concat(boxes.Select(b=>FormattableString.Invariant($"{b.min.x:F4},{b.max.x:F4},{b.min.y:F4},{b.max.y:F4},{b.min.z:F4},{b.max.z:F4}"))));
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  ConfigureScenes();var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.productName!="Vân Tự MP1"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("release config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=28;AssetDatabase.SaveAssets();var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_GardenCamera_v28_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);if(b.result!=BuildResult.Succeeded||b.totalErrors>0)throw new Exception("v28 build");
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
