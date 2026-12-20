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

[InitializeOnLoad] public static class RestWestSurvey{
    const string Key="rest-west-context";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static RestWestSurvey(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=(tag=="v36"?EastGalleryEditor.Scenes:EastRestEditor.Scenes).Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Inspect()=>Begin("west",EastRestEditor.Main);
    static void Finish(int code){
        SessionState.EraseString(Key);
        EditorBuildSettings.scenes=EastRestEditor.Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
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
        File.WriteAllBytes(Path.Combine(EastRestEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int i=0;i<15;i++)yield return null;var rp=QualitySettings.renderPipeline;var actor=app.actor;var motor=app.Motor;
        app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
        var cam=new GameObject("Survey eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=cam.transform;
        var edges=new List<string>{"x,from_y,toward,final_y,foot_h"};
        foreach(float ex in new[]{51.55f,52.75f,54.4f})foreach(float sg in new[]{1f,-1f}){
         float start=sg>0?143.35f:147.50f;actor.enabled=false;actor.transform.position=Site(ex,start,.05f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
         for(int j=0;j<30;j++)motor.Tick(1f/60);motor.SetIntent(new Vector2(0,sg),0);
         for(int j=0;j<76;j++)motor.Tick(1f/60);motor.HardStop();var q=actor.transform.position;
         edges.Add(FormattableString.Invariant($"{ex:F3},{start:F3},{sg},{q.z+148:F4},{q.y:F4}"));
        }
        File.WriteAllLines(Path.Combine(EastRestEditor.Root,"Reports/across-causeway.csv"),edges);
        actor.enabled=false;actor.transform.position=Site(-48,145.5f,.19f);actor.enabled=true;Physics.SyncTransforms();
        var west=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();for(int i=0;i<500&&!west.Bound;i++)yield return null;if(!west.Bound)throw new Exception("west gallery not loaded");
        var stations=new[]{("west-entry",Site(-48.2f,145.4f,1.8f),Site(-61,146,2)),("bell-view",Site(-61,143.1f,2.1f),Site(-59,106,7)),("hall-view",Site(-55.6f,148.9f,2.10f),Site(-10,176,12))};
        foreach(var (name,eye,aim) in stations){cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);for(int i=0;i<18;i++)yield return null;Photo(cam,name,false);}
        var report=new List<string>{"section,x,site_y,ground,owner"};
        foreach(float xx in new[]{-50.99f,-51.01f,-53f,-54.99f,-55.01f,-60f}){
            if(!Physics.Raycast(Site(xx,145.4f,1.2f),Vector3.down,out var h,2f,~0,QueryTriggerInteraction.Ignore))throw new Exception("west ground");
            report.Add(FormattableString.Invariant($"crossing,{xx:F3},145.4,{h.point.y:F4},{h.collider.name}"));
        }
        actor.enabled=false;actor.transform.position=Site(-53,145.4f,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
        for(int i=0;i<40;i++)motor.Tick(1f/60);motor.SetIntent(Vector2.left,0);for(int i=0;i<120;i++)motor.Tick(1f/60);motor.HardStop();
        var pos=actor.transform.position;
        File.WriteAllLines(Path.Combine(EastRestEditor.Root,"Reports/west-crossing.csv"),report);
        File.WriteAllText(Path.Combine(EastRestEditor.Root,"Reports/west-access.txt"),FormattableString.Invariant($"from x=-53.0000 to x={pos.x:F4} site_y={pos.z+148:F4} foot={pos.y:F4}"));
    }
}
