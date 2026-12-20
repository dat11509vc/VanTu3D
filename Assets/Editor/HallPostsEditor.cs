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
public static partial class HallPostsEditor {
    public const string Base="Assets/EastLinks/MP1Walk.unity",Dir="Assets/HallPosts/",Main=Dir+"MP1Visit.unity",East="Assets/EastDaylight/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_HALL_POSTS");
    static GameObject Item(UnityEngine.SceneManagement.Scene sc,string name)=>sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==name).gameObject;
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene(Base);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");sc=EditorSceneManager.OpenScene(Main);
        using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/contact.bin")));
        int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var ix=new int[ni];
        for(int i=0;i<nv;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle();v[i]=new(x,z,y-148);}
        for(int i=0;i<ni;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
        if(rd.BaseStream.Position!=rd.BaseStream.Length||nv!=1152||ni!=6696)throw new Exception("contact geometry "+nv+" "+ni);
        var mesh=new Mesh{name="Interior posts collision",vertices=v,triangles=ix};mesh.RecalculateBounds();
        string path=Dir+"Interior posts collision.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
        var obj=new GameObject("MP1 | 18 interior post contacts");obj.layer=10;obj.AddComponent<MeshCollider>().sharedMesh=mesh;Physics.SyncTransforms();
        EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        EditorBuildSettings.scenes=new[]{Main,East,Pond}.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        var pipeline=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/ArrivalMP1/ApproachPipeline.asset");if(!pipeline)throw new Exception("MP1 pipeline missing");
        GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;AssetDatabase.SaveAssets();
        foreach(var key in new[]{"Field","Relief","Grazing ceramic"})if(ShaderUtil.ShaderHasError(Shader.Find("VanTu/Kiln/"+key)))throw new Exception("shader compile "+key);
        var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.Android.bundleVersionCode=16;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_HallPosts_v16_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors>0)throw new Exception("APK");
    }
}






