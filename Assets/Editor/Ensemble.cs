using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;

public static partial class Ensemble {
    public const string Dir="Assets/EnsembleReview/",Main=Dir+"Ensemble.unity",Base="Assets/CourtyardSky/DayWalk.unity",
        Near="Assets/EastHall/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_ENSEMBLE");
    static GameObject Named(Scene scene,string name){
        return scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Single(o=>o.name==name).gameObject;
    }
    static GameObject Import(Scene dest,string path,string name,Action<Scene> prepare=null){
        var source=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
        prepare?.Invoke(source);
        var obj=Named(source,name);
        if(obj.transform.parent)throw new Exception("Expected independent root "+name);
        SceneManager.MoveGameObjectToScene(obj,dest);
        EditorSceneManager.CloseScene(source,true);return obj;
    }
    public static void Prepare(){
        var scene=EditorSceneManager.OpenScene(Base);
        if(!EditorSceneManager.SaveScene(scene,Main,true))throw new Exception("copy");
        scene=EditorSceneManager.OpenScene(Main);
        Import(scene,"Assets/AncestorStudy/AncestorCourt.unity","NT1 | rear court proposal");
        Import(scene,"Assets/GateReview/Proposal.unity","G1 | timber gate under review",source=>{
            var gate=Named(scene,"GATE__Clay");var lined=Named(source,"GATE__Clay");
            gate.GetComponent<MeshFilter>().sharedMesh=lined.GetComponent<MeshFilter>().sharedMesh;
            gate.GetComponent<MeshRenderer>().sharedMaterials=lined.GetComponent<MeshRenderer>().sharedMaterials;
            var piers=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<BoxCollider>()).Where(o=>o.name.StartsWith("contact Tam quan pier")).ToArray();
            if(piers.Length!=4)throw new Exception("gate collider count");
            foreach(var pier in piers){var model=Named(source,pier.name).GetComponent<BoxCollider>();pier.transform.position=model.transform.position;pier.size=model.size;pier.center=model.center;}
        });
        foreach(string n in new[]{"GATE__Timber","GATE__Granite","GALLERY_W__Clay","GALLERY_W__Granite","GALLERY_W__Timber"})
            Named(scene,n).GetComponent<MeshRenderer>().enabled=false;
        var posts=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.name.StartsWith("contact GALLERY_W column")&&b.bounds.center.z>=-25.01f&&b.bounds.center.z<=-9.99f).ToArray();
        if(posts.Length!=8)throw new Exception("west collider count");
        foreach(var b in posts)b.enabled=false;
        Import(scene,"Assets/WestGalleryStudy/ThreeBays.unity","West gallery | three bays under review");
        var bell=Import(scene,"Assets/BellStudy/BellCourt.unity","GChu1 | bell pavilion study");
        var swap=new GameObject("Ensemble | bell comparison").AddComponent<BellComparison>();swap.pavilion=bell;
        swap.previousShell=new[]{"Clay","Timber","Granite"}.Select(n=>(Renderer)Named(scene,"BELL__"+n).GetComponent<MeshRenderer>()).ToArray();
        swap.previousContacts=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(o=>o.name.StartsWith("contact BELL ")).Cast<Collider>().ToArray();
        if(swap.previousContacts.Length!=7)throw new Exception("bell collider count");
        swap.water=Named(scene,"Pond__Water").GetComponent<Renderer>();swap.SetDetailed(true);
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
    public static void Finish(){
        var sc=EditorSceneManager.OpenScene(Main);var swap=UnityEngine.Object.FindAnyObjectByType<BellComparison>();
        foreach(bool use in new[]{false,true}){
            string id=use?"GChu1":"MP1";string tex=Dir+id+".png";File.Copy(Path.Combine(Root,"Models",id+".png"),tex,true);AssetDatabase.ImportAsset(tex);
            var imp=(TextureImporter)AssetImporter.GetAtPath(tex);imp.sRGBTexture=true;imp.wrapModeU=TextureWrapMode.Repeat;imp.wrapModeV=TextureWrapMode.Clamp;
            var a=imp.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.format=TextureImporterFormat.ASTC_6x6;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();
            var mat=new Material(swap.water.sharedMaterial);mat.SetTexture("_Horizon",AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            var path=Dir+id+".mat";var asset=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(asset){asset.CopyPropertiesFromMaterial(mat);EditorUtility.SetDirty(asset);UnityEngine.Object.DestroyImmediate(mat);}else{AssetDatabase.CreateAsset(mat,path);asset=mat;}
            if(use)swap.studyWater=asset;else swap.blockWater=asset;
        }
        swap.SetDetailed(true);EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(Near,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        var scenes=new[]{Main,Near,Pond};EditorBuildSettings.scenes=scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        var t=NamedBuildTarget.Android; PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.ensemble");PlayerSettings.productName="Vân Tự · Tổng duyệt MP1";PlayerSettings.Android.bundleVersionCode=1;
        PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        var result=BuildPipeline.BuildPlayer(scenes,Path.Combine(Root,"Builds/VanTu_Ensemble_ARM64.apk"),BuildTarget.Android,BuildOptions.Development).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/android.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings);if(result.totalErrors>0||result.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Android build");
    }
}
