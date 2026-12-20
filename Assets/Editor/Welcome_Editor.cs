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
public static class WelcomeEditor{
    public const string Dir="Assets/WelcomeStudy/",Main=Dir+"WestWelcome.unity",Base="Assets/SouthCourtStudy/Entrance.unity",East="Assets/EastHall/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_WELCOME");
    [Serializable] public class BoxRec{public string name;public float x,X,y,Y,z,Z;}
    [Serializable] public class Layout{public BoxRec[] boxes;}
    static GameObject Find(Scene sc,string name)=>sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==name).gameObject;
    static void Import(Transform parent){
        using var b=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules/exterior.meshbin")));int batches=b.ReadInt32();
        for(int batch=0;batch<batches;batch++){
            string name=Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32()));int nv=b.ReadInt32(),ni=b.ReadInt32();
            var vs=new Vector3[nv];var ns=new Vector3[nv];var st=new Vector2[nv];var ix=new int[ni];
            for(int i=0;i<nv;i++){float x=b.ReadSingle(),y=b.ReadSingle(),z=b.ReadSingle(),a=b.ReadSingle(),c=b.ReadSingle(),d=b.ReadSingle();vs[i]=new(x,z,y-148);ns[i]=new(a,d,c);st[i]=new(b.ReadSingle(),b.ReadSingle());}
            for(int i=0;i<ni;i+=3){ix[i]=b.ReadInt32();ix[i+2]=b.ReadInt32();ix[i+1]=b.ReadInt32();}
            var m=new Mesh{name=name,indexFormat=nv>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16,vertices=vs,normals=ns,uv=st,triangles=ix};m.RecalculateTangents();m.RecalculateBounds();
            if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception("tangent "+name);
            string key=name.Split(new[]{"__"},StringSplitOptions.None)[1],path=key switch{"Lime"=>"Assets/AncestorStudy/Limewash.mat","Brick"=>"Assets/AncestorStudy/Court brick.mat","Screen" or "FarScreen"=>"Assets/R36/Terra.mat",_=>"Assets/R36/"+key+".mat"};
            if(key.StartsWith("Map")){
                path=Dir+key+".mat";var rgba=key switch{"MapIvory"=>new Color(.87f,.79f,.60f),"MapRoute"=>new Color(.57f,.21f,.095f),"MapInk"=>new Color(.13f,.22f,.19f),"MapWater"=>new Color(.29f,.47f,.46f),"MapSand"=>new Color(.70f,.60f,.42f),_=>throw new Exception(key)};
                var finish=new Material(Shader.Find("Universal Render Pipeline/Lit"));finish.SetColor("_BaseColor",rgba);finish.SetFloat("_Smoothness",.28f);AssetDatabase.CreateAsset(finish,path);
            }
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat)throw new Exception(path);
            m.UploadMeshData(key!="Ashlar");AssetDatabase.CreateAsset(m,Dir+name+".asset");var o=new GameObject(name);o.transform.SetParent(parent,false);o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterial=mat;if(key=="Ashlar"){o.layer=10;o.AddComponent<MeshCollider>().sharedMesh=m;}
        }if(b.BaseStream.Position!=b.BaseStream.Length)throw new Exception("trailing mesh data");
        var layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Path.Combine(Root,"Reports/layout.json")));
        foreach(var b0 in layout.boxes){var o=new GameObject(b0.name);o.layer=10;o.transform.SetParent(parent,false);o.transform.position=new((b0.x+b0.X)/2,(b0.z+b0.Z)/2,(b0.y+b0.Y)/2-148);o.AddComponent<BoxCollider>().size=new(b0.X-b0.x,b0.Z-b0.z,b0.Y-b0.y);}
    }
    public static void Prepare(){
        var scene=EditorSceneManager.OpenScene(Base);if(!EditorSceneManager.SaveScene(scene,Main,true))throw new Exception("scene copy");scene=EditorSceneManager.OpenScene(Main);
        var sc=UnityEngine.Object.FindAnyObjectByType<EntranceComparison>();if(sc.mode!=1)throw new Exception("expected SC1 B");sc.enabled=false;
        var root=new GameObject("WP1 | welcome court review");var sw=root.AddComponent<WelcomeComparison>();
        sw.originalBody=Find(scene,"WELCOME__Lime").GetComponent<MeshRenderer>();sw.originalContact=Find(scene,"contact WELCOME service body").GetComponent<Collider>();
        sw.porch=new GameObject("WP1 | walkable welcome porch");sw.porch.transform.SetParent(root.transform,false);Import(sw.porch.transform);sw.Select(1);
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        var pipe=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/ArrivalMP1/ApproachPipeline.asset");if(!pipe)throw new Exception("pipeline");UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=pipe;QualitySettings.renderPipeline=pipe;
        var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự · Hiên đón khách";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.welcome");PlayerSettings.Android.bundleVersionCode=1;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_WestWelcome_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded||rep.totalErrors>0)throw new Exception("APK");
    }
}


