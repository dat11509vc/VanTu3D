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

[InitializeOnLoad] public static class RearScreenVisit{
    const string Key="rear-wall-on-v24";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static RearScreenVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Baseline()=>Begin("v24",GableHallEditor.Main);
    public static void Run()=>Begin("HB1",RearScreenEditor.Main);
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
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("VT_REAR_SCREEN"),"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int j=0;j<18;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     var actor=app.actor;var avatar=actor.GetComponentsInChildren<Renderer>().Where(rr=>rr.enabled).ToArray();foreach(var ren in avatar)ren.enabled=false;
     var cam=new GameObject("Timber frame eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
     UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
     var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
     foreach(var (name,p,t,lens) in new(string,Vector3,Vector3,float)[]{
      ("east",Site(14,187.8f,5.25f),Site(7,197.29f,6.75f),25),("west",Site(-14,187.8f,5.25f),Site(0,197.29f,6.75f),25),
      ("along",Site(15,194.8f,5.25f),Site(2,197.29f,5.9f),26),("foot",Site(-2.4f,194.8f,5.25f),Site(0,197.29f,5.2f),29),
      ("pause",Site(0,181.5f,5.25f),Site(0,186,6.5f),29),("entry",Site(0,171.5f,5.28f),Site(0,186,6.5f),26),
      ("outside",Site(5.1f,199.15f,5.25f),Site(0,197.71f,6.4f),24),("nt1",Site(0,225.36f,2.138f),Site(0,197.8f,6),26)}){
      cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int j=0;j<28||stone.Busy;j++)yield return null;
      foreach(bool port in new[]{false,true}){
       cam.fieldOfView=2*Mathf.Atan(18f/lens/(port?1f:16f/9))*Mathf.Rad2Deg;Photo(cam,name,port);
        if(Tag=="HB1"&&!port&&(name=="east"||name=="along"||name=="foot")){
         var group=GameObject.Find("HB1 | inner rear wall");var renderers=group.GetComponentsInChildren<MeshRenderer>();
         var block=new MaterialPropertyBlock();block.SetFloat("_LocalField",0);
         foreach(var g in renderers)g.SetPropertyBlock(block);Photo(cam,name+"-ambient",port);foreach(var g in renderers)g.SetPropertyBlock(null);
        }
      }
     }

     foreach(var ren in avatar)ren.enabled=true;
     var motor=app.Motor;var a=app.actor;a.enabled=false;a.transform.position=Site(0,170.4f,3.7f);a.enabled=true;Physics.SyncTransforms();motor.HardStop();
     var rows=new List<string>{"stop,x,site_y,foot,length"};float distance=0;
     foreach(var (name,x,y,yaw) in new[]{("center",0f,181.5f,0f),("east",14f,181.5f,-8f),("east-back",14f,191.7f,-25f),("east-close",7f,195.2f,-70f),("door",0f,195.2f,0f),("west-back",-14f,191.7f,58f),("west",-14f,181.5f,8f),("center-return",0f,181.5f,0f),("porch",0f,170.4f,0f)}){
      bool reached=false;for(int i=0;i<3500;i++){
       var p=a.transform.position;var delta=new Vector2(x-p.x,y-p.z-148);
       if(delta.magnitude<.08f){motor.HardStop();reached=true;break;}
       motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var q=a.transform.position-p;distance+=new Vector2(q.x,q.z).magnitude;if(i%20==0)yield return null;
      }if(!reached)throw new Exception("stopped "+name+" "+a.transform.position);
      var loc=a.transform.position;rows.Add(FormattableString.Invariant($"{name},{loc.x:F4},{loc.z+148:F4},{loc.y:F4},{distance:F4}"));
      if(name!="east"&&name!="west"&&name!="east-close"&&name!="west-back")continue;
      foreach(bool port in new[]{false,true}){int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=1;for(int i=0;i<150;i++)app.Follow.Tick(1f/60,port,false,Vector3.zero);cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;course.Inspect(cam.transform.position);for(int j=0;j<12||stone.Busy;j++)yield return null;Photo(cam,"player-"+name,port);}
     }
     var contact=new List<string>{"x,foot_y,foot_height,first_hit,hit_y"};
     foreach(float x in new[]{-21f,-17.5f,-14f,-10.5f,-7f,-3.5f,0f,3.5f,7f,10.5f,14f,17.5f,21f}){
      a.enabled=false;a.transform.position=Site(x,195f,3.72f);a.enabled=true;Physics.SyncTransforms();motor.HardStop();
      motor.SetIntent(Vector2.up,0);for(int j=0;j<150;j++)motor.Tick(1f/60);float north=a.transform.position.z+148;
      if(north<195.4f||north>197.11f)throw new Exception("rear wall contact "+a.transform.position);
      bool hit=Physics.Raycast(Site(x,195,4.14f),Vector3.forward,out var h,3f,1<<10,QueryTriggerInteraction.Ignore);
      if(!hit)throw new Exception("missing rear ray");contact.Add(FormattableString.Invariant($"{x},{north:F4},{a.transform.position.y:F4},\"{h.collider.name}\",{h.point.z+148:F4}"));
     }
     File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("VT_REAR_SCREEN"),"Reports",Tag+"-contact.csv"),contact);
     File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("VT_REAR_SCREEN"),"Reports",Tag+"-walk.csv"),rows);
    }
}
