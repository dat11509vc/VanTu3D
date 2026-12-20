using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BayFocusEditorBuild {
 public static void Build(){
  var android=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(android);var code=PlayerSettings.Android.bundleVersionCode;var name=PlayerSettings.productName;
  if(id!="com.vantu.mp1.arrival"||code!=29||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("unexpected main release");
  try{
   PlayerSettings.SetApplicationIdentifier(android,"com.vantu.mp1.bayfocus");PlayerSettings.productName="Vân Tự · Ánh sáng gian giữa";PlayerSettings.Android.bundleVersionCode=1;
   var scenes=new[]{BayFocusEditor.Main}.Concat(GardenWalkEditor.Scenes.Skip(1)).ToArray();
   var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(BayFocusEditor.Root,"Builds/VanTu_BayFocus_F1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(BayFocusEditor.Root,"Reports/build.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings);
   if(result.result!=BuildResult.Succeeded)throw new Exception("study build");
  }finally{PlayerSettings.productName=name;PlayerSettings.Android.bundleVersionCode=code;PlayerSettings.SetApplicationIdentifier(android,id);AssetDatabase.SaveAssets();}
 }
}
