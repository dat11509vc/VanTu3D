using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VanTu.UX00R02B;
public static partial class SharedEditor {
    public const string Base="Assets/ColumnSeats/StoneWalk.unity",Dir="Assets/SharedGeometry/",Main=Dir+"SharedWalk.unity",East="Assets/EastHall/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_SHARED");
    public static void Audit(){
        EditorSceneManager.OpenScene(Main);
        var deps=AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true));
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),deps);
        var filters=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        var collisions=UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        var lines=new System.Collections.Generic.List<string>{"asset,filter_refs,collider_refs,different_mesh_instances"};
        foreach(var g in filters.Where(f=>f.sharedMesh).GroupBy(f=>AssetDatabase.GetAssetPath(f.sharedMesh)).OrderBy(g=>g.Key)){
            var refs=g.Select(x=>x.sharedMesh).Concat(collisions.Where(c=>c.sharedMesh&&AssetDatabase.GetAssetPath(c.sharedMesh)==g.Key).Select(c=>c.sharedMesh)).Distinct().Count();
            lines.Add($"{g.Key},{g.Count()},{collisions.Count(c=>c.sharedMesh&&AssetDatabase.GetAssetPath(c.sharedMesh)==g.Key)},{refs}");}
        File.WriteAllLines(Path.Combine(Root,"Reports/reloaded-refs.csv"),lines);
    }
    public static void Build(){
        var pipeline=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/ArrivalMP1/ApproachPipeline.asset");if(!pipeline)throw new Exception("MP1 pipeline missing");
        GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;AssetDatabase.SaveAssets();
        foreach(var key in new[]{"Field","Relief","Grazing ceramic"})if(ShaderUtil.ShaderHasError(Shader.Find("VanTu/Kiln/"+key)))throw new Exception("shader compile "+key);
        var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.Android.bundleVersionCode=12;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Shared_v12_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors>0)throw new Exception("APK");
    }
}



