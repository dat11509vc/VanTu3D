#if ARCHIVED_R33_PROOF
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;

public static partial class R33Editor {
    const string Scene="Assets/R33/Experience.unity";
    static string Root=>Environment.GetEnvironmentVariable("R33_ROOT");
    public static void Prepare(){
        var scene=EditorSceneManager.OpenScene("Assets/R32/Experience.unity");
        Directory.CreateDirectory("Assets/R33");AssetDatabase.Refresh();
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var cc=app.actor;
        var positions=new List<Vector3>();var indices=new List<int>();
        foreach(string n in new[]{"Site datum surface","MAIN_PLINTH","Porch floor band","R28 | threshold transition","R03 central flush approach","R32 | Physics only - walking courses"}){
            var c=GameObject.Find(n).GetComponent<MeshCollider>();var m=c.sharedMesh;var vs=m.vertices;var tris=m.triangles;
            for(int i=0;i<tris.Length;i+=3){
                var a=c.transform.TransformPoint(vs[tris[i]]);var b=c.transform.TransformPoint(vs[tris[i+1]]);var d=c.transform.TransformPoint(vs[tris[i+2]]);
                if(Vector3.Cross(b-a,d-a).normalized.y<.70f)continue;
                int j=positions.Count;positions.Add(a);positions.Add(b);positions.Add(d);indices.Add(j);indices.Add(j+1);indices.Add(j+2);
            }
        }
        var mesh=new Mesh{name="Walkable upper faces",vertices=positions.ToArray(),triangles=indices.ToArray()};mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,"Assets/R33/Ground.asset");
        var go=new GameObject("R33 | Camera floor reference");go.layer=13;
        // Collider.Raycast is called directly. A trigger never blocks the character.
        // Non-convex terrain must remain non-trigger; exclude it from all simulation pairs.
        var ground=go.AddComponent<MeshCollider>();ground.sharedMesh=mesh;
        cc.GetComponent<R32ViewSettings>().walkSurface=ground;
        for(int i=0;i<32;i++)Physics.IgnoreLayerCollision(13,i,true);
        Physics.SyncTransforms();
        var walls=new List<string>();
        void Wall(string label,Vector3 center,Vector3 size,Vector3 outward){
            var from=center-outward*1.2f;
            bool existing=Physics.Raycast(from,outward,out var hit,2.5f,1<<10);
            walls.Add(label+" inherited actor ray: "+(existing?hit.collider.name:"no solid"));
            if(existing)return;
            var wall=new GameObject("R33 | solid "+label);wall.layer=10;wall.transform.position=center;wall.AddComponent<BoxCollider>().size=size;
        }
        Wall("rear",new Vector3(0,8.1f,49.5f),new Vector3(48,9,.42f),Vector3.forward);
        foreach(int side in new[]{-1,1})Wall("side "+side,new Vector3(24*side,8.1f,37.35f),new Vector3(.42f,9,24.3f),Vector3.right*side);
        File.WriteAllLines(Path.Combine(Root,"Reports/floor-walls.txt"),walls.Prepend("upward triangles: "+indices.Count/3));
        EditorSceneManager.SaveScene(scene,Scene);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        PlayerSettings.productName="Vân Tự R33";PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.vantu.arch.r33.proof");AssetDatabase.SaveAssets();
    }
    public static void Apk(){
        var scene=EditorSceneManager.OpenScene(Scene);
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        if(!app.actor.GetComponent<R32ViewSettings>().walkSurface)throw new Exception("No floor reference");
        var target=NamedBuildTarget.Android;PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle=false;
        var build=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_R33_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),build.result+" errors="+build.totalErrors+" warnings="+build.totalWarnings+" duration="+build.totalTime);
        if(build.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
    static void Shot(UXApp app,string name){
        var cam=app.view;int w=app.Width,h=app.Height;
        var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.Create();var prev=RenderTexture.active;var old=cam.targetTexture;
        cam.targetTexture=rt;Canvas.ForceUpdateCanvases();var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(Root,"Renders/"+name+".png"),tex.EncodeToPNG());cam.targetTexture=old;RenderTexture.active=prev;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
    }
}

#endif
