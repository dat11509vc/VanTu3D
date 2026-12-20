using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AisleEditorBuild {
 public static void Build(){
  var android=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(android);var code=PlayerSettings.Android.bundleVersionCode;var name=PlayerSettings.productName;
  if(id!="com.vantu.mp1.arrival"||code!=30||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("unexpected main release");
  var scene=EditorSceneManager.OpenScene(AisleEditor.Full);string trial=AisleEditor.Dir+"Review.unity";
  if(!EditorSceneManager.SaveScene(scene,trial,true))throw new Exception("review copy");scene=EditorSceneManager.OpenScene(trial);
  var sw=new GameObject("SA review only").AddComponent<AisleReviewSwitch>();sw.aisle=GameObject.Find("SA1 | two interior aisles");sw.field=GameObject.Find("SA2 | inner brick field");
  for(int i=0;i<3;i++){sw.Select(i);if(sw.aisle.activeSelf!=(i>0)||sw.field.activeSelf!=(i==2))throw new Exception("review state");}
  EditorSceneManager.SaveScene(scene);
  try{
   PlayerSettings.SetApplicationIdentifier(android,"com.vantu.mp1.sideaisles");PlayerSettings.productName="Vân Tự · Hai lối vòng";PlayerSettings.Android.bundleVersionCode=1;
   var scenes=new[]{trial}.Concat(HallFocusEditor.Scenes.Skip(1)).ToArray();
   var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(AisleEditor.Root,"Builds/VanTu_Aisle_SA1_SA2_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(AisleEditor.Root,"Reports/build.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings);
   if(result.result!=BuildResult.Succeeded)throw new Exception("study build");
  }finally{PlayerSettings.productName=name;PlayerSettings.Android.bundleVersionCode=code;PlayerSettings.SetApplicationIdentifier(android,id);AssetDatabase.SaveAssets();}
 }
}
