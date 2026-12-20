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

[InitializeOnLoad] public static class WestWelcomeVisit{
    const string Key="wp1-official-walk";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static WestWelcomeVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    
    public static void Candidate()=>Begin("v34",WestWelcomeEditor.Main);
    public static void Base()=>Begin("v33",InnerTiesEditor.Main);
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
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("VT_WEST_WELCOME"),"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     bool built=Tag=="v34";var cc=app.actor;var motor=app.Motor;var follow=app.Follow;var solver=app.view.GetComponent<SiteCameraClearance>();
     if(Vector2.Distance(new(cc.transform.position.x,cc.transform.position.z),new(0,-144))>.12f)throw new Exception("spawn");
     var cam=new GameObject("WP1 witness").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
     UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
     var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;var avatar=cc.GetComponentsInChildren<Renderer>();
     foreach(var ren in avatar)ren.enabled=false;
     foreach(var (k,x,y,h,tx,ty,tz) in new[]{
      ("axis",0f,35f,1.65f,0f,178f,14f),("opening",-30f,15f,1.65f,-30f,44f,1.65f),("fork",-30f,28.7f,1.65f,-60f,28f,1.9f),
      ("arrival",-44f,33.1f,1.65f,-62f,26.5f,2.2f),("porch",-53.8f,29.9f,2.10f,-67f,29.7f,1.95f),("north",-60f,40f,1.65f,-65f,28f,2.02f),
      ("return",-65.5f,31.6f,2.10f,0f,178f,14f),("desk",-54.22f,26.40f,2.10f,-55.43f,26.40f,2.13f)}){
      cam.transform.position=Site(x,y,h);cam.transform.LookAt(Site(tx,ty,tz));vis.Inspect(cam.transform.position);
      for(int j=0;j<12||stone.Busy;j++)yield return null;
      foreach(bool port in new[]{false,true}){cam.fieldOfView=2*Mathf.Atan(18f/25/(port?1:16f/9))*Mathf.Rad2Deg;Photo(cam,k,port);}
     }
     foreach(var ren in avatar)ren.enabled=true;
     if(!built)yield break;
     var surfaces=new List<string>{"x,site_y,expected_h,measured_h,owner"};
     foreach(float y in new[]{27.40f,28.70f,30f})for(int i=0;i<=20;i++){
      float x=-51.98f+i*.497f, expected=.003f+(-42-x)*.0447f;
      if(!Physics.Raycast(Site(x,y,3),Vector3.down,out var hit,5,1<<10)||Mathf.Abs(hit.point.y-expected)>.002f||hit.collider.name!="WP1__Ashlar")throw new Exception("ramp");
      surfaces.Add(FormattableString.Invariant($"{x:F4},{y:F4},{expected:F5},{hit.point.y:F5},{hit.collider.name}"));
     }
     var walk=new List<string>{"station,x,site_y,foot,route_m"};float length=0;
     var atCamera=new List<string>{"station,format,native_m,limited_m"};
     foreach(var (k,x,y,h,yaw) in new[]{
      ("gate",0f,11.5f,0f,-90f),("west",-30f,11.5f,0f,0f),("turn",-30f,28.7f,0f,-90f),("grade",-41.5f,28.7f,0f,-90f),("mid",-47f,28.7f,.226f,-90f),
      ("top",-53.95f,28.7f,.45f,-90f),("counter",-54.04f,25.5f,.45f,-90f),("reader",-54.18f,26.42f,.45f,-90f),("elbow",-54.05f,30f,.45f,-90f),
      ("shade",-65.5f,30f,.45f,-90f),("bench",-70.9f,30.15f,.45f,-168f),("head",-65.5f,30.15f,.45f,0f),("step2",-65.5f,32.24f,.30f,0f),
      ("step1",-65.5f,32.68f,.15f,0f),("cross",-65.5f,40f,0f,0f),("up",-65.5f,30.05f,.45f,180f),("reverse",-54.02f,30.05f,.45f,90f),
      ("ramp-down",-53.95f,28.7f,.45f,90f),("mid-down",-47f,28.7f,.226f,90f),("fork-back",-30f,28.7f,0f,0f),("inner",-30f,40f,0f,0f),
      ("axis",0f,40f,0f,0f),("stairs",0f,143f,0f,0f),("temple",0f,172.6f,3.63f,0f)}){
      bool arrived=false;for(int j=0;j<4250;j++){var p=cc.transform.position;var delta=new Vector2(x-p.x,y-p.z-148);if(delta.magnitude<.075f){arrived=true;motor.HardStop();break;}
       motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var diff=cc.transform.position-p;length+=new Vector2(diff.x,diff.z).magnitude;if(j%30==0)yield return null;
      }if(!arrived)throw new Exception("motor stopped "+k+" "+cc.transform.position);
      for(int j=0;j<30;j++)motor.Tick(1f/60);var loc=cc.transform.position;if(Mathf.Abs(loc.y-h-.025f)>.12f)throw new Exception("height "+k+" "+loc);
      walk.Add(FormattableString.Invariant($"{k},{loc.x:F4},{loc.z+148:F4},{loc.y:F4},{length:F4}"));
      if(!new[]{"turn","counter","reader","bench","cross","temple"}.Contains(k))continue;
      foreach(bool port in new[]{false,true}){
       int w=port?540:960,hh=port?960:540;app.OverrideViewport(w,hh,new Rect(0,0,w,hh));app.view.aspect=(float)w/hh;
       follow.Yaw=yaw;follow.Pitch=k=="reader"?2:12;for(int j=0;j<150;j++){follow.Tick(1f/60,port,true,Vector3.zero);solver.Resolve(1f/60);}
       cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;vis.Inspect(cam.transform.position);for(int j=0;j<8||stone.Busy;j++)yield return null;Photo(app.view,"play-"+k,port);
       if(k=="reader"||k=="bench"||k=="turn"){var read=UnityEngine.Object.FindAnyObjectByType<WelcomeMapView>();read.enabled=false;Photo(app.view,"without-reading-"+k,port);read.enabled=true;}
       atCamera.Add(FormattableString.Invariant($"{k},{port},{follow.ActualDistance:F4},{solver.ObservedLength:F4}"));
      }
     }
     string dir=Path.Combine(WestWelcomeEditor.Root,"Reports");File.WriteAllLines(Path.Combine(dir,"walk.csv"),walk);File.WriteAllLines(Path.Combine(dir,"ramp.csv"),surfaces);File.WriteAllLines(Path.Combine(dir,"camera.csv"),atCamera);
    }
}
