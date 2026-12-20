using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class EntryEditor {
 public const string Main="Assets/ProcessionalEntry/Visit.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_ENTRY");
 public static readonly string[] Scenes=new[]{Main}.Concat(LakesideBellEditor.Scenes.Skip(1)).ToArray();
 public static void Prepare(){
  Directory.CreateDirectory("Assets/ProcessionalEntry");AssetDatabase.Refresh();
  var scene=EditorSceneManager.OpenScene(LakesideBellEditor.Main);
  if(!EditorSceneManager.SaveScene(scene,Main,true))throw new IOException("copy");
  scene=EditorSceneManager.OpenScene(Main);
  MeshFilter Find(Scene sc,string key)=>sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshFilter>()).Single(f=>f.name==key&&f.GetComponent<MeshRenderer>().enabled);
  var reference=EditorSceneManager.OpenScene(HallPostsEditor.Main,OpenSceneMode.Additive);
  foreach(string key in new[]{"Hall__Redwood","Hall__Stone"})if(Find(scene,key).sharedMesh!=Find(reference,key).sharedMesh||Find(scene,key).transform.localToWorldMatrix!=Find(reference,key).transform.localToWorldMatrix)throw new Exception("parent differs "+key);
  EditorSceneManager.CloseScene(reference,true);
  var experiment=EditorSceneManager.OpenScene(BayLocalEditor.Main,OpenSceneMode.Additive);
  foreach(string key in new[]{"Hall__Redwood","Hall__Stone"})Find(scene,key).sharedMesh=Find(experiment,key).sharedMesh;
  var central=experiment.GetRootGameObjects().Single(o=>o.name=="MP1 | central bay finish");SceneManager.MoveGameObjectToScene(central,scene);EditorSceneManager.CloseScene(experiment,true);
  if(central.GetComponentsInChildren<Light>(true).Length!=0||!central.transform.Find("CB1 Body"))throw new Exception("central bay scope");
  EditorSceneManager.SaveScene(scene);File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true));
 }
 public static void Build(){
  var target=NamedBuildTarget.Android;string id=PlayerSettings.GetApplicationIdentifier(target),label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
  try{
   PlayerSettings.SetApplicationIdentifier(target,"com.vantu.mp1.entry");PlayerSettings.productName="Vân Tự · Từ sân vào điện";PlayerSettings.Android.bundleVersionCode=1;
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ARM64");
   var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_Entry_CB1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);
   if(b.result!=BuildResult.Succeeded)throw new Exception("build");
  }finally{PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;PlayerSettings.SetApplicationIdentifier(target,id);AssetDatabase.SaveAssets();}
 }
}
