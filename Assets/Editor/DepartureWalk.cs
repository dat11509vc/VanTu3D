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

[InitializeOnLoad] public static class DepartureWalk{
    const string Key="v26-departure-walk";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static DepartureWalk(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Fixed()=>Begin("clear",DepartureEditor.Main);
    public static void Run()=>Begin("v25",RearHallEditor.Main);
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
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("VT_DEPARTURE"),"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int j=0;j<18;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     var actor=app.actor;var avatar=actor.GetComponentsInChildren<Renderer>().Where(rr=>rr.enabled).ToArray();foreach(var ren in avatar)ren.enabled=false;
     var cam=new GameObject("Timber frame eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
     UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
     var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
     foreach(var (name,p,t,lens) in new(string,Vector3,Vector3,float)[]{
      ("center",Site(0,181.5f,5.26f),Site(0,167,6.1f),26),("side",Site(13,181.5f,5.25f),Site(7,172.9f,6.5f),26),("close",Site(6,176,5.25f),Site(7,172.9f,5.45f),28),
      ("leaf",Site(1.45f,175.55f,5.26f),Site(2.1f,173.1f,5.45f),26),("transom",Site(1.2f,178.3f,5.26f),Site(0,173,9.55f),28),("porch",Site(0,168.2f,5.28f),Site(0,145,.3f),26)}){
      cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int j=0;j<28||stone.Busy;j++)yield return null;
      foreach(bool port in new[]{false,true}){
       cam.fieldOfView=2*Mathf.Atan(18f/lens/(port?1f:16f/9))*Mathf.Rad2Deg;Photo(cam,name,port);

      }
     }

     foreach(var ren in avatar)ren.enabled=true;
     var limiter=app.view.GetComponent<HallCameraClearance>();var motor=app.Motor;var a=app.actor;a.enabled=false;a.transform.position=Site(0,181.5f,3.7f);a.enabled=true;Physics.SyncTransforms();motor.HardStop();
     var rows=new List<string>{"stop,x,site_y,foot,length"};float distance=0;var feet=new List<string>{"site_y,foot,dy"};var cams=new List<string>{"station,portrait,eye_site_y,eye_height,boom"};for(int j=0;j<35;j++)motor.Tick(1f/60);
     foreach(var (name,x,y,yaw) in new[]{("pause",0f,181.5f,180f),("back-of-door",0f,176f,180f),("threshold",0f,173f,180f),("inner-porch",0f,170.4f,180f),("colonnade",0f,166.2f,180f),("edge",0f,162.5f,180f),("descent",0f,156.4f,180f),("foot",0f,145f,180f),("court",0f,108f,180f),("G1",0f,4f,180f)}){
      bool reached=false;for(int i=0;i<3500;i++){
       var p=a.transform.position;var delta=new Vector2(x-p.x,y-p.z-148);
       if(delta.magnitude<.08f){motor.HardStop();reached=true;break;}
       motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var q=a.transform.position-p;distance+=new Vector2(q.x,q.z).magnitude;feet.Add(FormattableString.Invariant($"{a.transform.position.z+148:F4},{a.transform.position.y:F4},{q.y:F5}"));if(i%20==0)yield return null;
      }if(!reached)throw new Exception("stopped "+name+" "+a.transform.position);
      var loc=a.transform.position;rows.Add(FormattableString.Invariant($"{name},{loc.x:F4},{loc.z+148:F4},{loc.y:F4},{distance:F4}"));
      if(name=="G1")continue;
      foreach(bool port in new[]{false,true}){int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=13;for(int i=0;i<150;i++){app.Follow.Tick(1f/60,port,false,Vector3.zero);if(limiter)limiter.Resolve(1f/60);}cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;course.Inspect(cam.transform.position);for(int j=0;j<12||stone.Busy;j++)yield return null;Photo(cam,"player-"+name,port);var eye=cam.transform.position;cams.Add(FormattableString.Invariant($"{name},{port},{eye.z+148:F4},{eye.y:F4},{(limiter?limiter.ObservedLength:app.Follow.ActualDistance):F3}"));}
     }
     string report=Path.Combine(Environment.GetEnvironmentVariable("VT_DEPARTURE"),"Reports");File.WriteAllLines(Path.Combine(report,Tag+"-walk.csv"),rows);File.WriteAllLines(Path.Combine(report,Tag+"-steps.csv"),feet);File.WriteAllLines(Path.Combine(report,Tag+"-camera.csv"),cams);
    }
}
