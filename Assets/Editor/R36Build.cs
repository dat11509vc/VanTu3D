using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
public static class R36Build {
    public static void Apk(){
        string root=Environment.GetEnvironmentVariable("R36_ROOT");const string scenePath="Assets/R36/Exterior.unity";var scene=EditorSceneManager.OpenScene(scenePath);
        if(UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None).Length!=3)throw new Exception("Wrong roof scene");
        var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự R36";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.arch.r36.proof");PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};EditorUserBuildSettings.buildAppBundle=false;
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{scenePath},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(root,"Builds/VanTu_R36_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(root,"Reports/build.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings+" size="+result.totalSize+" duration="+result.totalTime);
        if(result.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
}

