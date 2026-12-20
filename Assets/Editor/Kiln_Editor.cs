using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class KilnEditor {
    public const string Dir="Assets/KilnRoof/",Main=Dir+"KilnWalk.unity",Base="Assets/CourtPaving/CeremonialWalk.unity",East="Assets/EastHall/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_KILN");
    static Texture2D Map(string name,bool table){
        string p=Dir+name+".png";File.Copy(Path.Combine(Root,"Models",name+".png"),p,true);AssetDatabase.ImportAsset(p);var imp=(TextureImporter)AssetImporter.GetAtPath(p);
        imp.sRGBTexture=!table;imp.alphaSource=table?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;imp.alphaIsTransparency=false;imp.mipmapEnabled=true;imp.anisoLevel=4;imp.filterMode=FilterMode.Trilinear;imp.wrapMode=TextureWrapMode.Repeat;
        var a=imp.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.maxTextureSize=table?256:1024;a.format=table?TextureImporterFormat.RGBA32:TextureImporterFormat.ASTC_6x6;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene(Base);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");sc=EditorSceneManager.OpenScene(Main);
        var col=Map("SeatedClay",false);var bare=Map("BareClay",false);var lots=Map("KilnLots",true);var manager=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();var report=new List<string>();
        int tier=0; foreach(var (shortName,longName,offset) in new[]{("Low","LOWER",new Vector2(0,0)),("Mid","MIDDLE",new Vector2(9,11)),("Top","UPPER",new Vector2(19,22))}){
            var roof=GameObject.Find("R35 exterior").transform.Find("Roof"+shortName+"__Tile").GetComponent<MeshRenderer>();var subs=roof.sharedMaterials;if(subs.Length!=2)throw new Exception(shortName);
            var patches=manager.patches.Where(p=>p.name.StartsWith(longName)).ToList();if(patches.Count==0)throw new Exception("no roof patches");
            foreach(bool raised in new[]{false,true}){
                var src=raised?patches[0].sharedMaterial:subs[0];var m=new Material(src);
                var sh=Shader.Find("VanTu/Kiln/"+(raised?"Relief":"Field"));if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("kiln shader");
                m.shader=sh;m.SetTexture("_BaseMap",col);m.SetTextureOffset("_BaseMap",offset);m.SetTexture("_BareFace",bare);m.SetTexture("_KilnMap",lots);m.SetFloat("_Metallic",0);m.DisableKeyword("_METALLICSPECGLOSSMAP");
                AssetDatabase.CreateAsset(m,Dir+shortName+(raised?" patches":" skin")+".mat");
                if(raised){foreach(var p in patches)p.sharedMaterial=m;}else{subs[0]=m;roof.sharedMaterials=subs;}
            }
            report.Add(shortName+" "+roof.name+" patches="+patches.Count+" seed="+offset);tier++;
        }
        if(tier!=3||manager.patches.Length!=10)throw new Exception("unexpected tiers");
        EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/modules.txt"),report);
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void EdgeFinish(){
        var sc=EditorSceneManager.OpenScene(Main);var roof=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Single(m=>m.enabled&&m.name=="RoofLow__Burnt");
        var sh=Shader.Find("VanTu/Kiln/Grazing ceramic");if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("edge shader");
        var old=AssetDatabase.LoadAssetAtPath<Material>("Assets/R35/Burnt.mat");var m=new Material(old);m.shader=sh;
        string p=Dir+"BedNormals.png";File.Copy(Path.Combine(Root,"Models/BedNormals.png"),p,true);AssetDatabase.ImportAsset(p);
        var imp=(TextureImporter)AssetImporter.GetAtPath(p);imp.sRGBTexture=false;imp.alphaSource=TextureImporterAlphaSource.None;imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Bilinear;imp.mipmapEnabled=true;
        var a=imp.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.maxTextureSize=64;a.format=TextureImporterFormat.RGB24;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();
        m.SetTexture("_Bed",AssetDatabase.LoadAssetAtPath<Texture2D>(p));AssetDatabase.CreateAsset(m,Dir+"Grazing ceramic.mat");roof.sharedMaterial=m;EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        var pipeline=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/ArrivalMP1/ApproachPipeline.asset");if(!pipeline)throw new Exception("MP1 pipeline missing");
        GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;AssetDatabase.SaveAssets();
        foreach(var key in new[]{"Field","Relief","Grazing ceramic"})if(ShaderUtil.ShaderHasError(Shader.Find("VanTu/Kiln/"+key)))throw new Exception("shader compile "+key);
        var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.Android.bundleVersionCode=10;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Kiln_v10_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors>0)throw new Exception("APK");
    }
}



