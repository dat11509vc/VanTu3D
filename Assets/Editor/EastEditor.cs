using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;
public static class EastEditor {
    public const string Main="Assets/EastHall/WalkEast.unity",Detail="Assets/EastHall/D2Craft.unity";
    public static string Root=>Environment.GetEnvironmentVariable("EAST_ROOT");
    static void ReadParts(GameObject root,bool near){
        using(var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,near?"Models/D2-mobile.bin":"Models/D2-far.bin")))){
            int count=rd.ReadInt32();for(int j=0;j<count;j++){
                string label=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int nv=rd.ReadInt32(),ni=rd.ReadInt32();
                var pts=new Vector3[nv];var normals=new Vector3[nv];var uv=new Vector2[nv];var indices=new int[ni];
                for(int i=0;i<nv;i++){
                    pts[i]=new Vector3(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());normals[i]=new Vector3(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());uv[i]=new Vector2(rd.ReadSingle(),rd.ReadSingle());}
                for(int i=0;i<ni;i++)indices[i]=rd.ReadInt32();
                var mesh=new Mesh{name=label,indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=pts,normals=normals,uv=uv,triangles=indices};mesh.RecalculateTangents();mesh.RecalculateBounds();
                if(mesh.tangents.Any(q=>!float.IsFinite(q.x+q.y+q.z+q.w)))throw new Exception("Tangent "+label);
                mesh.UploadMeshData(true);AssetDatabase.CreateAsset(mesh,"Assets/EastHall/Geo/"+label+".asset");
                var o=new GameObject(label);o.transform.SetParent(root.transform,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;
                var mat=AssetDatabase.LoadAssetAtPath<Material>((near?"Assets/EastHall/Finish/":"Assets/EastHall/FarFinish/")+label.Split(new[]{"__"},StringSplitOptions.None)[1]+".mat");
                if(!mat||!mat.GetTexture("_BaseMap"))throw new Exception("Material "+label);
                o.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
        }
    }
    static void FarFinish(){
        const string dir="Assets/EastHall/FarFinish/";
        foreach(var f in Directory.GetFiles(dir,"*.png")){
            var path=f.Replace((char)92,'/');var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.sRGBTexture=path.EndsWith("Albedo.png");
            imp.textureType=path.EndsWith("Normal.png")?TextureImporterType.NormalMap:TextureImporterType.Default;
            imp.mipmapEnabled=true;imp.isReadable=false;imp.maxTextureSize=256;imp.filterMode=FilterMode.Trilinear;
            var a=imp.GetPlatformTextureSettings("Android");a.overridden=true;a.name="Android";a.format=TextureImporterFormat.ASTC_6x6;a.maxTextureSize=256;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();
        }
        foreach(var key in new[]{"Plaster","RoofFar","Ridge","Wood","Stone"}){
            var src=AssetDatabase.LoadAssetAtPath<Material>("Assets/EastHall/Finish/"+key+".mat");var mat=new Material(src);
            foreach(var prop in mat.GetTexturePropertyNames()){
                var tex=mat.GetTexture(prop);if(!tex)continue;var p=AssetDatabase.GetAssetPath(tex);
                if(!p.StartsWith("Assets/EastHall/Textures/"))continue;var small=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+Path.GetFileName(p));if(!small)throw new Exception(p);mat.SetTexture(prop,small);
            }
            AssetDatabase.CreateAsset(mat,dir+key+".mat");
        }
    }
    public static void Prepare(){
        var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=new GameObject("A1-03 | mobile to MP1");
        root.transform.position=new Vector3(55,.9f,-24.5f);
        ReadParts(root,true);
        root.SetActive(false);EditorSceneManager.SaveScene(s,Detail);
        s=EditorSceneManager.OpenScene("Assets/ArrivalMP1/Walk.unity");var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        EastDoorCheck.Probe("before");s=EditorSceneManager.OpenScene("Assets/ArrivalMP1/Walk.unity");app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var manager=new GameObject("East court | deputy residency");var stream=manager.AddComponent<EastHallStream>();
        stream.observer=app.actor.transform;stream.proxy=GameObject.Find("MP1 | arrival review").GetComponentsInChildren<MeshRenderer>().Where(m=>m.name.StartsWith("D2-R1__")).Cast<Renderer>().ToArray();
        if(stream.proxy.Length!=3)throw new Exception("Incorrect MP1 proxy");
        foreach(var rr in stream.proxy){rr.enabled=false;rr.sharedMaterials=Array.Empty<Material>();rr.GetComponent<MeshFilter>().sharedMesh=null;}
        FarFinish();var far=new GameObject("D2-R1 | distance shell");far.transform.position=new Vector3(55,.9f,-24.5f);ReadParts(far,false);
        stream.proxy=far.GetComponentsInChildren<MeshRenderer>().Cast<Renderer>().ToArray();
        stream.display=manager.AddComponent<LODGroup>();stream.display.fadeMode=LODFadeMode.CrossFade;stream.display.animateCrossFading=true;stream.display.enabled=false;
        EastDoorCheck.Add(manager.transform);LinkWalk(manager.transform);EditorSceneManager.SaveScene(s,Main);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Detail,true)};AssetDatabase.SaveAssets();
        EastDoorCheck.Probe("after");
        File.WriteAllLines(Path.Combine(Root,"Reports/main-deps.txt"),AssetDatabase.GetDependencies(Main,true));File.WriteAllLines(Path.Combine(Root,"Reports/near-deps.txt"),AssetDatabase.GetDependencies(Detail,true));
    }
    static void LinkWalk(Transform owner){
        // In Blender plan space this joins crosswalk y=101 to the existing lowest tread at y=114.20.
        var points=new[]{new Vector3(53.6f,0,-47),new Vector3(56.4f,0,-47),new Vector3(53.6f,0,-36.5f),new Vector3(56.4f,0,-36.5f),new Vector3(52,0,-33.8f),new Vector3(58,0,-33.8f)};
        var mesh=new Mesh{name="East approach stone"};mesh.vertices=points;mesh.uv=points.Select(v=>new Vector2(v.x/2.8f,(v.z+148)/3.2f)).ToArray();
        mesh.triangles=new[]{0,2,1,1,2,3,2,4,3,3,4,5};mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,"Assets/EastHall/East approach stone.asset");
        var obj=new GameObject("East court | path to the six treads");obj.transform.SetParent(owner,false);obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/ArrivalMP1/Paving.mat");
    }
    public static void Apk(){
        const string dst="Builds/VanTu_MP1_East_ARM64.apk";EditorSceneManager.OpenScene(Main);var t=NamedBuildTarget.Android;
        PlayerSettings.Android.bundleVersionCode=2;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle=false;
        var sum=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,Detail},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,dst)}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),sum.result+" errors="+sum.totalErrors+" warnings="+sum.totalWarnings+" duration="+sum.totalTime);if(sum.result!=BuildResult.Succeeded)throw new Exception("Android build failed");
    }
}





