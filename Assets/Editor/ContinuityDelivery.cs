using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
public static class ContinuityDelivery {
 public static void Export(){
  string root=Environment.GetEnvironmentVariable("VT_PORCH_CONTINUITY"),folder=Environment.GetEnvironmentVariable("VT_CONTINUITY_GRADLE");
  if(string.IsNullOrEmpty(root)||string.IsNullOrEmpty(folder)||Directory.Exists(folder))throw new Exception("Fresh staging required");
  if(!Path.GetFullPath(Application.dataPath).StartsWith("E:\\VT48_",StringComparison.OrdinalIgnoreCase))throw new Exception("Run only on the isolated E drive copy");
  var target=NamedBuildTarget.Android;
  if(PlayerSettings.GetApplicationIdentifier(target)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Unexpected Android configuration");
  var scenes=GableApproachEditor.Scenes.Select(p=>p==GableApproachEditor.Product?ContinuityEditor.Main:p=="Assets/LotusPond/LotusDetail.unity"?LotusMiddleEditor.Detail:p).ToArray();
  if(scenes.Count(p=>Path.GetFileName(p)=="LotusDetail.unity")!=1)throw new Exception("Ambiguous additive detail");
  foreach(var s in scenes)if(!File.Exists(s))throw new FileNotFoundException(s);
  int version=PlayerSettings.Android.bundleVersionCode;bool export=EditorUserBuildSettings.exportAsGoogleAndroidProject;
  try{
   PlayerSettings.Android.bundleVersionCode=49;EditorUserBuildSettings.exportAsGoogleAndroidProject=true;AssetDatabase.SaveAssets();
   var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.Android,scenes=scenes,locationPathName=folder,options=BuildOptions.Development});
   File.WriteAllText(Path.Combine(root,"Reports/export.txt"),rep.summary.result+" errors="+rep.summary.totalErrors+" warnings="+rep.summary.totalWarnings+"\n"+string.Join("\n",scenes));
   if(rep.summary.result!=BuildResult.Succeeded)throw new Exception("Unity export failed");
  }finally{PlayerSettings.Android.bundleVersionCode=version;EditorUserBuildSettings.exportAsGoogleAndroidProject=export;AssetDatabase.SaveAssets();}
 }
}
