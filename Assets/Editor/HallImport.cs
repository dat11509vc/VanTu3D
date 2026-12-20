#if ARCHIVED_R33_PROOF
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;

public static partial class R30Editor
{
    const string HallPath="Assets/R31/MainHall.unity";
    static readonly Dictionary<string,(Color color,string texture)> Palette=new(){
        {"Tile",(new Color(.49f,.29f,.205f),"Tile")},{"Burnt",(new Color(.46f,.255f,.17f),"Stone")},
        {"Coping",(new Color(.38f,.33f,.28f),"Stone")},{"Wood",(new Color(.42f,.25f,.145f),"Wood")},
        {"Honey",(new Color(.52f,.34f,.20f),"Wood")},{"Redwood",(new Color(.38f,.19f,.108f),"Wood")},
        {"Stone",(new Color(.57f,.55f,.50f),"Stone")},{"Plaster",(new Color(.65f,.59f,.49f),"Stone")},
        {"Bronze",(new Color(.48f,.37f,.19f),"")}};
    static Material Finish(string key)
    {
        string path="Assets/R31/"+key+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(existing)return existing;
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));var (color,tex)=Palette[key];
        if(tex.Length>0){
            Color basis=tex=="Tile"?new Color(.51f,.293f,.21f):tex=="Wood"?new Color(.46f,.275f,.165f):new Color(.58f,.557f,.50f);
            mat.SetColor("_BaseColor",new Color(color.r/basis.r,color.g/basis.g,color.b/basis.b));
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/R31/"+tex+"Color.png"));
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/R31/"+tex+"Normal.png"));
            mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.77f);
        }else mat.SetColor("_BaseColor",color);
        mat.SetFloat("_Smoothness",tex=="Wood"?.47f:.23f);mat.SetFloat("_Metallic",key=="Bronze"?.55f:0);
        AssetDatabase.CreateAsset(mat,path);return mat;
    }
    static void Screens(Camera cam)
    {
        var prev=cam.transform.position;var rot=cam.transform.rotation;float fov=cam.fieldOfView,aspect=cam.aspect;
        var stations=new (string name,Vector3 pos,Vector3 target,float lens)[]{
            ("san",new Vector3(0,1.65f,-40),new Vector3(0,14.1f,30),29),
            ("cheo",new Vector3(13,1.65f,-5),new Vector3(0,8.5f,22),33),
            ("hien",new Vector3(-2.1f,5.28f,16.8f),new Vector3(.65f,8.85f,22.9f),24),
            ("cua",new Vector3(-.9f,5.28f,20.3f),new Vector3(.55f,6.34f,24.6f),25)};
        foreach(var s in stations){
            cam.transform.position=s.pos;cam.transform.LookAt(s.target);
            foreach(bool vert in new[]{false,true}){
                int w=vert?504:896,h=vert?896:504;cam.aspect=(float)w/h;
                cam.fieldOfView=2*Mathf.Atan(18f/s.lens/(vert?1:cam.aspect))*Mathf.Rad2Deg;
                Capture(cam,w,h,"Unity_"+s.name+(vert?"_port":"_land"));
            }
        }
        cam.transform.SetPositionAndRotation(prev,rot);cam.fieldOfView=fov;cam.aspect=aspect;
    }
    public static void Integrate(){
        var scene=EditorSceneManager.OpenScene(ScenePath);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        Directory.CreateDirectory("Assets/R31");AssetDatabase.Refresh();
        foreach(var png in Directory.GetFiles(Path.Combine(Root,"Source/Textures"),"*.png")){
            string path="Assets/R31/"+Path.GetFileName(png);File.Copy(png,path,true);AssetDatabase.ImportAsset(path);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Repeat;
            imp.textureType=png.EndsWith("Normal.png")?TextureImporterType.NormalMap:TextureImporterType.Default;
            var platform=imp.GetPlatformTextureSettings("Android");platform.overridden=true;platform.name="Android";platform.format=TextureImporterFormat.ASTC_6x6;imp.SetPlatformTextureSettings(platform);imp.SaveAndReimport();
        }
        // Keep the R30 render/collision pair for all stone walkway objects and nosings.
        // The other original layer-10 colliders stay in place under the new hall renderers.
        foreach(var mr in GameObject.Find("R29 measured route").GetComponentsInChildren<MeshRenderer>()){
            var n=mr.name.ToLowerInvariant();
            bool stone=n.Contains("stone")||n.Contains("plinth")||n.Contains("datum")||n.Contains("stair")||n.Contains("landing")||n.Contains("threshold")||n.Contains("approach")||n.Contains("low string")||n.Contains("porch floor")||n.Contains("r29 edge");
            mr.enabled=stone;
        }
        var hall=new GameObject("R31 · Dai Hung Bao Dien");
        int triangles=0,groups=0,withLod=0;
        using(var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Source/approach.meshbin")))){
            int count=rd.ReadInt32();
            for(int group=0;group<count;group++){
                string label=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int verts=rd.ReadInt32(),indices=rd.ReadInt32();
                var v=new Vector3[verts];var n=new Vector3[verts];var uv=new Vector2[verts];var ids=new int[indices];
                for(int i=0;i<verts;i++){
                    float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),nx=rd.ReadSingle(),ny=rd.ReadSingle(),nz=rd.ReadSingle();
                    v[i]=new Vector3(x,z,y-148);n[i]=new Vector3(nx,nz,ny);uv[i]=new Vector2(rd.ReadSingle(),rd.ReadSingle());
                }
                for(int i=0;i<indices;i+=3){ids[i]=rd.ReadInt32();ids[i+2]=rd.ReadInt32();ids[i+1]=rd.ReadInt32();}
                if(label=="Path__Stone")continue;
                var mesh=new Mesh{name=label,indexFormat=verts>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=n,uv=uv,triangles=ids};
                mesh.RecalculateBounds();mesh.RecalculateTangents();AssetDatabase.CreateAsset(mesh,"Assets/R31/"+label+".asset");
                var obj=new GameObject(label);obj.transform.SetParent(hall.transform);obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var render=obj.AddComponent<MeshRenderer>();render.sharedMaterial=Finish(label.Split(new[]{"__"},StringSplitOptions.None)[1]);
                if(label.StartsWith("TileNear")||label.StartsWith("Relief")){
                    var lod=obj.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(label.StartsWith("TileNear")?.25f:.06f,new Renderer[]{render})});lod.RecalculateBounds();withLod++;
                }
                if(label.StartsWith("Shutters")){obj.layer=10;obj.AddComponent<MeshCollider>().sharedMesh=mesh;}
                triangles+=indices/3;groups++;
            }
        }
        app.actor.transform.position=new Vector3(0,.05f,-40);app.actor.GetComponent<R30Contact>().useR31=true;app.actor.GetComponent<R30CameraGuard>().enabled=false;
        const string pipelinePath="Assets/R31/HallPipeline.asset";
        if(!AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath))
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(app.proofPipeline),pipelinePath);
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
        var shadowSettings=new SerializedObject(pipeline);
        shadowSettings.FindProperty("m_ShadowDistance").floatValue=90;
        shadowSettings.FindProperty("m_MainLightShadowmapResolution").intValue=2048;
        shadowSettings.ApplyModifiedPropertiesWithoutUndo();app.proofPipeline=pipeline;
        GraphicsSettings.defaultRenderPipeline=QualitySettings.renderPipeline=pipeline;
        app.view.clearFlags=CameraClearFlags.SolidColor;app.view.backgroundColor=new Color(.57f,.62f,.65f);
        var sun=RenderSettings.sun;sun.color=new Color(1,.965f,.91f);sun.intensity=1.65f;
        sun.transform.rotation=Quaternion.LookRotation(new Vector3(32,-48.4f,38));
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.34f,.37f,.40f);
        EditorSceneManager.SaveScene(scene,HallPath);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(HallPath,true)};AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(Root,"Reports/import.txt"),"groups="+groups+" | added triangles="+triangles+" | detail cull groups="+withLod+" | walk colliders retained | scene="+HallPath);
        Screens(app.view);
    }
    public static void BuildHall(){
        var sc=EditorSceneManager.OpenScene(HallPath);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        if(!app.actor.GetComponent<R30Contact>().useR31 || !GameObject.Find("R31 · Dai Hung Bao Dien"))throw new Exception("Wrong scene or motor");
        PlayerSettings.productName="Vân Tự R31";var target=NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(target,"com.vantu.arch.r31.proof");PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle=false;var build=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{HallPath},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_R31_ARM64.apk")});
        File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),build.summary.result+" | errors="+build.summary.totalErrors+" | warnings="+build.summary.totalWarnings+" | "+build.summary.totalTime);
        if(build.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
}

#endif
