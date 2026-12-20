using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
public static partial class HorizonEditor{ public static void Export(){
  var target=NamedBuildTarget.Android;
  if(PlayerSettings.GetApplicationIdentifier(target)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android settings");
  var scenes=GableApproachEditor.Scenes.Select(path=>path==GableApproachEditor.Product?Main:path).ToArray();
  var folder=Environment.GetEnvironmentVariable("VT_WATER_GRADLE");
  if(string.IsNullOrEmpty(folder)||Directory.Exists(folder))throw new IOException("Fresh Gradle export required");
  int version=PlayerSettings.Android.bundleVersionCode;bool old=EditorUserBuildSettings.exportAsGoogleAndroidProject;
  try{
   EditorUserBuildSettings.exportAsGoogleAndroidProject=true;PlayerSettings.Android.bundleVersionCode=47;AssetDatabase.SaveAssets();
   var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.Android,scenes=scenes,locationPathName=folder,options=BuildOptions.Development});
   File.WriteAllText(Path.Combine(Root,"Reports/export.txt"),rep.summary.result+" errors="+rep.summary.totalErrors+" warnings="+rep.summary.totalWarnings+"\n"+string.Join("\n",scenes));
   if(rep.summary.result!=BuildResult.Succeeded)throw new Exception("Gradle export failed");
  }finally{EditorUserBuildSettings.exportAsGoogleAndroidProject=old;PlayerSettings.Android.bundleVersionCode=version;AssetDatabase.SaveAssets();}
 }
}

