#if ARCHIVED_R33_PROOF
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

[InitializeOnLoad]
public static partial class R32Editor {
    const string Scene="Assets/R32/Experience.unity";
    static string Root=>Environment.GetEnvironmentVariable("R32_ROOT");
    public static void Prepare(){
        var scene=EditorSceneManager.OpenScene("Assets/R31/MainHall.unity");
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var cc=app.actor;cc.gameObject.AddComponent<R32ViewSettings>();
        var stairs=cc.gameObject.AddComponent<R32Stairs>();
        stairs.raw=cc.GetComponent<R30Contact>().steps;
        var vertices=new List<Vector3>();var indices=new List<int>();
        float nose=.84f,low=-.01f;
        // A stack of tapered, closed courses keeps the broad lower terraces outside 
        // the narrower flights. Each inclined nose spans exactly one tread depth.
        for(int i=0;i<24;i++){
            float half=new[]{8.8f,6.6f,4.9f}[i/8]-.035f*(i%8);
            float high=.15f*(i+1),front=nose-.36f,back=16;
            var levels=new List<(float z,float w,float h)>{(front,half-.19f,low),(front+.19f,half,Mathf.Lerp(low,high,.19f/.44f)),(front+.44f,half,high),(back,half,high)};
            int v=vertices.Count;
            foreach(var l in levels){vertices.Add(new Vector3(-l.w,l.h,l.z));vertices.Add(new Vector3(l.w,l.h,l.z));vertices.Add(new Vector3(l.w,low-.012f,l.z));vertices.Add(new Vector3(-l.w,low-.012f,l.z));}
            for(int j=0;j<3;j++)for(int k=0;k<4;k++){
                int a=v+j*4+k,b=v+j*4+(k+1)%4;
                indices.AddRange(new[]{a,a+4,b+4,a,b+4,b});
            }
            indices.AddRange(new[]{v,v+1,v+2,v,v+2,v+3,v+12,v+15,v+14,v+12,v+14,v+13});
            low=high;nose+=.44f+(i==7?2.5f:i==15?2.1f:0);
        }
        var mesh=new Mesh{name="R32 walking courses",vertices=vertices.ToArray(),triangles=indices.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,"Assets/R32/Walk.asset");
        var walk=new GameObject("R32 | Physics only - walking courses");walk.layer=11;stairs.proxy=walk.AddComponent<MeshCollider>();((MeshCollider)stairs.proxy).sharedMesh=mesh;
        // Query-only geometry for the camera. Keep the R31 actor collision policy.
        var shell=new GameObject("R32 | Camera query shells");shell.layer=12;
        foreach(var mf in GameObject.Find("R31 · Dai Hung Bao Dien").GetComponentsInChildren<MeshFilter>()){
            if(mf.name.StartsWith("TileNear")||mf.name.StartsWith("Relief")||mf.name.StartsWith("Path__")||mf.GetComponent<Collider>())continue;
            var o=new GameObject("Camera | "+mf.name);o.layer=12;o.transform.SetParent(shell.transform);o.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
        }
        for(int i=0;i<32;i++)Physics.IgnoreLayerCollision(12,i,true);
        // Persist in this isolated project's layer matrix as well as this Editor session.
        var physics=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset");
        if(physics.Length>0)EditorUtility.SetDirty(physics[0]);
        stairs.method=R32Stairs.Method.Proxy;
        EditorSceneManager.SaveScene(scene,Scene);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        PlayerSettings.productName="Vân Tự R32";PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.vantu.arch.r32.proof");
        AssetDatabase.SaveAssets();
    }
    public static void Apk(){
        var scene=EditorSceneManager.OpenScene(Scene);
        var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a.actor.GetComponent<R32ViewSettings>())throw new Exception("Missing camera config");
        var target=NamedBuildTarget.Android;PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle=false;
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_R32_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),result.result+" | errors="+result.totalErrors+" | warnings="+result.totalWarnings+" | "+result.totalTime);
        if(result.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
    static void Shot(Camera cam,int w,int h,string name){
        var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.Create();var old=cam.targetTexture;var prev=RenderTexture.active;
        cam.targetTexture=rt;Canvas.ForceUpdateCanvases();var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(Root,"Renders/"+name+".png"),tex.EncodeToPNG());cam.targetTexture=old;RenderTexture.active=prev;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
    }
}

#endif
