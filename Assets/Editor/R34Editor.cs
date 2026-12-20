using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
public static partial class R34Editor {
 const string Scene="Assets/R34/Experience.unity";static string Root=>Environment.GetEnvironmentVariable("R34_ROOT");
 public static void Prepare(){
    Directory.CreateDirectory("Assets/R34");AssetDatabase.Refresh();
    var scene=EditorSceneManager.OpenScene("Assets/R33/Experience.unity");
    EditorSceneManager.SaveScene(scene,Scene);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
    PlayerSettings.productName="Vân Tự R34";PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.vantu.arch.r34.proof");AssetDatabase.SaveAssets();
 }
 public static void Apk(){
    EditorSceneManager.OpenScene(Scene);var t=NamedBuildTarget.Android;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
    var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_R34_ARM64.apk")}).summary;
    File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings+" duration="+result.totalTime);
    if(result.result!=BuildResult.Succeeded)throw new Exception("Build failed");
 }
}
