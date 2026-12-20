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

[InitializeOnLoad] public static class RidgeVisit{
    const string Key="ridge-light-v22";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static RidgeVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Middle()=>Begin("middle",RidgeEditor.Prior);
    public static void Run()=>Begin("ridge",RidgeEditor.Main);
    public static void Baseline()=>Begin("v22",CentralHallEditor.Main);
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
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("VT_RIDGE_LIGHT"),"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int j=0;j<18;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     var actor=app.actor;var avatar=actor.GetComponentsInChildren<Renderer>().Where(rr=>rr.enabled).ToArray();foreach(var ren in avatar)ren.enabled=false;
     var cam=new GameObject("Timber frame eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
     UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
     var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=cam.transform;
     var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
     foreach(var (name,p,t,lens) in new(string,Vector3,Vector3,float)[]{
      ("pause",Site(0,181.5f,5.256f),Site(1,186,14),24),("east",Site(14,181.5f,5.256f),Site(-3.5f,182.2f,13.2f),25),
      ("enter",Site(-1.8f,174.8f,5.256f),Site(1.2f,184.5f,14.2f),25),("door",Site(0,171.5f,5.28f),Site(0,185.8f,5.85f),30),
      ("yard",Site(0,108,1.65f),Site(0,179,14),29)}){
      cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int j=0;j<28||stone.Busy;j++)yield return null;
      foreach(bool port in new[]{false,true}){
       cam.fieldOfView=2*Mathf.Atan(18f/lens/(port?1f:16f/9))*Mathf.Rad2Deg;Photo(cam,name,port);
      }
     }

     foreach(var ren in avatar)ren.enabled=true;
     var extra=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.name.StartsWith("UF1 spill")).ToArray();
     var uf=GameObject.Find("UF1 | central timber rise");
     var stats=new List<string>{"station,mode,sample,draw_calls,setpass,triangles"};
     var poses=new List<string>{"screen,station,eye_x,eye_y,site_north,up_deg,yaw,zoom"};
     foreach(var (key,x,y,pitch,yaw) in new[]{("look",0f,181.5f,-59f,10f),("crossbeam",-1.6f,180,-49f,17f),("turn",13f,181.5f,-28f,-76f),("threshold",0f,171.5f,13f,0f),("axis",0f,108f,-3f,0f)}){
      actor.enabled=false;actor.transform.position=Site(x,y,y>160?3.705f:.04f);actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
      for(int j=0;j<35;j++)app.Motor.Tick(1f/60);
      foreach(bool port in new[]{false,true}){
       int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Pitch=13;app.Follow.Yaw=yaw;
       var setting=actor.GetComponent<R32ViewSettings>();app.Follow.Orbit(new Vector2(0,(13-pitch)*420/setting.pitchPerScreen),1,1);
       for(int j=0;j<180;j++)app.Follow.Tick(1f/60,port,false,Vector3.zero);
       cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;course.Inspect(cam.transform.position);
       for(int j=0;j<18||stone.Busy;j++)yield return null;
       var pos=cam.transform.position;poses.Add(FormattableString.Invariant($"{port},{key},{pos.x:F4},{pos.y:F4},{pos.z+148:F4},{Mathf.Asin(cam.transform.forward.y)*Mathf.Rad2Deg:F3},{app.Follow.Yaw:F3},{app.Follow.ActualDistance:F4}"));
       if(range)range.Evaluate();Photo(cam,"player-"+key,port);
       if(Tag=="ridge"&&port&&(key=="look"||key=="approach"||key=="rear")){
        var patch=GameObject.Find("RL | incident upper light");if(!patch)throw new Exception("No receiver lighting");patch.SetActive(false);Photo(cam,"without-field-"+key,true);patch.SetActive(true);
       }
       if(uf){
        var rr=uf.GetComponent<MeshRenderer>();var prior=rr.sharedMaterial;var mark=new Material(Shader.Find("Hidden/VanTu/Frame stations"));rr.sharedMaterial=mark;
        Photo(cam,"mask-"+key,port);rr.sharedMaterial=prior;UnityEngine.Object.Destroy(mark);
        
       }
       if(port)continue;
       var target=new RenderTexture(960,540,24);target.Create();var old=app.view.targetTexture;app.view.targetTexture=target;
       foreach(bool on in new[]{true}){
        if(range){range.enabled=false;range.Evaluate();if(!on)foreach(var l in extra)l.enabled=false;}for(int j=0;j<48;j++){yield return null;if(j>=20)stats.Add($"{key},{on},{j},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles}");}
       }
       if(range){range.enabled=true;range.Evaluate();}app.view.targetTexture=old;target.Release();UnityEngine.Object.Destroy(target);
      }
     }
     if(range){
      range.enabled=false;var samples=new List<string>{"site_y,weight,key_intensity,both_on"};
      foreach(float north in new[]{105f,132f,138f,145f,150f,156f,170f,181.5f,150f,105f}){
       cam.transform.position=Site(0,north,1.65f);range.Evaluate();samples.Add(FormattableString.Invariant($"{north},{range.Weight:F4},{range.emitters[0].intensity:F4},{range.emitters.All(l=>l.enabled)}"));
       if(north<=132&&range.emitters.Any(l=>l.enabled)||north>=156&&!range.emitters.All(l=>l.enabled))throw new Exception("range gate");
      }
      File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("VT_RIDGE_LIGHT"),"Reports/spill-range.csv"),samples);
     }
     string output=Path.Combine(Environment.GetEnvironmentVariable("VT_RIDGE_LIGHT"),"Reports");File.WriteAllLines(Path.Combine(output,Tag+"-follow.csv"),poses);File.WriteAllLines(Path.Combine(output,Tag+"-cost.csv"),stats);
    }
}
