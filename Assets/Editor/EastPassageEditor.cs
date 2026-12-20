using System;
using System.Linq;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using VanTu.UX00R02B;

public static class EastPassageEditor {
    public const string Dir="Assets/EastPassageLab/", Main=Dir+"GalleryWalk.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_EAST_PASSAGE");
    public static readonly string[] Scenes={Main,TimberEditor.East,TimberEditor.Pond};
    public static void Prepare(){
        Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
        var sc=EditorSceneManager.OpenScene(TimberEditor.Main);
        if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("Scene copy failed");
        sc=EditorSceneManager.OpenScene(Main);
        var root=new GameObject("E1 | east passage under review");
        using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules/exterior.meshbin")));
        int count=rd.ReadInt32();
        for(int j=0;j<count;j++){
            string name=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));
            int vc=rd.ReadInt32(),ic=rd.ReadInt32();var v=new Vector3[vc];var n=new Vector3[vc];var uv=new Vector2[vc];var ix=new int[ic];
            for(int i=0;i<vc;i++){
                float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();
                v[i]=new(x,z,y-148);n[i]=new(a,c,b);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());
            }
            for(int i=0;i<ic;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
            var mesh=new Mesh{name=name,vertices=v,normals=n,uv=uv,triangles=ix};mesh.RecalculateBounds();mesh.RecalculateTangents();
            if(mesh.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(name);
            string asset=Dir+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,asset);
            var o=new GameObject(name);o.transform.SetParent(root.transform,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var key=name.Split(new[]{"__"},StringSplitOptions.None)[1];
            string mat=(key=="Paving"?"Assets/ArrivalMP1/":"Assets/R36/")+key+".mat";
            o.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(mat);
            if(!o.GetComponent<MeshRenderer>().sharedMaterial)throw new Exception(mat);
            if(key=="Paving"){o.layer=10;o.AddComponent<MeshCollider>().sharedMesh=mesh;}
        }
        if(rd.BaseStream.Position!=rd.BaseStream.Length||count!=4)throw new Exception("module");
        void Box(string label,Vector3 pos,Vector3 size){var o=new GameObject(label);o.transform.SetParent(root.transform,false);o.transform.position=pos;o.layer=10;o.AddComponent<BoxCollider>().size=size;}
        Box("East rest seat",new(50.28f,.37f,2.5f),new(.56f,.44f,3.56f));
        Box("East rest back",new(50.595f,.825f,2.5f),new(.11f,.47f,3.26f));
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        app.actor.enabled=false;app.actor.transform.position=new(48,.08f,-13.5f);app.actor.enabled=true;Physics.SyncTransforms();
        EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
    }
    public static void Build(){
        var target=NamedBuildTarget.Android;
        var id=PlayerSettings.GetApplicationIdentifier(target);var label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
        var prev=EditorBuildSettings.scenes;
        try {
            PlayerSettings.SetApplicationIdentifier(target,"com.vantu.mp1.eastpassage");PlayerSettings.productName="Vân Tự · Hành lang Đông";PlayerSettings.Android.bundleVersionCode=1;
            if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("expected ARM64");
            var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_EastPassage_E1_ARM64.apk")}).summary;
            File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);
            if(rep.result!=BuildResult.Succeeded)throw new Exception("APK");
        } finally {PlayerSettings.SetApplicationIdentifier(target,id);PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;EditorBuildSettings.scenes=prev;AssetDatabase.SaveAssets();}
    }
}