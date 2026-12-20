using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class GardenWalkEditor {
 public const string Dir="Assets/GardenWalk/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,WestBaysEditor.Close};
 public static string Root=>Environment.GetEnvironmentVariable("VT_GARDEN_WALK");
 public static void ConfigureScenes()=>EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();
 public static void Prepare(){
  var scene=EditorSceneManager.OpenScene(GardenCameraEditor.Main);
  if(!EditorSceneManager.SaveScene(scene,Main,true))throw new IOException("copy approved scene");
  scene=EditorSceneManager.OpenScene(Main);
  var study=EditorSceneManager.OpenScene(GardenPathsEditor.Main,OpenSceneMode.Additive);
  var paths=study.GetRootGameObjects().Single(q=>q.name=="Garden paths | narrow");
  if(paths.GetComponentsInChildren<MeshFilter>().Length!=2 || paths.GetComponentsInChildren<Collider>().Length!=0)throw new Exception("approved scope");
  SceneManager.MoveGameObjectToScene(paths,scene);paths.name="MP1 | two paved garden paths";
  EditorSceneManager.CloseScene(study,true);EditorSceneManager.SaveScene(scene);
  ConfigureScenes();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  ConfigureScenes();var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.productName!="Vân Tự MP1"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("release config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=29;AssetDatabase.SaveAssets();var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_GardenWalk_v29_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);if(b.result!=BuildResult.Succeeded||b.totalErrors>0)throw new Exception("v29 build");
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
