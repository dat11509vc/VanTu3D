using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
public static class PavingEditor {
    public const string Dir="Assets/CourtPaving/",Main=Dir+"CeremonialWalk.unity",Base="Assets/CourtyardSky/DayWalk.unity",East="Assets/EastHall/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_COURT");
    static Texture2D Map(string key,bool normal,int size){
        string path=Dir+key+size+".png";File.Copy(Path.Combine(Root,"Models",key+".png"),path,true);AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.sRGBTexture=!normal;imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        imp.alphaSource=normal?TextureImporterAlphaSource.None:TextureImporterAlphaSource.FromInput;imp.alphaIsTransparency=false;imp.wrapMode=TextureWrapMode.Repeat;
        imp.mipmapEnabled=true;imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=6;imp.maxTextureSize=size;
        var a=imp.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.maxTextureSize=size;a.format=TextureImporterFormat.ASTC_6x6;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Surface(int size){
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.SetTexture("_BaseMap",Map("DressedSlabs",false,size));m.SetTexture("_BumpMap",Map("SlabNormals",true,size));m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness",1);m.SetFloat("_SmoothnessTextureChannel",1);m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");m.SetFloat("_Metallic",0);m.SetFloat("_BumpScale",.85f);
        string path=Dir+"Worked court "+size+".mat";AssetDatabase.CreateAsset(m,path);return m;
    }
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene(Base);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("Cannot create study scene");sc=EditorSceneManager.OpenScene(Main);
        var o=GameObject.Find("Walks__Paving");var mf=o.GetComponent<MeshFilter>();var mr=o.GetComponent<MeshRenderer>();var original=mr.sharedMaterial;
        if(o.transform.localToWorldMatrix!=Matrix4x4.identity || mr.sharedMaterials.Length!=1 || mf.sharedMesh.name!="WalkGrid")throw new Exception("unexpected pavement source");
        var bounds=mf.sharedMesh.bounds;var m=new Mesh{name="MP1 | hand dressed ceremonial court"};var groups=new[]{new List<int>(),new List<int>()};
        using(var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/paving.bin")))){
            int n=rd.ReadInt32();var v=new Vector3[n*4];var uv=new Vector2[n*4];
            for(int i=0;i<n;i++){int g=rd.ReadInt32(),k=4*i;for(int j=0;j<4;j++){v[k+j]=new(rd.ReadSingle(),0,rd.ReadSingle()-148);uv[k+j]=new(rd.ReadSingle(),rd.ReadSingle());}
                groups[g].AddRange(new[]{k,k+2,k+1,k,k+3,k+2});}
            if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("extra bytes");
            m.vertices=v;m.uv=uv;m.subMeshCount=2;for(int i=0;i<2;i++)m.SetTriangles(groups[i],i);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            if((m.bounds.min-bounds.min).sqrMagnitude>1e-8f||(m.bounds.max-bounds.max).sqrMagnitude>1e-8f||m.normals.Any(q=>q.y<.999f)||m.tangents.Any(q=>!float.IsFinite(q.x+q.y+q.z+q.w)||new Vector3(q.x,q.y,q.z).magnitude<.999f||Math.Abs(q.w)!=1))throw new Exception("invalid paving");
        }
        m.UploadMeshData(true);AssetDatabase.CreateAsset(m,Dir+"Courses.asset");mf.sharedMesh=m;var draft=Surface(1024);mr.sharedMaterials=new[]{original,Surface(2048)};EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void UseMixed(){
        var sc=EditorSceneManager.OpenScene(Main);var mr=GameObject.Find("Walks__Paving").GetComponent<MeshRenderer>();var mats=mr.sharedMaterials;var combo=new Material(AssetDatabase.LoadAssetAtPath<Material>(Dir+"Worked court 2048.mat"));combo.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"SlabNormals1024.png"));AssetDatabase.CreateAsset(combo,Dir+"Worked court mobile.mat");mats[1]=combo;mr.sharedMaterials=mats;EditorSceneManager.SaveScene(sc);
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();var target=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(target,"com.vantu.mp1.arrival");PlayerSettings.Android.bundleVersionCode=9;PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Court_v9_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded)throw new Exception("APK");
    }
}

