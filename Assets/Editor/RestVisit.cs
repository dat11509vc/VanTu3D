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

[InitializeOnLoad] public static class RestVisit{
    const string Key="east-rest-experience";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static RestVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=(tag=="v36"?EastGalleryEditor.Scenes:EastRestEditor.Scenes).Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Base()=>Begin("v36",EastGalleryEditor.Main);
    public static void Study()=>Begin("v37",EastRestEditor.Main);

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
        var poses=new (string,Vector3,Vector3)[]{
            ("entry",Site(48.2f,144.55f,1.8f),Site(60.8f,145.7f,2.10f)),("inside",Site(56.6f,144.8f,2.10f),Site(65.9f,146.2f,1.70f)),
            ("stair",Site(58.50f,135.3f,1.65f),Site(59.2f,145.3f,1.72f)),("seat",Site(60.4f,143.65f,2.1f),Site(65.92f,146.2f,1.54f)),
            ("outlook",Site(65.51f,146.2f,1.63f),Site(11,175,8.4f)),("from-gallery",Site(48.65f,138.85f,1.8f),Site(47.6f,151,2.35f)),
            ("axis",Site(0,108,1.65f),Site(0,179,14))};
        foreach(var (name,eye,look) in poses){
            cam.transform.position=eye;cam.transform.LookAt(look);course.Inspect(eye);
            for(int i=0;i<20;i++)yield return null;
            Photo(cam,name,false);Photo(cam,name,true);
        }
        var road=new List<string>{"x,site_y,collider,surface"};
        foreach(var (xx,yy) in new[]{(48f,135.2f),(58.5f,135.2f),(58.5f,137.98f)}){if(!Physics.Raycast(Site(xx,yy,1.5f),Vector3.down,out var hit,2f,~0,QueryTriggerInteraction.Ignore))throw new Exception("existing crosswalk");road.Add(FormattableString.Invariant($"{xx},{yy},{hit.collider.name},{hit.point.y:F6}"));}
        File.WriteAllLines(Path.Combine(EastRestEditor.Root,"Reports/"+Tag+"-crosswalk.csv"),road);
        if(Tag=="v36")yield break;
        var list=new List<string>{"station,x,site_y,foot_y,metres,bell_in_range"};var steps=new List<string>{"leg,x,site_y,foot_y"};
        float metres=0;
        IEnumerator Move(string label,float x,float y){
         for(int j=0;j<1200;j++){var p=actor.transform.position;var dir=new Vector2(x-p.x,y-p.z-148);
          if(dir.magnitude<.045f){motor.HardStop();app.RefreshInteraction();list.Add(FormattableString.Invariant($"{label},{p.x:F4},{p.z+148:F4},{p.y:F4},{metres:F4},{app.NearBell}"));yield break;}
          motor.SetIntent(dir.normalized,0);motor.Tick(1f/60);var q=actor.transform.position;metres+=new Vector2(p.x-q.x,p.z-q.z).magnitude;
          if(j%4==0)steps.Add(FormattableString.Invariant($"{label},{q.x:F4},{q.z+148:F4},{q.y:F4}"));if(j%16==0)yield return null;
         }throw new Exception("motor stuck at "+label+" "+actor.transform.position);
        }
        actor.enabled=false;actor.transform.position=Site(48,145.4f,.19f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
        var loop=new (string,float,float)[]{("gallery",48,145.4f),("west sill",51,145.4f),("mid incline",53,145.4f),("east sill",55,145.4f),("doorless entry",57,145.4f),("window seat",64.9f,146),("turn to stair",58.5f,145.4f),("top",58.5f,142.1f),("foot",58.5f,140.55f),("return bend",58.5f,135.2f),("E1 toe",48,135.2f),("E1 up",48,139),("gallery again",48,145.4f)};
        foreach(var (label,x,y) in loop){var iter=Move(label,x,y);while(iter.MoveNext())yield return null;
         if((label=="window seat"||label=="top")&&actor.transform.position.y<.44f)throw new Exception("did not reach rest floor");}
        foreach(var (name,x,y) in loop.Reverse()){var iter=Move("reverse "+name,x,y);while(iter.MoveNext())yield return null;
         if(name=="top"&&actor.transform.position.y<.44f)throw new Exception("cannot climb steps");}
        var rays=new List<string>{"section,x,site_y,expected,measured,collider"};
        void Surface(string section,float x,float y,float expected,string owner){
         if(!Physics.Raycast(Site(x,y,1.5f),Vector3.down,out var h,2f,~0,QueryTriggerInteraction.Ignore)||Mathf.Abs(h.point.y-expected)>.001f||h.collider.name!=owner)throw new Exception("surface "+section+" "+x+" "+y+" "+h.collider?.name+" "+h.point.y);
         rays.Add(FormattableString.Invariant($"{section},{x:F3},{y:F3},{expected:F5},{h.point.y:F5},{h.collider.name}"));
        }
        const string paving="REST causeway stair and paving";
        foreach(float y in new[]{144.28f,145.4f,146.52f})foreach(float x in new[]{50.99f,51.02f,51.5f,52f,53f,54f,54.98f,55.02f})
         Surface("crossing",x,y,x<51?.15f:x>55?.45f:.15f+(x-51)*.075f,x<51?"contact GALLERY_E floor":x>55?"contact REST_E plinth":paving);
        foreach(float x in new[]{57.39f,58.5f,59.61f})foreach(int j in new[]{0,1,2})Surface("stair",x,141f+j*.4f,.15f*(j+1),paving);
        Surface("return",58.5f,138.02f,.002f,paving);
        File.WriteAllLines(Path.Combine(EastRestEditor.Root,"Reports/loop.csv"),list);
        File.WriteAllLines(Path.Combine(EastRestEditor.Root,"Reports/footsteps.csv"),steps);
        File.WriteAllLines(Path.Combine(EastRestEditor.Root,"Reports/surfaces.csv"),rays);
    }
}
