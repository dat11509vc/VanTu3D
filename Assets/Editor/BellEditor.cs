using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using VanTu.UX00R02B;
public static partial class BellEditor {
    public const string Dir="Assets/BellStudy/",Base="Assets/LotusPond/LotusWalk.unity",Main=Dir+"BellCourt.unity",Near="Assets/EastHall/D2Craft.unity";
    public static string Root=>Environment.GetEnvironmentVariable("BELL_ROOT");
    static Texture2D Map(string key,bool normal){
        string dst=Dir+key+".png";File.Copy(Path.Combine(Root,"Modules/"+key+".png"),dst,true);AssetDatabase.ImportAsset(dst);var im=(TextureImporter)AssetImporter.GetAtPath(dst);
        im.sRGBTexture=!normal;im.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;im.mipmapEnabled=true;im.anisoLevel=4;im.wrapMode=TextureWrapMode.Repeat;
        var a=im.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.format=TextureImporterFormat.ASTC_6x6;im.SetPlatformTextureSettings(a);im.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
    }
    static void Pieces(Transform root,string file,Material pavers){
        using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules/"+file)));
        int batches=rd.ReadInt32();for(int j=0;j<batches;j++){
            var name=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int vc=rd.ReadInt32(),ic=rd.ReadInt32();var v=new Vector3[vc];var n=new Vector3[vc];var st=new Vector2[vc];var ix=new int[ic];
            for(int i=0;i<vc;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();v[i]=new(x,z,y-148);n[i]=new(a,c,b);st[i]=new(rd.ReadSingle(),rd.ReadSingle());}
            for(int i=0;i<ic;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
            var mesh=new Mesh{name=name,indexFormat=vc>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=n,uv=st,triangles=ix};mesh.RecalculateBounds();mesh.RecalculateTangents();if(mesh.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(name+" tangent");
            mesh.UploadMeshData(true);AssetDatabase.CreateAsset(mesh,Dir+name+".asset");var o=new GameObject(name);o.transform.SetParent(root,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;
            string key=name.Split(new[]{"__"},StringSplitOptions.None)[1];string path=key switch{"Boards"=>"Assets/RoofCourses/Lining.mat","Ceramic"=>"Assets/RoofCourses/Ceramic.mat","Bands"=>"Assets/R36/Brass.mat","Cord"=>"Assets/R36/Deepwood.mat",_=>"Assets/R36/"+key+".mat"};
            var mat=key=="Cast"?pavers:AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat)throw new Exception(path);o.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("unexpected data");
    }
    static void Box(Transform p,string name,Vector3 loc,Vector3 size){var o=new GameObject(name);o.transform.SetParent(p,false);o.transform.position=loc;o.layer=10;o.AddComponent<BoxCollider>().size=size;}
    public const string Pond="Assets/LotusPond/LotusDetail.unity";
    public static void Prepare(){
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var scene=EditorSceneManager.OpenScene(Base);
        var root=new GameObject("GChu1 | bell pavilion study");var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        foreach(var k in new[]{"Clay","Timber","Granite"})GameObject.Find("BELL__"+k).GetComponent<MeshRenderer>().enabled=false;
        var old=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(o=>o.name.StartsWith("contact BELL ")).ToArray();if(old.Length!=7)throw new Exception("old BELL records");foreach(var b in old)b.enabled=false;
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.SetTexture("_BaseMap",Map("Casting",false));mat.SetTexture("_BumpMap",Map("CastNormal",true));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_Metallic",.55f);mat.SetFloat("_Smoothness",.49f);AssetDatabase.CreateAsset(mat,Dir+"Cast bell.mat");
        Pieces(root.transform,"skins.bin",mat);Pieces(root.transform,"exterior.meshbin",mat);
        foreach(var k in new[]{"BellCraft__Ashlar","BellCraft__Granite","BellCraft__Timber","BellCraft__Honey","BellSkin__Cast","BellCraft__Brass"}){
            var o=root.transform.Find(k).gameObject;o.layer=10;o.AddComponent<MeshCollider>().sharedMesh=o.GetComponent<MeshFilter>().sharedMesh;
        }
        app.actor.enabled=false;app.actor.transform.position=new Vector3(-59,.032f,-55f);app.actor.enabled=true;Physics.SyncTransforms();
        EditorSceneManager.SaveScene(scene,Main);SetScenes();AssetDatabase.SaveAssets();
    }
    static void SetScenes(){EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Near,true),new EditorBuildSettingsScene(Pond,true)};}
    public static void FinishWater(){
        var scene=EditorSceneManager.OpenScene(Main);var o=GameObject.Find("Pond__Water");var mat=new Material(o.GetComponent<MeshRenderer>().sharedMaterial);
        var tex=Map("Horizon",false);var im=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));im.wrapModeV=TextureWrapMode.Clamp;im.SaveAndReimport();mat.SetTexture("_Horizon",tex);
        AssetDatabase.CreateAsset(mat,Dir+"Pond at bell court.mat");o.GetComponent<MeshRenderer>().sharedMaterial=mat;EditorSceneManager.SaveScene(scene);
        string cubePath=Dir+"Canopy.exr";File.Copy(Path.Combine(Root,"Modules/Canopy.exr"),cubePath,true);AssetDatabase.ImportAsset(cubePath);var ti=(TextureImporter)AssetImporter.GetAtPath(cubePath);
        ti.textureShape=TextureImporterShape.TextureCube;ti.generateCubemap=TextureImporterGenerateCubemap.Cylindrical;var settings=new TextureImporterSettings();ti.ReadTextureSettings(settings);settings.cubemapConvolution=TextureImporterCubemapConvolution.Specular;ti.SetTextureSettings(settings);ti.sRGBTexture=false;ti.mipmapEnabled=true;ti.maxTextureSize=128;var android=ti.GetPlatformTextureSettings("Android");android.name="Android";android.overridden=true;android.maxTextureSize=128;android.format=TextureImporterFormat.RGBAHalf;ti.SetPlatformTextureSettings(android);ti.SaveAndReimport();
        var cube=AssetDatabase.LoadAssetAtPath<Cubemap>(cubePath);if(!cube||cube.mipmapCount<5)throw new Exception("cast probe");
        var sh=Shader.Find("VanTu/Study/Cast pavilion bronze");if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("Casting shader");
        var cast=GameObject.Find("BellSkin__Cast").GetComponent<MeshRenderer>().sharedMaterial;cast.shader=sh;cast.SetTexture("_Canopy",cube);cast.SetFloat("_BumpScale",.85f);EditorUtility.SetDirty(cast);
        EditorSceneManager.SaveScene(scene,Main);SetScenes();AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(Near,true)).Union(AssetDatabase.GetDependencies(Pond,true)));
    }
    public static void Build(){
        const string id="com.vantu.mp1.bellstudy";var t=NamedBuildTarget.Android;EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Near,true),new EditorBuildSettingsScene(Pond,true)};PlayerSettings.productName="Vân Tự · Gác chuông";PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.Android.bundleVersionCode=1;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,Near,Pond},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_BellCourt_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/android.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings);if(result.result!=BuildResult.Succeeded)throw new Exception("APK");
    }
}
