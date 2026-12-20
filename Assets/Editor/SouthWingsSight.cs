using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class SouthWingsSight{
    const string Key="south-wings-Sight-v27";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static SouthWingsSight(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Walls()=>Begin("SC1",SouthWingsEditor.Main);
    public static void Base()=>Begin("v26",DepartureEditor.Main);
    static void Finish(int code){
        SessionState.EraseString(Key);

        EditorApplication.Exit(code);
    }
    static void Tick(){
        if(Tag==""||!Application.isPlaying||last==Time.frameCount)return;last=Time.frameCount;
        try{
            if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Walk(app);deadline=EditorApplication.timeSinceStartup+200;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("visit timeout");
            if(!task.MoveNext())Finish(0);
        }catch(Exception ex){Debug.LogException(ex);Finish(4);}
    }
    static Vector3 Site(float x,float y,float h)=>new(x,h,y-148);
    static void Photo(Camera cam,string station,bool portrait){
        int w=portrait?540:960,h=portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
        cam.targetTexture=target;cam.aspect=(float)w/h;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("VT_SOUTH_WINGS"),"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int j=0;j<18;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     var actor=app.actor;var avatar=actor.GetComponentsInChildren<Renderer>().Where(rr=>rr.enabled).ToArray();foreach(var ren in avatar)ren.enabled=false;
     var cam=new GameObject("Timber frame eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
     UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
     var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
     var group=GameObject.Find("SC1 | garden walls only");
     var roof=GameObject.Find("R35 exterior").transform;var shells=new[]{"Low","Mid","Top"}.Select(n=>roof.Find("Roof"+n+"__Tile").GetComponent<MeshRenderer>()).ToArray();var saved=shells.Select(m=>m.sharedMaterials).ToArray();
     var marker=new Material(Shader.Find("Universal Render Pipeline/Unlit"));marker.color=Color.magenta;
     foreach(var m in shells){var mats=m.sharedMaterials;mats[0]=marker;m.sharedMaterials=mats;}
     foreach(var (key,x,y) in new[]{("axis",0f,4f),("east",30f,18.65f),("west",-30f,18.65f),("ceramic",-16.6f,18.65f),("solid",20.6f,18.65f)}){
      cam.transform.position=Site(x,y,1.65f);cam.transform.LookAt(Site(0,178,13.1f));course.Inspect(cam.transform.position);if(course.patches.Any(m=>m.enabled))throw new Exception("roof distance");
      foreach(bool port in new[]{false,true}){cam.fieldOfView=2*Mathf.Atan(18f/27/(port?1:16f/9))*Mathf.Rad2Deg;foreach(bool on in new[]{false,true}){group.SetActive(on);for(int j=0;j<4;j++)yield return null;Photo(cam,(on?"with-":"without-")+key,port);}}
     }
     for(int i=0;i<3;i++)shells[i].sharedMaterials=saved[i];UnityEngine.Object.Destroy(marker);
    }
}
