using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
public static partial class PondEditor {
    public const string Detail=Dir+"LotusDetail.unity";
    static Texture2D Map(string name,bool linear,bool alpha=false){
        string path=Dir+name+".png";File.Copy(Path.Combine(Root,"Models/"+name+".png"),path,true);AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.sRGBTexture=!linear;imp.alphaSource=alpha?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;imp.mipmapEnabled=true;imp.alphaIsTransparency=false;imp.wrapMode=name=="Waterbed"?TextureWrapMode.Clamp:TextureWrapMode.Repeat;imp.anisoLevel=3;if(name=="Horizon"){imp.wrapModeU=TextureWrapMode.Repeat;imp.wrapModeV=TextureWrapMode.Clamp;}
        var a=imp.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.format=TextureImporterFormat.ASTC_6x6;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Dictionary<string,Mesh> Read(string file){
        var result=new Dictionary<string,Mesh>();using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/"+file)));int count=rd.ReadInt32();
        for(int j=0;j<count;j++){
            string key=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var st=new Vector2[nv];var ix=new int[ni];
            for(int i=0;i<nv;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();v[i]=new(x,z,y-148);n[i]=new(a,c,b);st[i]=new(rd.ReadSingle(),rd.ReadSingle());}
            for(int i=0;i<ni;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
            var m=new Mesh{name=key,indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=n,uv=st,triangles=ix};m.RecalculateBounds();m.RecalculateTangents();if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(key);
            m.UploadMeshData(true);AssetDatabase.CreateAsset(m,Dir+key+".asset");result.Add(key,m);
        }
        if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("trailing input");return result;
    }
    static MeshRenderer Add(Transform root,Mesh m,Material mat,string name){var o=new GameObject(name);o.transform.SetParent(root,false);o.AddComponent<MeshFilter>().sharedMesh=m;var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;return mr;}
    public static void Prepare(){
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(Base);
        var shader=Shader.Find("VanTu/MP1/Lotus water");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Water shader");
        var sky=Map("Horizon",false);
        var water=new Material(shader);water.SetTexture("_Waves",Map("Ripple",true));water.SetTexture("_Bed",Map("Waterbed",true,true));water.SetTexture("_Horizon",sky);AssetDatabase.CreateAsset(water,Dir+"Quiet water.mat");
        var waterObject=GameObject.Find("Pond__Water");waterObject.GetComponent<MeshRenderer>().sharedMaterial=water;
        var original=GameObject.Find("Pond__Granite");var collider=original.GetComponent<MeshCollider>();if(!collider||!collider.enabled||collider.sharedMesh!=original.GetComponent<MeshFilter>().sharedMesh)throw new Exception("Unexpected shoreline collider");
        var root=new GameObject("MP1 | lotus pond");var stone=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/ArrivalMP1/Granite.mat"));stone.SetTexture("_BaseMap",Map("BankStone",false));stone.SetColor("_BaseColor",Color.white);stone.SetFloat("_BumpScale",.19f);stone.SetFloat("_Smoothness",.27f);AssetDatabase.CreateAsset(stone,Dir+"Cut bank.mat");
        var bank=Read("bank.bin")["StoneBank"];if((bank.bounds.center-original.GetComponent<MeshFilter>().sharedMesh.bounds.center).magnitude>.003f||(bank.bounds.extents-original.GetComponent<MeshFilter>().sharedMesh.bounds.extents).magnitude>.003f)throw new Exception("Bank bounds differ");
        original.GetComponent<MeshRenderer>().enabled=false;Add(root.transform,bank,stone,"Stone bank | 128 caps");
        var plantShader=Shader.Find("VanTu/MP1/Backlit lotus");var reflectShader=Shader.Find("VanTu/MP1/Lotus reflection");if(!plantShader||!reflectShader||ShaderUtil.ShaderHasError(plantShader)||ShaderUtil.ShaderHasError(reflectShader))throw new Exception("Botanical shaders");var art=new Material(plantShader);art.SetTexture("_BaseMap",Map("Botanical",false));art.SetFloat("_Cull",0);art.SetFloat("_Smoothness",.25f);AssetDatabase.CreateAsset(art,Dir+"Lotus surfaces.mat");var meshes=Read("Lotus.bin");
        var manager=root.AddComponent<PondResidency>();manager.observer=UnityEngine.Object.FindAnyObjectByType<UXApp>().view.transform;
        manager.distant=meshes.Where(i=>i.Key.EndsWith("_1")).OrderBy(i=>i.Key).Select(i=>Add(root.transform,i.Value,art,i.Key.Substring(0,i.Key.Length-2))).ToArray();
        var rippled=new Material(reflectShader);rippled.SetTexture("_BaseMap",art.GetTexture("_BaseMap"));rippled.SetTexture("_Waves",water.GetTexture("_Waves"));AssetDatabase.CreateAsset(rippled,Dir+"Reflected stems.mat");
        var reflected=new List<MeshRenderer>();foreach(var far in manager.distant){
            var mr=Add(root.transform,far.GetComponent<MeshFilter>().sharedMesh,rippled,"Reflection "+far.name);mr.transform.localScale=new Vector3(1,-1,1);mr.transform.position=new Vector3(0,.012f,0);mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;mr.enabled=false;reflected.Add(mr);
        }
        manager.reflected=reflected.ToArray();EditorSceneManager.SaveScene(sc,Main);
        var detail=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var near=new GameObject("MP1 | lotus detail");
        foreach(var kv in meshes.Where(k=>k.Key.EndsWith("_0")))Add(near.transform,kv.Value,art,kv.Key.Substring(0,kv.Key.Length-2)).enabled=false;
        EditorSceneManager.SaveScene(detail,Detail);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Near,true),new EditorBuildSettingsScene(Detail,true)};AssetDatabase.SaveAssets();
        var main=AssetDatabase.GetDependencies(Main,true);if(main.Any(k=>k.StartsWith(Dir)&&k.EndsWith("_0.asset")))throw new Exception("High meshes referenced at spawn");
        File.WriteAllLines(Path.Combine(Root,"Reports/main-deps.txt"),main);File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),main.Union(AssetDatabase.GetDependencies(Near,true)).Union(AssetDatabase.GetDependencies(Detail,true)));
        File.WriteAllText(Path.Combine(Root,"Reports/import.txt"),"horizon="+sky.graphicsFormat+" mips="+sky.mipmapCount+" bytes_editor="+Profiler.GetRuntimeMemorySizeLong(sky)+" groups="+managerCount(meshes)+" shader_supported="+shader.isSupported);
    }
    static int managerCount(Dictionary<string,Mesh> m)=>m.Count/2;
    public static void Build(){
        EditorSceneManager.OpenScene(Main);var t=NamedBuildTarget.Android;EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Near,true),new EditorBuildSettingsScene(Detail,true)};
        PlayerSettings.Android.bundleVersionCode=6;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var sum=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,Near,Detail},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Lotus_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),sum.result+" errors="+sum.totalErrors+" warnings="+sum.totalWarnings);if(sum.result!=BuildResult.Succeeded)throw new Exception("build failed");
    }
}
