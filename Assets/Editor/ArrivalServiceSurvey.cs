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

[InitializeOnLoad] public static class ArrivalServiceSurvey{
    const string Key="v38-east-arrival-site";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static ArrivalServiceSurvey(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=(tag=="v37"?EastRestEditor.Scenes:WestRestEditor.Scenes).Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Inspect()=>Begin("arrival",WestRestEditor.Main);
    static void Finish(int code){
        SessionState.EraseString(Key);
        EditorBuildSettings.scenes=WestRestEditor.Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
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
        cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(WestRestEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int i=0;i<15;i++)yield return null;var rp=QualitySettings.renderPipeline;var actor=app.actor;var motor=app.Motor;
        app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
        var cam=new GameObject("Survey eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=cam.transform;
        var route=new List<string>{"label,x,site_y,foot,m"};
        float metres=0;foreach(var (name,x,y) in new[]{("gate",0f,11.5f),("east garden approach",30f,11.5f),("east garden opening",30f,28.7f),("south service edge",51.9f,28.7f),("service centre",63f,26f)}){
         for(int k=0;;k++){if(k>1800)throw new Exception("stalled before "+name);var p=actor.transform.position;var d=new Vector2(x-p.x,y-p.z-148);if(d.magnitude<.06f)break;
          motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var q=actor.transform.position;metres+=new Vector2(q.x-p.x,q.z-p.z).magnitude;if(k%15==0)yield return null;}
         motor.HardStop();var end=actor.transform.position;route.Add(FormattableString.Invariant($"{name},{end.x:F3},{end.z+148:F3},{end.y:F3},{metres:F3}"));
        }
        foreach(var (name,eye,target) in new[]{("east-service",Site(30,28.7f,1.65f),Site(62,26,2.5f)),("west-welcome",Site(-30,28.7f,1.65f),Site(-62,26,2.5f)),("site-to-gate",Site(54,27.1f,1.65f),Site(0,21.1f,3f))}){
         cam.transform.position=eye;cam.transform.LookAt(target);course.Inspect(eye);for(int i=0;i<20;i++)yield return null;
         Photo(cam,name,false);
        }
        File.WriteAllLines(Path.Combine(WestRestEditor.Root,"Reports/service-site-walk.csv"),route);
        var ground=new List<string>{"x,site_y,first_collider_from_8m,height"};foreach(float x in new[]{53f,60f,66f,73f})foreach(float y in new[]{21f,26f,31f}){
         if(!Physics.Raycast(Site(x,y,8),Vector3.down,out var h,10f,~0,QueryTriggerInteraction.Ignore))throw new Exception("service ground");ground.Add(FormattableString.Invariant($"{x},{y},{h.collider.name},{h.point.y:F4}"));
        }File.WriteAllLines(Path.Combine(WestRestEditor.Root,"Reports/service-site-ground.csv"),ground);
    }
}
