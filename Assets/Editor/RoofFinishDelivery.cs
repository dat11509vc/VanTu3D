using System;using System.IO;using UnityEngine;using UnityEditor;using UnityEditor.Build;using UnityEditor.Build.Reporting;
public static class RoofFinishDelivery {
 public static readonly string[] Scenes={"Assets/EaveResponseStudy/MP1Visit.unity","Assets/EastDaylight/D2Craft.unity","Assets/LotusMiddleStudy/LotusDetail.unity","Assets/NorthHall/NT1Close.unity","Assets/GalleryCompletion/W1Frame.unity"};
 public static void Export(){
  string root=Environment.GetEnvironmentVariable("VT_ROOF_PACKAGE"),folder=Environment.GetEnvironmentVariable("VT_ROOF_GRADLE");
  if(string.IsNullOrEmpty(root)||string.IsNullOrEmpty(folder)||Directory.Exists(folder))throw new Exception("Fresh export required");
  if(!Path.GetFullPath(Application.dataPath).StartsWith("E:\\VT48_",StringComparison.OrdinalIgnoreCase))throw new Exception("Isolated workspace required");
  var target=NamedBuildTarget.Android;
  if(PlayerSettings.GetApplicationIdentifier(target)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config mismatch");
  foreach(var s in Scenes)if(!File.Exists(s))throw new FileNotFoundException(s);
  int version=PlayerSettings.Android.bundleVersionCode;bool export=EditorUserBuildSettings.exportAsGoogleAndroidProject;
  File.WriteAllText(root+"/Reports/build-dependencies.txt",string.Join("\n",AssetDatabase.GetDependencies(Scenes,true)));
  try{
   PlayerSettings.Android.bundleVersionCode=50;EditorUserBuildSettings.exportAsGoogleAndroidProject=true;AssetDatabase.SaveAssets();
   var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.Android,scenes=Scenes,locationPathName=folder,options=BuildOptions.Development});
   File.WriteAllText(root+"/Reports/export.txt",rep.summary.result+" errors="+rep.summary.totalErrors+" warnings="+rep.summary.totalWarnings+"\n"+string.Join("\n",Scenes));
   if(rep.summary.result!=BuildResult.Succeeded)throw new Exception("Unity export failed");
  }finally{PlayerSettings.Android.bundleVersionCode=version;EditorUserBuildSettings.exportAsGoogleAndroidProject=export;AssetDatabase.SaveAssets();}
 }
}
