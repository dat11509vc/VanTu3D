using System;using System.IO;using UnityEditor;
public static class ColumnDelivery {
 public static void Export(){
  const string folder="E:/VT50G_c57f61a3";string report="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current/column-package";
  if(!File.Exists(report+"/before.json")||!File.Exists(folder+"/settings.gradle"))throw new Exception("Missing preflight");
  if(new DriveInfo("C").AvailableFreeSpace<6L*1024*1024*1024||new DriveInfo("E").AvailableFreeSpace<3L*1024*1024*1024)throw new Exception("Build reserve");
  if(PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int version=PlayerSettings.Android.bundleVersionCode;bool export=EditorUserBuildSettings.exportAsGoogleAndroidProject;
  File.WriteAllText(report+"/settings-before.txt",$"versionCode={version}\nexport={export}\nappend={BuildPipeline.BuildCanBeAppended(BuildTarget.Android,folder)}\n");
  File.WriteAllLines(report+"/dependencies.txt",AssetDatabase.GetDependencies(NorthPorchDelivery.Scenes,true));
  try{PlayerSettings.Android.bundleVersionCode=59;EditorUserBuildSettings.exportAsGoogleAndroidProject=true;AssetDatabase.SaveAssets();var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.Android,scenes=NorthPorchDelivery.Scenes,locationPathName=folder,options=BuildOptions.Development|BuildOptions.AcceptExternalModificationsToPlayer});File.WriteAllText(report+"/export.txt",result.summary.result+" errors="+result.summary.totalErrors+" warnings="+result.summary.totalWarnings+"\n"+string.Join("\n",NorthPorchDelivery.Scenes));if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Export failed");}
  finally{PlayerSettings.Android.bundleVersionCode=version;EditorUserBuildSettings.exportAsGoogleAndroidProject=export;AssetDatabase.SaveAssets();}
 }
}
