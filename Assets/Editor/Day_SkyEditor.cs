using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using VanTu.UX00R02B;
public static partial class SkyEditor {
    public const string Dir="Assets/CourtyardSky/",Base="Assets/StoneCourt/StoneWalk.unity",Main=Dir+"DayWalk.unity",East="Assets/EastHall/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("DAY_ROOT");
    static Texture2D Map(string name,int max,bool alpha){
        string path=Dir+name+".png";File.Copy(Path.Combine(Root,"Models/"+name+".png"),path,true);AssetDatabase.ImportAsset(path);
        var t=(TextureImporter)AssetImporter.GetAtPath(path);t.sRGBTexture=true;t.mipmapEnabled=true;t.alphaSource=alpha?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;t.alphaIsTransparency=false;t.wrapModeU=TextureWrapMode.Repeat;t.wrapModeV=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;t.npotScale=TextureImporterNPOTScale.ToNearest;t.maxTextureSize=max;
        var a=t.GetPlatformTextureSettings("Android");a.overridden=true;a.name="Android";a.maxTextureSize=max;a.format=TextureImporterFormat.ASTC_6x6;t.SetPlatformTextureSettings(a);t.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    public static void Attach(Camera receiver,Camera source){
        var local=source.GetComponent<Skybox>();if(local&&local.material){if(!receiver.TryGetComponent<Skybox>(out var k))k=receiver.gameObject.AddComponent<Skybox>();k.material=local.material;}
    }
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene(Base);var cam=UnityEngine.Object.FindAnyObjectByType<UXApp>().view;
        var sun=RenderSettings.sun;var dir=-sun.transform.forward;
        if(cam.clearFlags!=CameraClearFlags.SolidColor||Vector3.Angle(dir,new Vector3(-.461373f,.697827f,-.5478803f))>.1f)throw new Exception("v7 background or sun changed");
        var shader=Shader.Find("VanTu/MP1/Courtyard daylight");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("sky shader");
        var material=new Material(shader);material.SetTexture("_Day",Map("MorningMobile",2048,true));material.SetTexture("_Land",Map("FoothillsMobile",2048,true));material.SetVector("_SunDir",dir);AssetDatabase.CreateAsset(material,Dir+"Daylight hemisphere.mat");
        if(!cam.TryGetComponent<Skybox>(out var sky))sky=cam.gameObject.AddComponent<Skybox>();cam.clearFlags=CameraClearFlags.Skybox;sky.material=material;
        var apron=GameObject.Find("Unplayable neutral ground beyond MP1").GetComponent<MeshRenderer>();var grass=new Material(apron.sharedMaterial);
        var sh=Shader.Find("VanTu/MP1/Meadow beyond court");if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("horizon ground");
        grass.shader=sh;grass.SetTexture("_Land",material.GetTexture("_Land"));AssetDatabase.CreateAsset(grass,Dir+"Distant meadow.mat");apron.sharedMaterial=grass;
        EditorSceneManager.SaveScene(sc,Main);AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(Root,"Reports/settings.txt"),"sun direction "+dir.ToString("F6")+" intensity "+sun.intensity+" ambient "+RenderSettings.ambientMode+" eye far "+cam.farClipPlane+" camera local sky");
    }
    public static void Finish(){
        var sc=EditorSceneManager.OpenScene(Main);var water=GameObject.Find("Pond__Water").GetComponent<MeshRenderer>();var mat=new Material(water.sharedMaterial);
        var shader=Shader.Find("VanTu/MP1/Daylit lotus water");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("water");mat.shader=shader;mat.SetTexture("_Horizon",Map("PondHorizon",2048,false));AssetDatabase.CreateAsset(mat,Dir+"Court water.mat");water.sharedMaterial=mat;
        var tex=new Texture2DArray(64,64,5,TextureFormat.RGBAHalf,true,true){name="Timber sky and court",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
        for(int k=0;k<5;k++)for(int m=0;m<tex.mipmapCount;m++)tex.SetPixelData(File.ReadAllBytes(Path.Combine(Root,"Models/Specular/"+k+"-"+m+".half")),m,k);
        tex.Apply(false,true);AssetDatabase.CreateAsset(tex,Dir+"Timber sky.asset");
        var copies=new Dictionary<Material,Material>();var changed=new List<string>();
        foreach(var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
            var mats=mr.sharedMaterials;bool edit=false;for(int i=0;i<mats.Length;i++){
                var old=mats[i];if(!old||old.shader.name!="VanTu/MP1/Timber in reflected daylight")continue;
                if(!copies.TryGetValue(old,out var replacement)){replacement=new Material(old);replacement.SetTexture("_PorchRadiance",tex);AssetDatabase.CreateAsset(replacement,Dir+old.name+".mat");copies[old]=replacement;}
                mats[i]=replacement;edit=true;
            }
            if(edit){mr.sharedMaterials=mats;changed.Add(mr.name);}
        }
        if(copies.Count!=7||changed.Count!=18)throw new Exception("unexpected wood "+copies.Count+"/"+changed.Count);
        File.WriteAllLines(Path.Combine(Root,"Reports/timber.txt"),changed);EditorSceneManager.SaveScene(sc,Main);AssetDatabase.SaveAssets();
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();var target=NamedBuildTarget.Android;
        PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(target,"com.vantu.mp1.arrival");PlayerSettings.Android.bundleVersionCode=8;PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Daylight_v8_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded)throw new Exception("APK");
    }
}
