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

[InitializeOnLoad] public static class SouthWingsVisit{
    const string Key="south-wings-visit-v27";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static SouthWingsVisit(){EditorApplication.update+=Tick;}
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
     foreach(var (name,p,t,lens) in new(string,Vector3,Vector3,float)[]{
      ("porch",Site(0,168.2f,5.28f),Site(0,20,3.2f),32),("step",Site(0,145.1f,1.65f),Site(0,20,3.2f),32),
      ("inside",Site(-16,42,1.65f),Site(-4,20,2.4f),26),("east",Site(37,10,1.65f),Site(24,22,1.6f),25),
      ("west",Site(-30,31,1.65f),Site(-16.6f,20,1.55f),25),("axis",Site(0,4,1.65f),Site(0,169,11),27),
      ("lattice",Site(-16.6f,18.65f,1.65f),Site(0,179,18),27),("solid",Site(22.5f,18.65f,1.65f),Site(0,179,18),27)}){
      cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int j=0;j<28||stone.Busy;j++)yield return null;
      foreach(bool port in new[]{false,true}){
       cam.fieldOfView=2*Mathf.Atan(18f/lens/(port?1f:16f/9))*Mathf.Rad2Deg;Photo(cam,name,port);

      }
     }

     foreach(var ren in avatar)ren.enabled=true;
     var limiter=app.view.GetComponent<HallCameraClearance>();var motor=app.Motor;var a=app.actor;if(Mathf.Abs(a.transform.position.z+144)>.12f)throw new Exception("spawn");motor.HardStop();
     var rows=new List<string>{"stop,x,site_y,foot,length"};float distance=0;var feet=new List<string>{"site_y,foot,dy"};var cams=new List<string>{"station,portrait,eye_site_y,eye_height,boom"};for(int j=0;j<35;j++)motor.Tick(1f/60);
     foreach(var (name,x,y,yaw) in new[]{("G1",0f,16f,0f),("axis-in",0f,30f,0f),("east-in",30f,33f,180f),("east-out",30f,9f,180f),("west-out",-30f,9f,0f),("west-in",-30f,33f,0f),("west-cross",-30f,40f,0f),("yard",0f,40f,0f),("foot",0f,145f,180f),("hall",0f,169.2f,180f)}){
      bool reached=false;for(int i=0;i<3500;i++){
       var p=a.transform.position;var delta=new Vector2(x-p.x,y-p.z-148);
       if(delta.magnitude<.08f){motor.HardStop();reached=true;break;}
       motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var q=a.transform.position-p;distance+=new Vector2(q.x,q.z).magnitude;feet.Add(FormattableString.Invariant($"{a.transform.position.z+148:F4},{a.transform.position.y:F4},{q.y:F5}"));if(i%20==0)yield return null;
      }if(!reached)throw new Exception("stopped "+name+" "+a.transform.position);
      var loc=a.transform.position;rows.Add(FormattableString.Invariant($"{name},{loc.x:F4},{loc.z+148:F4},{loc.y:F4},{distance:F4}"));
      if(name!="east-in"&&name!="west-out"&&name!="hall")continue;
      foreach(bool port in new[]{false,true}){int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=13;for(int i=0;i<150;i++){app.Follow.Tick(1f/60,port,false,Vector3.zero);if(limiter)limiter.Resolve(1f/60);}cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;course.Inspect(cam.transform.position);for(int j=0;j<12||stone.Busy;j++)yield return null;Photo(cam,"player-"+name,port);var eye=cam.transform.position;cams.Add(FormattableString.Invariant($"{name},{port},{eye.z+148:F4},{eye.y:F4},{(limiter?limiter.ObservedLength:app.Follow.ActualDistance):F3}"));}
     }
     var checks=new List<string>{"x,direction,stop_y,passed"};
     foreach(int dir in new[]{1,-1})foreach(float x in new[]{-46f,-36f,-32.55f,-31.5f,-30f,-28.5f,-27.45f,-16.6f,0f,16.6f,27.45f,28.5f,30f,31.5f,32.55f,36f,46f}){
      a.enabled=false;a.transform.position=Site(x,20-3*dir,.065f);a.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<25;j++)motor.Tick(1f/60);
      motor.SetIntent(Vector2.up*dir,0);for(int j=0;j<105;j++)motor.Tick(1f/60);motor.HardStop();float end=a.transform.position.z+148;
      bool pass=dir*(end-20)>1;bool opening=x==0||Mathf.Abs(x)>45||Mathf.Abs(Mathf.Abs(x)-30)<=1.5f;
      if(pass!=(Tag=="v26"||opening))throw new Exception($"cross {x},{dir} at {end}");
      checks.Add(FormattableString.Invariant($"{x},{dir},{end:F4},{pass}"));
     }
     string report=Path.Combine(Environment.GetEnvironmentVariable("VT_SOUTH_WINGS"),"Reports");File.WriteAllLines(Path.Combine(report,Tag+"-walk.csv"),rows);File.WriteAllLines(Path.Combine(report,Tag+"-contacts.csv"),checks);
    }
}
