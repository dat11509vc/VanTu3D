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
public static partial class ToEditor {
    public const string Dir="Assets/AncestorStudy/",Base="Assets/CourtyardSky/DayWalk.unity",Main=Dir+"AncestorCourt.unity",Near="Assets/EastHall/D2Craft.unity";
    public static string Root=>Environment.GetEnvironmentVariable("TO_ROOT");
    static Texture2D Map(string key,bool normal){
        string dst=Dir+key+".png";File.Copy(Path.Combine(Root,key.StartsWith("Lime")?"Modules/"+key+".png":"../WestGallery/Modules/"+key+".png"),dst,true);AssetDatabase.ImportAsset(dst);var im=(TextureImporter)AssetImporter.GetAtPath(dst);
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
            string key=name.Split(new[]{"__"},StringSplitOptions.None)[1];string path=key switch{"Boards"=>"Assets/RoofCourses/Lining.mat","Ceramic"=>"Assets/R36/Roof field.mat","Bands"=>"Assets/R36/Brass.mat","Cord"=>"Assets/R36/Deepwood.mat",_=>"Assets/R36/"+key+".mat"};
            var mat=key=="Brick"?pavers:key=="Lime"?AssetDatabase.LoadAssetAtPath<Material>(Dir+"Limewash.mat"):AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat)throw new Exception(path);o.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("unexpected data");
    }
    static void Box(Transform p,string name,Vector3 loc,Vector3 size){var o=new GameObject(name);o.transform.SetParent(p,false);o.transform.position=loc;o.layer=10;o.AddComponent<BoxCollider>().size=size;}
    public const string Pond="Assets/LotusPond/LotusDetail.unity";
    public static void Prepare(){
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var scene=EditorSceneManager.OpenScene(Base);
        var root=new GameObject("NT1 | rear court proposal");var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var floor=new Material(Shader.Find("Universal Render Pipeline/Lit"));floor.SetTexture("_BaseMap",Map("FiredFloor",false));floor.SetTexture("_BumpMap",Map("FloorNormal",true));floor.EnableKeyword("_NORMALMAP");floor.SetFloat("_Smoothness",.18f);AssetDatabase.CreateAsset(floor,Dir+"Court brick.mat");
        var lime=new Material(Shader.Find("Universal Render Pipeline/Lit"));lime.SetTexture("_BaseMap",Map("Limewash",false));lime.SetTexture("_BumpMap",Map("LimeNormal",true));lime.EnableKeyword("_NORMALMAP");lime.SetFloat("_BumpScale",.75f);lime.SetFloat("_Smoothness",.13f);AssetDatabase.CreateAsset(lime,Dir+"Limewash.mat");
        var h=new GameObject("House close");h.transform.SetParent(root.transform,false);var f=new GameObject("House distant");f.transform.SetParent(root.transform,false);
        Pieces(h.transform,"exterior.meshbin",floor);Pieces(f.transform,"Far/Modules/exterior.meshbin",floor);Pieces(root.transform,"skins.bin",floor);
        var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.26f,h.GetComponentsInChildren<MeshRenderer>()),new LOD(0,f.GetComponentsInChildren<MeshRenderer>())});
        lod.localReferencePoint=new Vector3(0,5,80);lod.size=10;lod.fadeMode=LODFadeMode.None;
        foreach(var obj in new[]{h.transform.Find("NT1__Ashlar"),h.transform.Find("NT1__Granite"),root.transform.Find("Rear__Ceramic"),root.transform.Find("Rear__Boards"),root.transform.Find("Rear__Brick")}){
            obj.gameObject.layer=10;obj.gameObject.AddComponent<MeshCollider>().sharedMesh=obj.GetComponent<MeshFilter>().sharedMesh;
        }
        // Collision at player level. The camera also meets the two low-polygon roof faces.
        Box(root.transform,"Front doors and wall",new(0,3,79.04f),new(24.85f,5.1f,.29f));
        Box(root.transform,"Rear wall",new(0,3,84.845f),new(24.68f,5.1f,.28f));
        foreach(float side in new[]{-1f,1f}){
            Box(root.transform,"Gable inner wall",new(side*12.51f,3,81.9725f),new(.34f,5.1f,6.025f));
            foreach(var band in new[]{(-4.92f,-4.27f,1.384f),(-4.27f,-3.58f,1.894f),(-3.58f,-1.04f,2.454f)})
                if(side<0||band.Item2> -3.36f){
                    float start=side>0?Mathf.Max(-3.36f,band.Item1):band.Item1;
                    Box(root.transform,"Shoulder",new(side*12.51f,(.45f+band.Item3)/2,80+(start+band.Item2)/2),new(.44f,band.Item3-.45f,band.Item2-start));
                }
        }
        foreach(float x in new[]{-12f,-7.4f,-2.65f,2.65f,7.4f,12f}){var o=new GameObject("Porch shaft");o.transform.SetParent(root.transform,false);o.layer=10;o.transform.position=new Vector3(x,3.35f,76.98f);var c=o.AddComponent<CapsuleCollider>();c.radius=.191f;c.height=5.43f;}
        foreach(var site in new[]{(-31,178,0,29,.99f),(32,178,2,151,1.02f),(-31,212,1,206,1.06f),(32,212,3,79,.98f)}){
            var prototype=GameObject.Find($"Grove_{site.Item3}_0_Bark");if(!prototype)throw new Exception("grove prototype");var obj=UnityEngine.Object.Instantiate(prototype.transform.parent.gameObject,root.transform);
            obj.name="NT1 | rear grove "+site.Item1+" "+site.Item2;obj.transform.position=new Vector3(site.Item1,0,site.Item2-148);obj.transform.rotation=Quaternion.Euler(0,-site.Item4,0);obj.transform.localScale=Vector3.one*site.Item5;
            var tree=obj.AddComponent<CapsuleCollider>();tree.radius=.24f;tree.height=3.0f;tree.center=new Vector3(0,1.5f,0);obj.layer=10;
        }
        app.actor.enabled=false;app.actor.transform.position=new Vector3(-40,.04f,42);app.actor.enabled=true;Physics.SyncTransforms();
        EditorSceneManager.SaveScene(scene,Main);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(Near,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
    public static void Build(){
        const string id="com.vantu.mp1.ancestorstudy";var t=NamedBuildTarget.Android;EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Near,true),new EditorBuildSettingsScene(Pond,true)};PlayerSettings.productName="Vân Tự · Nhà Tổ";PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.Android.bundleVersionCode=1;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,Near,Pond},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_AncestorCourt_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/android.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings);if(result.result!=BuildResult.Succeeded)throw new Exception("APK");
    }
}
