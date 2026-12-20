using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;

public static class SevenBayEditor {
    public const string Dir="Assets/SevenBaysLab/",Main=Dir+"InteriorWalk.unity";
    public static readonly string[] Scenes={Main,TimberEditor.East,TimberEditor.Pond};
    public static string Root=>Environment.GetEnvironmentVariable("VT_SEVEN_BAYS");
    static Mesh Store(Mesh mesh,string key){
        string path=Dir+key+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!old){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;
    }
    public static void Prepare(){
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
        var sc=EditorSceneManager.OpenScene(EastLinksEditor.Main);
        if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("study copy");
        sc=EditorSceneManager.OpenScene(Main);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var other=EditorSceneManager.OpenScene("Assets/HallLightLab/LightLab.unity",OpenSceneMode.Additive);
        var lab=other.GetRootGameObjects().Single(o=>o.name=="Neutral daylight trial | 186m");
        var setting=lab.GetComponent<HallLightSwitch>();setting.Select(2);UnityEngine.Object.DestroyImmediate(setting);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lab,sc);EditorSceneManager.CloseScene(other,true);
        app.proofPipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/HallLightLab/One spot.asset");
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().settings=(UniversalRenderPipelineAsset)app.proofPipeline;
        var root=new GameObject("SB1 | floor study");var contact=new GameObject("SB1 | interior contacts");
        using(var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/floor.bin")))){
            int count=rd.ReadInt32();
            for(int j=0;j<count;j++){
                string key=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int nv=rd.ReadInt32(),ni=rd.ReadInt32();
                var v=new Vector3[nv];var uv=new Vector2[nv];var ix=new int[ni];
                for(int i=0;i<nv;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle();v[i]=new(x,z,y-148);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());}
                for(int i=0;i<ni;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
                var m=new Mesh{name="SB1 "+key,vertices=v,triangles=ix,uv=uv};m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();if(m.normals.Any(n=>n.y<.995f))throw new Exception(key+" winding");
                m=Store(m,m.name);var o=new GameObject(m.name);o.transform.SetParent(root.transform,false);o.layer=10;o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshCollider>().sharedMesh=m;
                var path=key=="Binding"?"Assets/R36/Ashlar.mat":"Assets/WestGalleryStudy/Pavers.mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat)throw new Exception(path);o.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
        }
        Physics.SyncTransforms();var report=new List<string>{"section,x,y,height,sides,existing,added"};
        using(var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/posts.bin")))){
            for(int j=0;j<36;j++){
                float x=rd.ReadSingle(),y=rd.ReadSingle(),lo=rd.ReadSingle(),hi=rd.ReadSingle();int n=rd.ReadInt32();var v=new Vector3[2*n];var ix=new List<int>();
                float h=j<18?5.25f:3.82f;
                for(int i=0;i<n;i++){var point=new Vector3(rd.ReadSingle(),0,rd.ReadSingle());v[i]=point;v[i+n]=point+Vector3.up*(hi-lo);}
                var origin=new Vector3(x-1.5f,h,y-148);
                var hits=Physics.RaycastAll(origin,Vector3.right,1.49f,~0,QueryTriggerInteraction.Ignore).Where(hit=>!Physics.GetIgnoreLayerCollision(app.actor.gameObject.layer,hit.collider.gameObject.layer)).OrderBy(hit=>hit.distance).ToArray();
                bool correct=hits.Length>0&&Math.Abs(hits[0].point.x-(x+v.Min(pt=>pt.x)))<.035f;
                if(!correct){
                    for(int i=0;i<n;i++){int b=(i+1)%n;ix.AddRange(new[]{i,i+n,b+n,i,b+n,b});}
                    for(int i=1;i<n-1;i++){ix.AddRange(new[]{0,i,i+1,n,n+i+1,n+i});}
                    var m=new Mesh{name="SB1 contact "+j,vertices=v,triangles=ix.ToArray()};m.RecalculateBounds();
                    // Cylindrical profiles repeat by bay. The collider top and bottom follow the source meshes.
                    var name="Contact "+(j<18?"shaft":"foot")+" "+(j%18);
                    m=Store(m,name);var obj=new GameObject(name);obj.transform.SetParent(contact.transform,false);obj.transform.position=new(x,lo,y-148);obj.layer=10;
                    obj.AddComponent<MeshCollider>().sharedMesh=m;
                }
                report.Add(FormattableString.Invariant($"{j},{x},{y},{h},{n},{string.Join("|",hits.Select(hit=>hit.collider.name))},{!correct}"));
            }if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("profiles");
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/contacts.csv"),report);
        app.actor.enabled=false;app.actor.transform.position=new(0,3.69f,23.5f);app.actor.enabled=true;Physics.SyncTransforms();EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
    }
    public static void Build(){
        var target=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(target);var label=PlayerSettings.productName;var code=PlayerSettings.Android.bundleVersionCode;var prev=EditorBuildSettings.scenes;
        try{
            PlayerSettings.SetApplicationIdentifier(target,"com.vantu.mp1.sevenbays");PlayerSettings.productName="Vân Tự · Bảy gian";PlayerSettings.Android.bundleVersionCode=1;
            if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ARM64");
            var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_SevenBays_SB1_ARM64.apk")}).summary;
            File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded)throw new Exception("APK");
        }finally{PlayerSettings.SetApplicationIdentifier(target,id);PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;EditorBuildSettings.scenes=prev;AssetDatabase.SaveAssets();}
    }
}