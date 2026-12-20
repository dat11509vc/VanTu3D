using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
public static partial class HallLight {
    const string East="Assets/EastHall/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene(Base);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");sc=EditorSceneManager.OpenScene(Main);
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var root=new GameObject("Neutral daylight trial | 186m");var lab=root.AddComponent<HallLightSwitch>();
        var shader=Shader.Find("VanTu/Lab/Static diffuse from hall");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("receiver shader");
        Material Surface(Shader sh,string name){var m=new Material(sh);m.color=new Color(.66f,.60f,.49f);m.SetFloat("_Smoothness",.13f);AssetDatabase.CreateAsset(m,Dir+name+".mat");return m;}
        lab.native=Surface(Shader.Find("Universal Render Pipeline/Lit"),"Original clay");lab.measured=Surface(shader,"Directional clay");
        lab.gauge=new Renderer[2];
        using(var read=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/gauge.bin")))){
            for(int k=0;k<2;k++){int nv=read.ReadInt32(),ni=read.ReadInt32();var vs=new Vector3[nv];var ns=new Vector3[nv];var cols=new Color[nv];var ids=new int[ni];Vector3 Triple()=>new(read.ReadSingle(),read.ReadSingle(),read.ReadSingle());
                for(int i=0;i<nv;i++){vs[i]=Triple();ns[i]=Triple();var c=Triple();cols[i]=new(c.x,c.y,c.z,1);}
                for(int i=0;i<ni;i++)ids[i]=read.ReadInt32();
                string tag=k==0?"Folded gauge":"Portable support";var mesh=new Mesh{name=tag,vertices=vs,normals=ns,colors=cols,triangles=ids};mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Dir+tag+".asset");
                var o=new GameObject(tag);o.transform.SetParent(root.transform);o.transform.position=new(0,6,38);o.layer=10;o.AddComponent<MeshFilter>().sharedMesh=mesh;
                o.AddComponent<MeshCollider>().sharedMesh=mesh;lab.gauge[k]=o.AddComponent<MeshRenderer>();
            }
            if(read.BaseStream.Position!=read.BaseStream.Length)throw new Exception("extra mesh data");
        }
        var source=new GameObject("Temporary raking light");source.transform.SetParent(root.transform);source.transform.position=new(-2.85f,8.50f,34.1f);
        source.transform.LookAt(new Vector3(0,5.85f,37.98f));var l=source.AddComponent<Light>();l.type=LightType.Spot;l.color=new Color(1,.93f,.83f);l.intensity=15;l.range=8.2f;l.spotAngle=44;l.innerSpotAngle=24;l.shadows=LightShadows.Soft;lab.sideLight=l;
        lab.Select(0);app.actor.enabled=false;app.actor.transform.position=new(0,3.69f,23.5f);app.actor.enabled=true;
        Physics.SyncTransforms();EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        var urp=(UniversalRenderPipelineAsset)app.proofPipeline;
        File.WriteAllText(Path.Combine(Root,"Reports/light.txt"),$"spot cone 44 inner 24 range 8.2 intensity 15. Additional mode {urp.additionalLightsRenderingMode} shadow support {urp.supportsAdditionalLightShadows} main shadow {urp.supportsMainLightShadows}.\nWorld lamp {l.transform.position} direction {l.transform.forward}. Spawn {app.actor.transform.position}.");
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void ConfigureShadows(){
        var sc=EditorSceneManager.OpenScene(Main);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var source=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/ArrivalMP1/ApproachPipeline.asset");
        string path=Dir+"One spot.asset";var clone=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        if(!clone){clone=UnityEngine.Object.Instantiate(source);AssetDatabase.CreateAsset(clone,path);}
        var settings=new SerializedObject(clone);settings.FindProperty("m_AdditionalLightShadowsSupported").boolValue=true;
        settings.FindProperty("m_AdditionalLightsShadowmapResolution").intValue=512;settings.ApplyModifiedPropertiesWithoutUndo();
        app.proofPipeline=clone;var shadows=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();shadows.settings=clone;
        var light=UnityEngine.Object.FindAnyObjectByType<HallLightSwitch>().sideLight;light.shadows=LightShadows.Hard;light.shadowBias=.025f;light.shadowNormalBias=.09f;
        EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        if(!clone.supportsAdditionalLightShadows||source.supportsAdditionalLightShadows)throw new Exception("pipeline isolation");
        File.AppendAllText(Path.Combine(Root,"Reports/light.txt"),"\nStudy pipeline: additional shadow atlas 512, hard spot shadows. Baseline pipeline unchanged.");
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        if(ShaderUtil.ShaderHasError(Shader.Find("VanTu/Lab/Static diffuse from hall")))throw new Exception("Invalid lab shader");
        var scenes=new[]{Main,East,Pond};EditorBuildSettings.scenes=scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự · Ánh sáng nội điện";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.thresholdlight");PlayerSettings.Android.bundleVersionCode=1;
        PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Dir+"One spot.asset");var oldDefault=GraphicsSettings.defaultRenderPipeline;var oldQ=QualitySettings.renderPipeline;
        try{GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_ThresholdLight_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/android.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded)throw new Exception("APK");}finally{GraphicsSettings.defaultRenderPipeline=oldDefault;QualitySettings.renderPipeline=oldQ;AssetDatabase.SaveAssets();}
    }
}


