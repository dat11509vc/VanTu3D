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
public static partial class EastLinksEditor {
    public const string Base="Assets/TimberGate/GateWalk.unity",Dir="Assets/EastLinks/",Main=Dir+"MP1Walk.unity",East="Assets/EastDaylight/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_EAST_LINKS");
    static GameObject Item(UnityEngine.SceneManagement.Scene sc,string name)=>sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==name).gameObject;
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene(Base);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");sc=EditorSceneManager.OpenScene(Main);
        var reference=EditorSceneManager.OpenScene(EastPassageEditor.Main,OpenSceneMode.Additive);
        var specimen=Item(reference,"E1__Paving");
        var road=UnityEngine.Object.Instantiate(specimen);
        road.name="E1__Paving";road.transform.SetParent(null,true);
        if(road.scene!=sc)UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(road,sc);
        var source=specimen.GetComponent<MeshFilter>().sharedMesh;
        if(source!=specimen.GetComponent<MeshCollider>().sharedMesh||road.transform.localToWorldMatrix!=specimen.transform.localToWorldMatrix)throw new Exception("reference road");
        const string file=Dir+"E1 paving.asset";
        if(!AssetDatabase.LoadAssetAtPath<Mesh>(file)&&!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source),file))throw new Exception("copy mesh");
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(file);
        if(mesh.vertexCount!=source.vertexCount||mesh.GetIndexCount(0)!=144||mesh.bounds!=source.bounds)throw new Exception("geometry");
        road.GetComponent<MeshFilter>().sharedMesh=mesh;road.GetComponent<MeshCollider>().sharedMesh=mesh;
        if(road.transform.childCount!=0||road.layer!=10||road.GetComponents<Component>().Length!=4||road.GetComponent<MeshRenderer>().sharedMaterial!=specimen.GetComponent<MeshRenderer>().sharedMaterial)throw new Exception("road scope");
        EditorSceneManager.CloseScene(reference,true);EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        EditorBuildSettings.scenes=new[]{Main,East,Pond}.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        var pipeline=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/ArrivalMP1/ApproachPipeline.asset");if(!pipeline)throw new Exception("MP1 pipeline missing");
        GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;AssetDatabase.SaveAssets();
        foreach(var key in new[]{"Field","Relief","Grazing ceramic"})if(ShaderUtil.ShaderHasError(Shader.Find("VanTu/Kiln/"+key)))throw new Exception("shader compile "+key);
        var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.Android.bundleVersionCode=15;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_EastLinks_v15_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors>0)throw new Exception("APK");
    }
}





