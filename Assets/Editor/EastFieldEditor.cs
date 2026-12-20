using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
public static class EastFieldEditor{
    public const string Main="Assets/EastDayField/Measure.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_FIELD");
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene("Assets/EastDaylight/DaylightWalk.unity");if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");
        sc=EditorSceneManager.OpenScene(Main);var analytics=new GameObject("Field Run | local timing capture");analytics.AddComponent<EastWalkRecorder>();var hud=analytics.AddComponent<EastRecorderHud>();hud.words=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/EastDayField/labels.txt");if(!hud.words)throw new Exception("missing UI labels");
        EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
    }
    public static void Build(){
        var scenes=EditorBuildSettings.scenes;var oldLabel=PlayerSettings.productName;var t=NamedBuildTarget.Android;var oldId=PlayerSettings.GetApplicationIdentifier(t);int version=PlayerSettings.Android.bundleVersionCode;bool stats=PlayerSettings.enableFrameTimingStats;
        string[] paths={Main,"Assets/EastDaylight/D2Craft.unity","Assets/LotusPond/LotusDetail.unity"};
        if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64||PlayerSettings.GetScriptingBackend(t)!=ScriptingImplementation.IL2CPP)throw new Exception("unexpected base Android settings");
        try{
            EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();PlayerSettings.productName="Vân Tự · Đo lượt đi";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.fieldrun");PlayerSettings.Android.bundleVersionCode=2;PlayerSettings.enableFrameTimingStats=true;
            var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_FieldRun_v13_ARM64.apk")}).summary;
            File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors>0)throw new Exception("diagnostic APK");
        }finally{EditorBuildSettings.scenes=scenes;PlayerSettings.productName=oldLabel;PlayerSettings.SetApplicationIdentifier(t,oldId);PlayerSettings.Android.bundleVersionCode=version;PlayerSettings.enableFrameTimingStats=stats;AssetDatabase.SaveAssets();}
    }
}
