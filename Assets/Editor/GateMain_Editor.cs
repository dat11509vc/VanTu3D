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
public static partial class TimberEditor {
    public const string Base="Assets/EastDaylight/DaylightWalk.unity",Dir="Assets/TimberGate/",Main=Dir+"GateWalk.unity",East="Assets/EastDaylight/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_TIMBER_GATE");
    static GameObject Item(UnityEngine.SceneManagement.Scene sc,string name)=>sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==name).gameObject;
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene(Base);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");sc=EditorSceneManager.OpenScene(Main);
        var reference=EditorSceneManager.OpenScene("Assets/GateReview/Proposal.unity",OpenSceneMode.Additive);var kit=Item(reference,"G1 | timber gate under review");
        var original=Item(sc,"GATE__Clay");var approved=Item(reference,"GATE__Clay");if(original.transform.localToWorldMatrix!=approved.transform.localToWorldMatrix)throw new Exception("roof transform");
        original.GetComponent<MeshFilter>().sharedMesh=approved.GetComponent<MeshFilter>().sharedMesh;original.GetComponent<MeshRenderer>().sharedMaterials=approved.GetComponent<MeshRenderer>().sharedMaterials;
        foreach(string key in new[]{"GATE__Timber","GATE__Granite"}){var old=Item(sc,key);old.GetComponent<MeshRenderer>().enabled=false;old.GetComponent<MeshRenderer>().sharedMaterials=Array.Empty<Material>();old.GetComponent<MeshFilter>().sharedMesh=null;}
        var piers=sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<BoxCollider>(true)).Where(c=>c.name.StartsWith("contact Tam quan pier")).ToArray();if(piers.Length!=4)throw new Exception("piers");
        foreach(var b in piers){var src=Item(reference,b.name).GetComponent<BoxCollider>();b.transform.SetPositionAndRotation(src.transform.position,src.transform.rotation);b.center=src.center;b.size=src.size;Physics.SyncTransforms();if(b.bounds!=src.bounds)throw new Exception("pier bounds "+b.name+" actual "+b.bounds+" source "+src.bounds);}
        if(kit.GetComponentsInChildren<MeshRenderer>().Length!=6||kit.GetComponentsInChildren<CapsuleCollider>().Length!=12||kit.GetComponentsInChildren<BoxCollider>().Length!=2)throw new Exception("G1 reference incomplete");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kit,sc);kit.name="G1 | Tam quan MP1";EditorSceneManager.CloseScene(reference,true);EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        EditorBuildSettings.scenes=new[]{Main,East,Pond}.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        var pipeline=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/ArrivalMP1/ApproachPipeline.asset");if(!pipeline)throw new Exception("MP1 pipeline missing");
        GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;AssetDatabase.SaveAssets();
        foreach(var key in new[]{"Field","Relief","Grazing ceramic"})if(ShaderUtil.ShaderHasError(Shader.Find("VanTu/Kiln/"+key)))throw new Exception("shader compile "+key);
        var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.Android.bundleVersionCode=14;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_G1_v14_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors>0)throw new Exception("APK");
    }
}




