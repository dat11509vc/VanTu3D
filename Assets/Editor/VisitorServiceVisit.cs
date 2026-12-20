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

[InitializeOnLoad] public static class VisitorServiceVisit{
    const string Key="mp1-service-v39-proof";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static VisitorServiceVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=(tag.StartsWith("v38")?WestRestEditor.Scenes:VisitorServiceEditor.Scenes).Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Base()=>Begin("v38",WestRestEditor.Main);
    public static void Study()=>Begin("v39",VisitorServiceEditor.Main);
    public static void ContextBefore()=>Begin("v38-context",WestRestEditor.Main);
    public static void ContextAfter()=>Begin("v39-context",VisitorServiceEditor.Main);

    static void Finish(int code){
        SessionState.EraseString(Key);
        EditorBuildSettings.scenes=VisitorServiceEditor.Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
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
        File.WriteAllBytes(Path.Combine(VisitorServiceEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int i=0;i<15;i++)yield return null;var rp=QualitySettings.renderPipeline;var actor=app.actor;var motor=app.Motor;
        app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
        var cam=new GameObject("Survey eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=cam.transform;
        var poses=new (string,Vector3,Vector3)[]{
           ("fork",Site(30,28.7f,1.65f),Site(62,26,2.5f)),("approach",Site(42.3f,27.45f,1.65f),Site(56.5f,26.4f,2.12f)),
           ("porch",Site(53.9f,26.6f,2.10f),Site(59.1f,27.25f,1.95f)),("turn",Site(59.64f,29.69f,2.10f),Site(60.79f,28.07f,1.94f)),
           ("north",Site(56.6f,37.8f,1.65f),Site(59.4f,29.3f,2.15f)),("service",Site(79.2f,31.36f,1.65f),Site(73.1f,25.8f,2.28f)),
           ("landing",Site(75.88f,24.05f,2.10f),Site(72.40f,23.61f,1.85f)),("toward-gate",Site(0,68,1.65f),Site(0,21,3.5f)),
           ("axis",Site(0,26,1.65f),Site(0,179,14))};
        if(Tag.EndsWith("-context")) poses=new (string,Vector3,Vector3)[]{
            ("south-wings",Site(0,142,1.65f),Site(0,22,4)),
            ("through-gate",Site(0,11.5f,1.65f),Site(0,174,12)),
            ("nw-public",Site(-40,190,1.65f),Site(-62,198,2.5f)),
            ("nw-lane",Site(-82,199,1.65f),Site(-60,198,2)),
            ("utilities",Site(79,194,1.65f),Site(65,200,2))};
        foreach(var (name,eye,look) in poses){
            cam.transform.position=eye;cam.transform.LookAt(look);course.Inspect(eye);
            for(int i=0;i<20;i++)yield return null;
            Photo(cam,name,false);Photo(cam,name,true);
        }
        if(Tag=="v38" || Tag.EndsWith("-context"))yield break;
        var list=new List<string>{"station,x,site_y,foot_y,metres,bell_in_range"};var steps=new List<string>{"leg,x,site_y,foot_y"};
        float metres=0;
        IEnumerator Move(string label,float x,float y){
         for(int j=0;j<1200;j++){var p=actor.transform.position;var dir=new Vector2(x-p.x,y-p.z-148);
          if(dir.magnitude<.045f){motor.HardStop();app.RefreshInteraction();list.Add(FormattableString.Invariant($"{label},{p.x:F4},{p.z+148:F4},{p.y:F4},{metres:F4},{app.NearBell}"));yield break;}
          motor.SetIntent(dir.normalized,0);motor.Tick(1f/60);var q=actor.transform.position;metres+=new Vector2(p.x-q.x,p.z-q.z).magnitude;
          if(j%4==0)steps.Add(FormattableString.Invariant($"{label},{q.x:F4},{q.z+148:F4},{q.y:F4}"));if(j%16==0)yield return null;
         }throw new Exception("motor stuck at "+label+" "+actor.transform.position);
        }
        void Reset(float x,float y){actor.enabled=false;actor.transform.position=Site(x,y,.05f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);}
        var guests=new (string,float,float)[]{("G1",0,11.5f),("east turn",30,11.5f),("east ribbon",30,28.7f),("branch",31.50f,28.7f),("mid path",42.9f,27.27f),("west porch",52.4f,26.25f),("outer opening",57.65f,26.25f),("lobby turn",57.65f,29.83f),("around screen",59.75f,29.83f),("guest door",60.24f,28.11f),("leave doors",59.75f,29.83f),("turn back",57.65f,29.83f),("guest return",57.65f,26.25f),("porch again",54.65f,26.25f),("wait",54.65f,22.5f),("north steps",54.75f,32f),("exit",54.75f,39.6f)};
        var staff=new (string,float,float)[]{("lane",82,38),("lane turn",82,31.6f),("lower landing",76.05f,31.6f),("upper landing",76.05f,23.65f),("staff door",72.98f,23.65f)};
        foreach(bool publicSide in new[]{true,false}){
         Reset(publicSide?0:82,publicSide?4:38);metres=0;var route=publicSide?guests:staff;
         foreach(var (label,x,y) in route){
          var leg=Move(label,x,y);while(leg.MoveNext())yield return null;
          if(label=="guest door"||label=="staff door"){
           if(actor.transform.position.y<.44f)throw new Exception("unreached raised threshold");
           var d=publicSide?Vector2.right:Vector2.left;motor.SetIntent(d,0);for(int j=0;j<100;j++)motor.Tick(1f/60);motor.HardStop();var pos=actor.transform.position;
           if(publicSide?(pos.x>=60.7f||pos.x<60.20f):(pos.x<=72.5f||pos.x>73))throw new Exception("threshold penetration or premature stop: "+pos);
           var origin=actor.transform.position+Vector3.up; if(!Physics.Raycast(origin,new Vector3(d.x,0,0),out var h,1.2f,~(1<<actor.gameObject.layer),QueryTriggerInteraction.Ignore)||h.collider.name!="VS | "+(publicSide?"guest inner doors":"staff doors"))throw new Exception("wrong closed leaf "+h.collider?.name);
           list.Add(FormattableString.Invariant($"{label} contact,{pos.x:F4},{pos.z+148:F4},{pos.y:F4},{metres:F4},{app.NearBell}"));
          }
         }
         foreach(var (label,x,y) in route.Reverse()){var leg=Move("reverse "+label,x,y);while(leg.MoveNext())yield return null;}
        }
        File.WriteAllLines(Path.Combine(VisitorServiceEditor.Root,"Reports/walk.csv"),list);File.WriteAllLines(Path.Combine(VisitorServiceEditor.Root,"Reports/feet.csv"),steps);
        var rays=new List<string>{"section,x,site_y,expected,actual,owner"};
        void Probe(string label,float x,float y,float expected,string owner){
         if(!Physics.Raycast(Site(x,y,1.20f),Vector3.down,out var h,2f,~0,QueryTriggerInteraction.Ignore)||h.collider.name!=owner||Mathf.Abs(h.point.y-expected)>.001f)throw new Exception("surface "+label+" "+x+" / "+h.collider?.name+" / "+h.point.y);
         rays.Add(FormattableString.Invariant($"{label},{x:F4},{y:F4},{expected:F5},{h.point.y:F5},{h.collider.name}"));
        }
        const string newPath="Guest and service approaches";
        foreach(float dx in new[]{.05f,4.1f,8.3f,11.51f,13f,17.6f,20.48f}){
         float t=dx/20.5f,y=28.70f-2.45f*t*t*(3-2*t);foreach(float lane in new[]{-1.16f,0,1.16f})Probe("guest",31.5f+dx,y+lane,.003f+.447f*Mathf.Max(0,(31.5f+dx-43)/9),newPath);
        }
        foreach(float x in new[]{75.15f,76.05f,76.95f})foreach(float y in new[]{24.62f,26f,28f,30f,30.58f})Probe("service",x,y,.45f*(30.6f-y)/6,newPath);
        foreach(float x in new[]{53.7f,54.75f,55.8f})for(int j=0;j<3;j++)Probe("north",x,32.2f+j*.4f,.45f-j*.15f,newPath);
        File.WriteAllLines(Path.Combine(VisitorServiceEditor.Root,"Reports/surfaces.csv"),rays);
    }
}
