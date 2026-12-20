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
public static class WestEditor {
    public const string Dir="Assets/WestGalleryStudy/",Base="Assets/PorchLight/Daylight.unity",Main=Dir+"ThreeBays.unity",Near="Assets/EastHall/D2Craft.unity";
    public static string Root=>Environment.GetEnvironmentVariable("WEST_ROOT");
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
            string key=name.Split(new[]{"__"},StringSplitOptions.None)[1];string path=key switch{"Boards"=>"Assets/RoofCourses/Lining.mat","Ceramic"=>"Assets/RoofCourses/Ceramic.mat",_=> (name.StartsWith("Retained")?"Assets/ArrivalMP1/":"Assets/R36/")+key+".mat"};
            var mat=key=="Pavers"?pavers:AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat)throw new Exception(path);o.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("unexpected data");
    }
    static void Box(Transform p,string name,Vector3 loc,Vector3 size){var o=new GameObject(name);o.transform.SetParent(p,false);o.transform.position=loc;o.layer=10;o.AddComponent<BoxCollider>().size=size;}
    static Mesh Post(bool east){
        var vs=new List<Vector3>();var ix=new List<int>();int count=24;
        foreach(var (y,r) in new (float,float)[]{(.15f,.285f),(.21f,.285f),(.356f,.193f),(.46f,.19f),(1.20f,.196f),(east?3.397f:3.27f,.164f)}){
            int a=vs.Count;for(int i=0;i<count;i++){float t=2*Mathf.PI*i/count;vs.Add(new Vector3(r*Mathf.Cos(t),y,r*Mathf.Sin(t)));if(a==0)continue;int b=a-count+i,c=a-count+(i+1)%count;ix.AddRange(new[]{b,b+count,c+count,b,c+count,c});}
        }
        for(int i=1;i<count-1;i++){int a=vs.Count-count;ix.AddRange(new[]{0,i,i+1,a,a+i+1,a+i});}
        var m=new Mesh{name=east?"Court column contact":"Garden column contact"};m.SetVertices(vs);m.SetTriangles(ix,0);m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+m.name+".asset");return m;
    }
    public static void Prepare(){
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(Base);var root=new GameObject("West gallery | three bays under review");var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        foreach(var key in new[]{"Clay","Granite","Timber"}){var o=GameObject.Find("GALLERY_W__"+key);o.GetComponent<MeshRenderer>().enabled=false;o.GetComponent<MeshFilter>().sharedMesh=null;}
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name="Fired pavers";mat.SetTexture("_BaseMap",Map("FiredFloor",false));mat.SetTexture("_BumpMap",Map("FloorNormal",true));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.60f);mat.SetFloat("_Smoothness",.16f);AssetDatabase.CreateAsset(mat,Dir+"Pavers.mat");
        Pieces(root.transform,"envelope.bin",mat);Pieces(root.transform,"exterior.meshbin",mat);
        var old=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.name.StartsWith("contact GALLERY_W column")&&b.bounds.center.z>=-25.01f&&b.bounds.center.z<=-9.99f).ToArray();if(old.Length!=8)throw new Exception("old post count "+old.Length);
        var court=Post(true);var garden=Post(false);foreach(var b in old){Vector3 c=b.bounds.center;b.enabled=false;var o=new GameObject("Sample post");o.transform.SetParent(root.transform,false);o.transform.position=new Vector3(c.x,0,c.z);o.layer=10;o.AddComponent<MeshCollider>().sharedMesh=c.x> -48?court:garden;}
        foreach(float z in new[]{-22.5f,-12.5f}){Box(root.transform,"Rest seat",new(-50.275f,.3705f,z),new(.538f,.441f,3.84f));foreach(float d in new[]{-1.78f,1.78f})Box(root.transform,"Rest arm",new(-50.29f,.69f,z+d),new(.48f,.27f,.1f));Box(root.transform,"Rest back",new(-50.53f,.824f,z),new(.115f,.47f,3.76f));}
        app.actor.enabled=false;app.actor.transform.position=new Vector3(-48,.19f,-30);app.actor.enabled=true;Physics.SyncTransforms();
        EditorSceneManager.SaveScene(sc,Main);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(Near,true)));
    }
    public static void Build(){
        const string id="com.vantu.mp1.weststudy";var t=NamedBuildTarget.Android;EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Near,true)};PlayerSettings.productName="Vân Tự · Hành lang Tây";PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.Android.bundleVersionCode=1;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,Near},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_WestGallery_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/android.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings);if(result.result!=BuildResult.Succeeded)throw new Exception("APK");
    }
}
