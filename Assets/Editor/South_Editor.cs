using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
public static class SouthEditor{
    public const string Dir="Assets/SouthCourtStudy/",Main=Dir+"Entrance.unity",Base="Assets/KilnRoof/KilnWalk.unity",East="Assets/EastHall/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_SOUTH");
    [Serializable] public class BoxRec{public string name;public float x,y,w,depth,h;}
    [Serializable] public class Layout{public BoxRec[] boxes;}
    static GameObject Find(Scene sc,string name)=>sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==name).gameObject;
    static void Import(Transform parent){
        using var b=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/front.bin")));int batches=b.ReadInt32();
        for(int batch=0;batch<batches;batch++){
            string name=Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32()));int nv=b.ReadInt32(),ni=b.ReadInt32();
            var vs=new Vector3[nv];var ns=new Vector3[nv];var st=new Vector2[nv];var ix=new int[ni];
            for(int i=0;i<nv;i++){float x=b.ReadSingle(),y=b.ReadSingle(),z=b.ReadSingle(),a=b.ReadSingle(),c=b.ReadSingle(),d=b.ReadSingle();vs[i]=new(x,z,y-148);ns[i]=new(a,d,c);st[i]=new(b.ReadSingle(),b.ReadSingle());}
            for(int i=0;i<ni;i+=3){ix[i]=b.ReadInt32();ix[i+2]=b.ReadInt32();ix[i+1]=b.ReadInt32();}
            var m=new Mesh{name=name,indexFormat=nv>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16,vertices=vs,normals=ns,uv=st,triangles=ix};m.RecalculateTangents();m.RecalculateBounds();
            if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception("tangent "+name);
            string key=name.Split(new[]{"__"},StringSplitOptions.None)[1],path=key switch{"Lime"=>"Assets/AncestorStudy/Limewash.mat","Brick"=>"Assets/AncestorStudy/Court brick.mat","Screen" or "FarScreen"=>"Assets/R36/Terra.mat",_=>"Assets/R36/"+key+".mat"};
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat)throw new Exception(path);
            m.UploadMeshData(true);AssetDatabase.CreateAsset(m,Dir+name+".asset");var o=new GameObject(name);o.transform.SetParent(parent,false);o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }if(b.BaseStream.Position!=b.BaseStream.Length)throw new Exception("trailing mesh data");
        foreach(var (wing,x) in new[]{("West",-27.8f),("East",27.8f)}){
            var close=parent.Find("SC1_"+wing+"__Screen");var far=parent.Find("SC1_"+wing+"__FarScreen");
            var o=new GameObject("SC1 | "+wing+" openwork");o.transform.SetParent(parent,false);close.SetParent(o.transform,true);far.SetParent(o.transform,true);
            var lod=o.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.43f,new Renderer[]{close.GetComponent<Renderer>()}),new LOD(0,new Renderer[]{far.GetComponent<Renderer>()})});lod.localReferencePoint=new(x,1.13f,-128);lod.size=24;lod.fadeMode=LODFadeMode.None;
        }
        var layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Path.Combine(Root,"Reports/layout.json")));foreach(var rec in layout.boxes){var o=new GameObject(rec.name);o.layer=10;o.transform.SetParent(parent,false);o.transform.position=new(rec.x,rec.h/2,rec.y-148);o.AddComponent<BoxCollider>().size=new(rec.w,rec.h,rec.depth);}
    }
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene(Base);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");sc=EditorSceneManager.OpenScene(Main);
        var root=new GameObject("SC1 | south entrance trial");var swap=root.AddComponent<EntranceComparison>();
        swap.originalGate=new[]{"Clay","Timber","Granite"}.Select(k=>(Renderer)Find(sc,"GATE__"+k).GetComponent<MeshRenderer>()).ToArray();
        if(swap.originalGate.Any(m=>!m.enabled))throw new Exception("unexpected gate state");
        swap.originalPiers=sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<BoxCollider>()).Where(o=>o.name.StartsWith("contact Tam quan pier")).Cast<Collider>().ToArray();
        if(swap.originalPiers.Length!=4)throw new Exception("piers");
        swap.wings=new GameObject("SC1 | two garden wings");swap.wings.transform.SetParent(root.transform,false);Import(swap.wings.transform);
        var variant=EditorSceneManager.OpenScene("Assets/GateReview/Proposal.unity",OpenSceneMode.Additive);
        var gate=Find(variant,"G1 | timber gate under review");SceneManager.MoveGameObjectToScene(gate,sc);gate.transform.SetParent(root.transform,false);swap.alternativeGate=gate;
        var shell=Find(variant,"GATE__Clay");var obj=new GameObject("G1 lined roof");obj.transform.SetParent(gate.transform,false);obj.transform.position=shell.transform.position;obj.transform.rotation=shell.transform.rotation;obj.transform.localScale=shell.transform.lossyScale;
        obj.AddComponent<MeshFilter>().sharedMesh=shell.GetComponent<MeshFilter>().sharedMesh;obj.AddComponent<MeshRenderer>().sharedMaterials=shell.GetComponent<MeshRenderer>().sharedMaterials;
        foreach(var source in swap.originalPiers){var pi=Find(variant,source.name).GetComponent<BoxCollider>();var o=new GameObject("G1 plinth contact");o.transform.SetParent(gate.transform,false);o.transform.position=pi.transform.position;o.layer=pi.gameObject.layer;var box=o.AddComponent<BoxCollider>();box.size=pi.size;box.center=pi.center;}
        EditorSceneManager.CloseScene(variant,true);swap.Select(1);EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Finish(){
        var sc=EditorSceneManager.OpenScene(Main);var swap=UnityEngine.Object.FindAnyObjectByType<EntranceComparison>();var sh=Shader.Find("VanTu/Study/Court wall lime");
        if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("plaster shader");
        var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/AncestorStudy/Limewash.mat");var m=new Material(source);m.shader=sh;AssetDatabase.CreateAsset(m,Dir+"Wall lime.mat");
        var faces=swap.wings.GetComponentsInChildren<MeshRenderer>().Where(o=>o.name.EndsWith("__Lime")).ToArray();if(faces.Length!=2)throw new Exception("wall count");foreach(var o in faces)o.sharedMaterial=m;
        EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        var pipe=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/ArrivalMP1/ApproachPipeline.asset");if(!pipe)throw new Exception("pipeline");UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=pipe;QualitySettings.renderPipeline=pipe;
        var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự · Sân đón tiếp";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.southcourt");PlayerSettings.Android.bundleVersionCode=1;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_SouthCourt_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors>0)throw new Exception("APK");
    }
}


