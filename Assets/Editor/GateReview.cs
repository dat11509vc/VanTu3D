using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using VanTu.UX00R02B;
public static class GateReview {
    public const string Main="Assets/GateReview/Proposal.unity",Base="Assets/EastHall/WalkEast.unity",Near="Assets/EastHall/D2Craft.unity",Dir="Assets/GateReview/";
    static string Root=>Environment.GetEnvironmentVariable("GATE_ROOT");
    static void ReviewFrames(UXApp app,string label){
        var cam=new GameObject("Gate study inspection").AddComponent<Camera>();cam.CopyFrom(app.view);
        var poses=new (string,Vector3,Vector3,float)[]{("front",new(0,1.65f,-155),new(0,6.5f,-128),29),("threshold",new(1.8f,1.65f,-141),new(0,4.8f,-117),24),("under",new(1.1f,1.65f,-130),new(-3.6f,6,-125.2f),21),("reverse",new(9,1.65f,-108),new(0,5.3f,-128),28),("side",new(18,1.65f,-134),new(2,4.0f,-127),28)};
        foreach(var v in poses){
            cam.transform.position=v.Item2;cam.transform.LookAt(v.Item3);ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,v.Item2.z);
            foreach(bool vert in new[]{false,true}){
                int w=vert?504:896,h=vert?896:504;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/v.Item4/(vert?1:cam.aspect))*Mathf.Rad2Deg;
                var rt=new RenderTexture(w,h,24);rt.Create();cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
                RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);var prev=RenderTexture.active;RenderTexture.active=rt;
                var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Root,"Views/"+label+"_"+v.Item1+(vert?"_port":"_land")+".png"),tex.EncodeToPNG());
                cam.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
            }
        }
        ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,-144);UnityEngine.Object.DestroyImmediate(cam.gameObject);
    }
    static void Pieces(Transform owner){
        using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules/exterior.meshbin")));
        int nc=rd.ReadInt32();for(int j=0;j<nc;j++){
            string name=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int vc=rd.ReadInt32(),ic=rd.ReadInt32();var v=new Vector3[vc];var n=new Vector3[vc];var uv=new Vector2[vc];var ix=new int[ic];
            for(int i=0;i<vc;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();v[i]=new(x,z,y-148);n[i]=new(a,c,b);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());}
            for(int i=0;i<ic;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
            var m=new Mesh{name=name,indexFormat=vc>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=n,uv=uv,triangles=ix};m.RecalculateBounds();m.RecalculateTangents();
            if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(name);
            m.UploadMeshData(true);AssetDatabase.CreateAsset(m,Dir+name+".asset");var g=new GameObject(name);g.transform.SetParent(owner,false);g.AddComponent<MeshFilter>().sharedMesh=m;
            var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/R36/"+name.Split(new[]{"__"},StringSplitOptions.None)[1]+".mat");if(!mat)throw new Exception("missing finish "+name);g.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("Unexpected trailing mesh data");
    }
    static void Deck(){
        var path=Dir+"deck.png";File.Copy(Path.Combine(Root,"Modules/deck.png"),path,true);AssetDatabase.ImportAsset(path);var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.sRGBTexture=true;imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Repeat;var a=imp.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.format=TextureImporterFormat.ASTC_6x6;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();
        var o=GameObject.Find("GATE__Clay");var mf=o.GetComponent<MeshFilter>();var old=mf.sharedMesh;var mesh=UnityEngine.Object.Instantiate(old);mesh.name="Original gate shell | lined soffit";
        var v=mesh.vertices;var ix=mesh.triangles;var clay=new List<int>();var lining=new List<int>();
        for(int i=0;i<ix.Length;i+=3){var n=Vector3.Cross(v[ix[i+1]]-v[ix[i]],v[ix[i+2]]-v[ix[i]]).normalized;var dest=n.y<-.1f?lining:clay;dest.Add(ix[i]);dest.Add(ix[i+1]);dest.Add(ix[i+2]);}
        if(lining.Count==0||clay.Count==0)throw new Exception("Invalid roof partition");
        mesh.subMeshCount=2;mesh.SetTriangles(clay,0);mesh.SetTriangles(lining,1);AssetDatabase.CreateAsset(mesh,Dir+"Gate shell.asset");mf.sharedMesh=mesh;
        var deck=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/ArrivalMP1/Timber.mat"));deck.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));AssetDatabase.CreateAsset(deck,Dir+"Deck.mat");
        var mr=o.GetComponent<MeshRenderer>();mr.sharedMaterials=new[]{mr.sharedMaterial,deck};File.WriteAllText(Path.Combine(Root,"Reports/shell.txt"),"same vertex positions="+old.vertexCount+" top and edge triangles="+clay.Count/3+" underside="+lining.Count/3);
    }
    public static void Prepare(){
        var sc=EditorSceneManager.OpenScene(Base);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();ReviewFrames(app,"mp1");
        var root=new GameObject("G1 | timber gate under review");foreach(string name in new[]{"GATE__Timber","GATE__Granite"}){var o=GameObject.Find(name);o.GetComponent<MeshRenderer>().enabled=false;o.GetComponent<MeshFilter>().sharedMesh=null;}
        Pieces(root.transform);Deck();
        var old=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.name.StartsWith("contact Tam quan pier")).ToArray();
        if(old.Length!=4)throw new Exception("MP1 support count");
        foreach(var b in old){
            var mid=b.bounds.center;var x=mid.x;b.transform.position=new Vector3(x,.345f,-128);b.size=new Vector3(1.19f,.69f,8);
            foreach(float z in new[]{-131.28f,-128,-124.72f}){var g=new GameObject("Post contact");g.transform.SetParent(root.transform,false);g.layer=10;g.transform.position=new Vector3(x,3.34f,z);var c=g.AddComponent<CapsuleCollider>();c.height=5.30f;c.radius=.37f;}
            if(Mathf.Abs(x)>9){var g=new GameObject("Gable contact");g.layer=10;g.transform.SetParent(root.transform,false);g.transform.position=new Vector3(x,2.25f,-128);g.AddComponent<BoxCollider>().size=new Vector3(.26f,3.12f,6.56f);}
        }
        EditorSceneManager.SaveScene(sc,Main);AssetDatabase.SaveAssets();ReviewFrames(app,"study");
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(Near,true)));
        foreach(string scene in new[]{Base,Main})Test(scene);
    }
    static void Test(string scene){
        EditorSceneManager.OpenScene(scene);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var cc=app.actor;var stairs=cc.GetComponent<R32Stairs>();stairs.Select(stairs.method);Physics.IgnoreLayerCollision(cc.gameObject.layer,12,true);
        var rows=new List<string>{"x,direction,end_z,min_y,matches"};bool good=true;
        foreach(float x in new[]{-10,-7.2f,-4.4f,-2,0,2,4.4f,7.2f,10})foreach(int sign in new[]{-1,1}){
            cc.enabled=false;cc.transform.position=new Vector3(x,.05f,-128-6*sign);cc.enabled=true;Physics.SyncTransforms();var motor=new LocalMotor(cc);motor.SetIntent(Vector2.up*sign,0);float lo=1;
            for(int i=0;i<260;i++){motor.Tick(1f/60);lo=Mathf.Min(lo,cc.transform.position.y);}var z=cc.transform.position.z;float end=(z+128)*sign;
            bool blocked=Mathf.Abs(x)==10||Mathf.Abs(x)==4.4f;bool matches=(blocked?end < -3.9f:end>5)&&lo>-.1f;good&=matches;rows.Add(FormattableString.Invariant($"{x},{sign},{z:F3},{lo:F3},{matches}"));
        }
        File.WriteAllLines(Path.Combine(Root,scene==Main?"Reports/walk-study.csv":"Reports/walk-mp1.csv"),rows);if(!good)throw new Exception("Gate walk failed "+scene);
    }
    public static void Build(){
        EditorSceneManager.OpenScene(Main);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Near,true)};var t=NamedBuildTarget.Android;PlayerSettings.productName="Vân Tự · Tam quan G1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.gatestudy");PlayerSettings.Android.bundleVersionCode=1;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var sum=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,Near},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_GateStudy_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/android-build.txt"),sum.result+" errors="+sum.totalErrors+" warnings="+sum.totalWarnings+" duration="+sum.totalTime);if(sum.result!=BuildResult.Succeeded)throw new Exception("build");
    }
}
