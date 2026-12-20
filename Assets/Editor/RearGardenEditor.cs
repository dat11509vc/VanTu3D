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

public static class RearGardenEditor {
    public const string Dir="Assets/RearGardenLab/", Main=Dir+"RearCourtWalk.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_REAR_GARDEN");
    public static readonly string[] Scenes={Main,TimberEditor.East,TimberEditor.Pond};
    public static void Prepare(){
        Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
        var sc=EditorSceneManager.OpenScene(TimberEditor.Main);
        if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("Scene copy failed");
        sc=EditorSceneManager.OpenScene(Main);
        var source=EditorSceneManager.OpenScene(ToEditor.Main,OpenSceneMode.Additive);
        var house=source.GetRootGameObjects().Single(o=>o.name=="NT1 | rear court proposal");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(house,sc);EditorSceneManager.CloseScene(source,true);
        var root=new GameObject("HC1 | rear garden review");
        house.transform.SetParent(root.transform,true);
        var garden=new GameObject("HC1 | planted court");garden.transform.SetParent(root.transform,false);
        foreach(var t in house.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("NT1 | rear grove")).ToArray())t.SetParent(root.transform,true);
        UnityEngine.Object.DestroyImmediate(house.transform.Find("Rear__Brick").gameObject);
        var choice=root.AddComponent<RearGardenChoice>();choice.house=house;choice.garden=garden;
        void Pieces(string file){
        using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules",file)));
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
            var o=new GameObject(name);
            o.transform.SetParent(name.StartsWith("Lane")?root.transform:name.StartsWith("House")?house.transform:garden.transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;var key=name.Split(new[]{"__"},StringSplitOptions.None)[1];
            string mat=key switch{"Brick"=>ToEditor.Dir+"Court brick.mat","Stone"=>"Assets/R36/Ashlar.mat","Soil"=>"Assets/ApproachGrove/Soil.mat","Leaf"=>"Assets/ArrivalMP1/Leaf.mat",_=>throw new Exception(key)};
            o.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(mat);
            if(!o.GetComponent<MeshRenderer>().sharedMaterial)throw new Exception(mat);
            if(key!="Leaf"){o.layer=10;o.AddComponent<MeshCollider>().sharedMesh=mesh;}
        }
        if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception(file);
        }
        Pieces("surfaces.bin");Pieces("exterior.meshbin");
        foreach(var (x,v,yaw,scale) in new[]{(-9.5f,1,42,.98f),(9.5f,3,215,1.04f)}){
            var sourceTree=sc.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<MeshFilter>()).First(t=>t.name==$"Grove_{v}_0_Bark"&&!t.transform.IsChildOf(root.transform)).transform.parent;
            var tree=UnityEngine.Object.Instantiate(sourceTree.gameObject,garden.transform);tree.name="HC1 shade "+v;tree.transform.position=new(x,.084f,59);tree.transform.rotation=Quaternion.Euler(0,-yaw,0);tree.transform.localScale=Vector3.one*scale;tree.layer=10;
            if(!tree.GetComponent<Collider>()){var c=tree.AddComponent<CapsuleCollider>();c.radius=.24f;c.height=3;c.center=new(0,1.5f,0);}
        }
        choice.SetMode(0);
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        app.actor.enabled=false;app.actor.transform.position=new(-7,.08f,65);app.actor.enabled=true;Physics.SyncTransforms();
        EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
    }
    public static void Build(){
        var target=NamedBuildTarget.Android;
        var id=PlayerSettings.GetApplicationIdentifier(target);var label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
        var prev=EditorBuildSettings.scenes;
        try {
            PlayerSettings.SetApplicationIdentifier(target,"com.vantu.mp1.reargarden");PlayerSettings.productName="Vân Tự · Sân hậu";PlayerSettings.Android.bundleVersionCode=1;
            if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("expected ARM64");
            var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_RearGarden_HC1_ARM64.apk")}).summary;
            File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);
            if(rep.result!=BuildResult.Succeeded)throw new Exception("APK");
        } finally {PlayerSettings.SetApplicationIdentifier(target,id);PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;EditorBuildSettings.scenes=prev;AssetDatabase.SaveAssets();}
    }
}
