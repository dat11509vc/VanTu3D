using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WestConnectionEditor {
 public const string Dir="Assets/WestConnection/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,WestBaysEditor.Close};
 public static string Root=>Environment.GetEnvironmentVariable("VT_WEST_CONNECTION");
 public static void ConfigureScenes()=>EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(WestBaysEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException("v19 copy");sc=EditorSceneManager.OpenScene(Main);
  var test=EditorSceneManager.OpenScene(WestTurnEditor.Main,OpenSceneMode.Additive);var piece=test.GetRootGameObjects().Single(o=>o.name=="WJ1 | north path study");
  SceneManager.MoveGameObjectToScene(piece,sc);EditorSceneManager.CloseScene(test,true);piece.name="MP1 | north connection from W1";
  var filters=piece.GetComponentsInChildren<MeshFilter>();if(filters.Length!=2)throw new Exception("WJ1 finishes");
  foreach(var f in filters){
   var c=f.GetComponent<MeshCollider>();if(!c||c.sharedMesh!=f.sharedMesh||f.gameObject.layer!=10)throw new Exception("contact mesh");string input=AssetDatabase.GetAssetPath(f.sharedMesh);string dest=Dir+Path.GetFileName(input);
   if(!File.Exists(dest)&&!AssetDatabase.CopyAsset(input,dest))throw new IOException(dest);var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(dest);
   if(!File.ReadAllBytes(dest).SequenceEqual(File.ReadAllBytes(input)))throw new Exception("mesh copy "+f.name);f.sharedMesh=mesh;c.sharedMesh=mesh;
  }
  ConfigureScenes();EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  ConfigureScenes();var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.productName!="Vân Tự MP1"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("release config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=20;AssetDatabase.SaveAssets();var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_WestConnection_v20_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);if(b.result!=BuildResult.Succeeded||b.totalErrors>0)throw new Exception("v20 build");
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
