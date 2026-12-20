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
public static class GroveEditor {
    public const string Dir="Assets/ApproachGrove/", Main=Dir+"WalkGrove.unity", Base="Assets/EastHall/WalkEast.unity", Near="Assets/EastHall/D2Craft.unity";
    static string Root=>Environment.GetEnvironmentVariable("GROVE_ROOT");
    [Serializable] public class Station { public float x,y,yaw,scale; public int variant; }
    [Serializable] public class Plan { public Station[] items; }
    static Material Finish(string name) {
        bool cut=name=="Sprigs";string path=Dir+name+".png";
        File.Copy(Path.Combine(Root,"Models/"+name+".png"),path,true);AssetDatabase.ImportAsset(path);
        var im=(TextureImporter)AssetImporter.GetAtPath(path);im.alphaIsTransparency=cut;im.sRGBTexture=true;im.mipmapEnabled=true;im.mipMapsPreserveCoverage=cut;im.alphaTestReferenceValue=.39f;im.anisoLevel=2;
        im.wrapMode=cut?TextureWrapMode.Clamp:TextureWrapMode.Repeat;var a=im.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.format=TextureImporterFormat.ASTC_6x6;im.SetPlatformTextureSettings(a);im.SaveAndReimport();
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));m.SetFloat("_Smoothness",.14f);m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");m.enableInstancing=true;
        if(cut){m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.39f);m.SetFloat("_Cull",0);m.EnableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=(int)RenderQueue.AlphaTest;}
        AssetDatabase.CreateAsset(m,Dir+name+".mat");return m;
    }
    static Dictionary<string,Mesh> Read(string file) {
        var meshes=new Dictionary<string,Mesh>();using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/"+file)));
        int count=rd.ReadInt32();for(int j=0;j<count;j++){
            string key=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int vc=rd.ReadInt32(),ic=rd.ReadInt32();var v=new Vector3[vc];var n=new Vector3[vc];var uv=new Vector2[vc];var ix=new int[ic];
            for(int i=0;i<vc;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();v[i]=new(x,z,file=="beds.bin"?y-148:y);n[i]=new(a,c,b);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());}
            for(int i=0;i<ic;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
            var m=new Mesh{name=key,vertices=v,normals=n,uv=uv,triangles=ix};m.RecalculateBounds();m.RecalculateTangents();
            if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(key);
            m.UploadMeshData(true);AssetDatabase.CreateAsset(m,Dir+key+".asset");meshes.Add(key,m);
        }if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("Trailing input");return meshes;
    }
    static void Views(UXApp app,string stage) {
        var c=new GameObject("Inspection").AddComponent<Camera>();c.CopyFrom(app.view);
        foreach(var (tag,pos,aim,lens) in new (string,Vector3,Vector3,float)[]{
            ("arrival",new(0,1.65f,-119),new(0,8,19),28),("eastwalk",new(23,1.65f,-112),new(36,3.9f,-80),28),
            ("approach",new(34,1.65f,-80),new(3,11,30),31),("boughs",new(30,1.65f,-107),new(33,4.1f,-101),25),
            ("westhall",new(-36,1.65f,-39),new(0,9,27),28)}) {
            c.transform.position=pos;c.transform.LookAt(aim);ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,pos.z);
            foreach(var tile in UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None))tile.Apply(pos);
            foreach(bool portrait in new[]{false,true}){
                int w=portrait?504:896,h=portrait?896:504;c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/lens/(portrait?1:c.aspect))*Mathf.Rad2Deg;
                var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
                var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
                File.WriteAllBytes(Path.Combine(Root,"Views/"+stage+"_"+tag+(portrait?"_port":"_land")+".png"),tex.EncodeToPNG());RenderTexture.active=prev;c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
            }
        }
        ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,-144);foreach(var tile in UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None))tile.Apply(app.view.transform.position);UnityEngine.Object.DestroyImmediate(c.gameObject);
    }
    public static void Prepare(){
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(Base);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        Views(app,"mp1");sc=EditorSceneManager.OpenScene(Base);app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var meshes=Read("grove.bin");var bark=Finish("Bark");var sprigs=Finish("Sprigs");var plan=JsonUtility.FromJson<Plan>(File.ReadAllText(Path.Combine(Root,"Models/stations.json")));
        foreach(string side in new[]{"TreeW","TreeE"})foreach(string name in new[]{"Bark","Leaf","LeafSun"}){var o=GameObject.Find(side+"__"+name);o.GetComponent<MeshFilter>().sharedMesh=null;o.GetComponent<MeshRenderer>().enabled=false;}
        var parent=new GameObject("MP1 | processional grove");int seq=0;
        var beds=Read("beds.bin");var pavement=GameObject.Find("Walks__Paving");var ground=pavement.GetComponent<MeshFilter>();var prev=ground.sharedMesh.bounds;var next=beds["WalkGrid"].bounds;if((prev.min-next.min).magnitude>.01f||(prev.max-next.max).magnitude>.01f)throw new Exception("Paving shifted relative to MP1 "+prev+" -> "+next);ground.sharedMesh=beds["WalkGrid"];
        foreach(var pair in new[]{("BedEdge",AssetDatabase.LoadAssetAtPath<Material>("Assets/ArrivalMP1/Granite.mat")),("PlantingEarth",Finish("Soil"))}){
            var o=new GameObject(pair.Item1);o.transform.SetParent(parent.transform,false);o.AddComponent<MeshFilter>().sharedMesh=beds[pair.Item1];o.AddComponent<MeshRenderer>().sharedMaterial=pair.Item2;
        }
        foreach(var site in plan.items){
            var obj=new GameObject("Canopy "+(++seq));obj.transform.SetParent(parent.transform,false);obj.transform.position=new Vector3(site.x,0,site.y-148);obj.transform.rotation=Quaternion.Euler(0,-site.yaw,0);obj.transform.localScale=Vector3.one*site.scale;
            var lodGroup=obj.AddComponent<LODGroup>();var lods=new LOD[2];for(int l=0;l<2;l++){
                var renderers=new List<Renderer>();foreach(var mat in new[]{bark,sprigs}){
                    string id=$"Grove_{site.variant}_{l}_{mat.name}";var g=new GameObject(id);g.transform.SetParent(obj.transform,false);g.AddComponent<MeshFilter>().sharedMesh=meshes[id];var mr=g.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;renderers.Add(mr);
                }lods[l]=new LOD(l==0?.14f:.0001f,renderers.ToArray());
            }lodGroup.SetLODs(lods);lodGroup.RecalculateBounds();
        }
        EditorSceneManager.SaveScene(sc,Main);AssetDatabase.SaveAssets();Views(app,"grove");File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(Near,true)));
    }
    public static void Build(){
        var t=NamedBuildTarget.Android;EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Near,true)};PlayerSettings.bundleVersion="0.1.0";PlayerSettings.Android.bundleVersionCode=3;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var sum=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,Near},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Grove_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/android-build.txt"),sum.result+" errors="+sum.totalErrors+" warnings="+sum.totalWarnings+" duration="+sum.totalTime);if(sum.result!=BuildResult.Succeeded)throw new Exception("Android build");
    }
}
