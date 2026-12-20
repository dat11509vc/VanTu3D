using System;using System.IO;using UnityEngine;using UnityEditor;using UnityEditor.Build;using UnityEditor.Build.Reporting;
public static class NorthPorchDelivery {
 const string Root="E:/VanTuEvidence/NorthPorchCamera/package",Folder="E:/VT50G_c57f61a3";
 public static void RestoreSettings(){
  var lines=File.ReadAllLines(Root+"/build-settings-before.txt");
  if(lines.Length<2||!lines[0].StartsWith("versionCode=")||!lines[1].StartsWith("export="))throw new Exception("Missing saved build settings");
  PlayerSettings.Android.bundleVersionCode=int.Parse(lines[0].Substring("versionCode=".Length));
  EditorUserBuildSettings.exportAsGoogleAndroidProject=bool.Parse(lines[1].Substring("export=".Length));AssetDatabase.SaveAssets();
  File.WriteAllText(Root+"/restored-settings.txt",$"versionCode={PlayerSettings.Android.bundleVersionCode}\nexport={EditorUserBuildSettings.exportAsGoogleAndroidProject}\n");
 }
 public static readonly string[] Scenes={"Assets/NorthPorchStudy/MP1Visit.unity","Assets/EastDaylight/D2Craft.unity","Assets/LotusMiddleStudy/LotusDetail.unity","Assets/NorthHall/NT1Close.unity","Assets/GalleryCompletion/W1Frame.unity"};
 public static void Export(){
  if(Path.GetFullPath(Application.dataPath).Replace('\\','/')!="D:/SOURCE/VanTu3D/Assets")throw new Exception("Unexpected workspace");
  if(!File.Exists(Root+"/export-before.json")||!File.Exists(Folder+"/settings.gradle"))throw new Exception("Missing existing export or manifest");
  if(new DriveInfo("E").AvailableFreeSpace<3L*1024*1024*1024||new DriveInfo("C").AvailableFreeSpace<6L*1024*1024*1024)throw new Exception("Insufficient incremental build reserve");
  var target=NamedBuildTarget.Android;
  if(PlayerSettings.GetApplicationIdentifier(target)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config mismatch");
  foreach(var s in Scenes)if(!File.Exists(s))throw new FileNotFoundException(s);
  int version=PlayerSettings.Android.bundleVersionCode;bool export=EditorUserBuildSettings.exportAsGoogleAndroidProject;
  File.WriteAllText(Root+"/build-dependencies.txt",string.Join("\n",AssetDatabase.GetDependencies(Scenes,true)));
  File.WriteAllText(Root+"/build-settings-before.txt",$"versionCode={version}\nexport={export}\nappend={BuildPipeline.BuildCanBeAppended(BuildTarget.Android,Folder)}");
  try{
   PlayerSettings.Android.bundleVersionCode=54;EditorUserBuildSettings.exportAsGoogleAndroidProject=true;AssetDatabase.SaveAssets();
   var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.Android,scenes=Scenes,locationPathName=Folder,options=BuildOptions.Development|BuildOptions.AcceptExternalModificationsToPlayer});
   File.WriteAllText(Root+"/export.txt",rep.summary.result+" errors="+rep.summary.totalErrors+" warnings="+rep.summary.totalWarnings+"\n"+string.Join("\n",Scenes));
   if(rep.summary.result!=BuildResult.Succeeded)throw new Exception("Unity export failed");
  }finally{PlayerSettings.Android.bundleVersionCode=version;EditorUserBuildSettings.exportAsGoogleAndroidProject=export;AssetDatabase.SaveAssets();}
 }
}
