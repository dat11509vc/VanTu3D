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

[InitializeOnLoad] public static class GardenPathsVisit{
    const string Key="garden-paths-review-v28";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static GardenPathsVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Run()=>Begin("study",GardenPathsEditor.Main);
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
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("VT_GARDEN_PATHS"),"Views",station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int j=0;j<15;j++)yield return null;
     var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     foreach(var rend in app.actor.GetComponentsInChildren<Renderer>())rend.enabled=false;
     var roots=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
     var narrow=roots.Single(q=>q.name=="Garden paths | narrow");var full=roots.Single(q=>q.name=="Garden paths | SC1 paving");
     var cam=new GameObject("Study camera 1.65 m").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
     UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
     var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
     foreach(var (station,eye,target) in new[]{
      ("fork",Site(1,9.8f,1.65f),Site(17,14,1.4f)),("east",Site(26,11.4f,1.65f),Site(30,23,1.3f)),
      ("return",Site(-30,39.5f,1.65f),Site(-29,19,1.2f)),("gate",Site(-3,31,1.65f),Site(-13,19,1.35f)),
      ("court",Site(0,48,1.65f),Site(0,19,2f))}){
      cam.transform.position=eye;cam.transform.LookAt(target);course.Inspect(eye);for(int j=0;j<24||stone.Busy;j++)yield return null;
      foreach(string state in new[]{"v28","ribbon","SC1"}){narrow.SetActive(state=="ribbon");full.SetActive(state=="SC1");for(int j=0;j<4;j++)yield return null;
       foreach(bool port in new[]{false,true}){cam.fieldOfView=2*Mathf.Atan(18f/26f/(port?1f:16f/9))*Mathf.Rad2Deg;Photo(cam,state+"-"+station,port);}
      }
     }
     var rows=new List<string>{"side,state,length_m,inside_selected_m,max_vertical_step_m"};
     var motor=app.Motor;var actor=app.actor;
     foreach(int sign in new[]{1,-1})foreach(var state in new[]{"v28","ribbon","SC1"}){
      narrow.SetActive(state=="ribbon");full.SetActive(state=="SC1");
      actor.enabled=false;actor.transform.position=Site(6*sign,11.5f,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<40;i++)motor.Tick(1f/60);
      double len=0,on=0;float rise=0;
      foreach(var goal in new[]{new Vector2(30*sign,11.5f),new(30*sign,38f)}){
       bool done=false;for(int i=0;i<2200;i++){
        var p=actor.transform.position;var delta=goal-new Vector2(p.x,p.z+148);if(delta.magnitude<.055f){motor.HardStop();done=true;break;}
        motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var q=actor.transform.position;var mid=(p+q)*.5f;
        float dx=Mathf.Abs(mid.x),y=mid.z+148;float step=Vector2.Distance(new(p.x,p.z),new(q.x,q.z));len+=step;rise=Mathf.Max(rise,Mathf.Abs(p.y-q.y));
        bool lane=dx>=6&&dx<=31.5f&&y>=10&&y<=13||dx>=28.5f&&dx<=31.5f&&y>=10&&y<=38;
        if(state!="v28"&&lane)on+=step;
       }if(!done)throw new Exception("garden route "+state);
      }
      rows.Add(FormattableString.Invariant($"{sign},{state},{len:F4},{on:F4},{rise:F4}"));yield return null;
     }
     File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("VT_GARDEN_PATHS"),"Reports/walk.csv"),rows);
    }
}
