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

[InitializeOnLoad] public static class GableHallWalk{
    const string Key="approved-gables-walk-v24";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static GableHallWalk(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Baseline()=>Begin("v23",TimberRiseEditor.Main);
    public static void Run()=>Begin("HG1",GableHallEditor.Main);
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
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("VT_GABLE_HALL"),"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int j=0;j<18;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     var actor=app.actor;var avatar=actor.GetComponentsInChildren<Renderer>().Where(rr=>rr.enabled).ToArray();foreach(var ren in avatar)ren.enabled=false;
     var cam=new GameObject("Timber frame eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
     UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
     var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
     foreach(var (name,p,t,lens) in new(string,Vector3,Vector3,float)[]{
      ("east",Site(14,181.5f,5.25f),Site(23.79f,182,7.1f),25),("west",Site(-14,181.5f,5.25f),Site(-23.79f,182,7.1f),25),
      ("along",Site(20.8f,192.8f,5.25f),Site(23.79f,180.4f,5.5f),26),("foot",Site(-21.8f,183.4f,4.6f),Site(-23.75f,181.6f,4.48f),29),
      ("return",Site(20.6f,190.3f,5.25f),Site(0,186,6.6f),29),("entry",Site(0,171.5f,5.28f),Site(0,186,6.5f),26),
      ("outside",Site(29.5f,178,5.20f),Site(24,182,7.05f),27)}){
      cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int j=0;j<28||stone.Busy;j++)yield return null;
      foreach(bool port in new[]{false,true}){
       cam.fieldOfView=2*Mathf.Atan(18f/lens/(port?1f:16f/9))*Mathf.Rad2Deg;Photo(cam,name,port);
        if(Tag=="HG1"&&!port&&(name=="east"||name=="along"||name=="foot")){
         var group=GameObject.Find("HG1 | closed interior gables");var renderers=group.GetComponentsInChildren<MeshRenderer>();
         var block=new MaterialPropertyBlock();block.SetFloat("_LocalField",0);
         foreach(var g in renderers)g.SetPropertyBlock(block);Photo(cam,name+"-ambient",port);foreach(var g in renderers)g.SetPropertyBlock(null);
        }
      }
     }

     foreach(var ren in avatar)ren.enabled=true;
     var motor=app.Motor;var a=app.actor;a.enabled=false;a.transform.position=Site(0,170.4f,3.7f);a.enabled=true;Physics.SyncTransforms();motor.HardStop();
     var rows=new List<string>{"stop,x,site_y,foot,length"};float distance=0;
     foreach(var (name,x,y,yaw) in new[]{("center",0f,181.5f,0f),("east",14f,181.5f,85f),("east-close",21.7f,182f,90f),("east-back",21.4f,190.8f,175f),("west-back",-21.4f,190.8f,-140f),("west-close",-21.7f,182f,-90f),("west",-14f,181.5f,-85f),("center-return",0f,181.5f,0f),("porch",0f,170.4f,0f)}){
      bool reached=false;for(int i=0;i<3500;i++){
       var p=a.transform.position;var delta=new Vector2(x-p.x,y-p.z-148);
       if(delta.magnitude<.08f){motor.HardStop();reached=true;break;}
       motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var q=a.transform.position-p;distance+=new Vector2(q.x,q.z).magnitude;if(i%20==0)yield return null;
      }if(!reached)throw new Exception("stopped "+name+" "+a.transform.position);
      var loc=a.transform.position;rows.Add(FormattableString.Invariant($"{name},{loc.x:F4},{loc.z+148:F4},{loc.y:F4},{distance:F4}"));
      if(name!="east"&&name!="west"&&name!="east-close"&&name!="west-back")continue;
      foreach(bool port in new[]{false,true}){int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=1;for(int i=0;i<150;i++)app.Follow.Tick(1f/60,port,false,Vector3.zero);cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;course.Inspect(cam.transform.position);for(int j=0;j<12||stone.Busy;j++)yield return null;Photo(cam,"player-"+name,port);}
     }
     var contact=new List<string>{"side,site_y,foot_x,foot_height,first_hit,wall_distance"};
     foreach(int sign in new[]{-1,1})foreach(float north in new[]{175.8f,178f,182f,189.7f,192f,195.8f}){
      a.enabled=false;a.transform.position=Site(sign*21.9f,north,3.72f);a.enabled=true;Physics.SyncTransforms();motor.HardStop();
      motor.SetIntent(Vector2.right*sign,0);for(int j=0;j<150;j++)motor.Tick(1f/60);var at=a.transform.position;
      if(Mathf.Abs(at.x)>23.6f||Mathf.Abs(at.x)<22.7f)throw new Exception("wall contact "+at);
      bool hit=Physics.Raycast(Site(sign*22,north,4.14f),Vector3.right*sign,out var h,3f,1<<10,QueryTriggerInteraction.Ignore);
      if(!hit)throw new Exception("missing wall ray");contact.Add(FormattableString.Invariant($"{sign},{north},{at.x:F4},{at.y:F4},{h.collider.name},{h.distance:F4}"));
     }
     File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("VT_GABLE_HALL"),"Reports",Tag+"-contact.csv"),contact);
     File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("VT_GABLE_HALL"),"Reports",Tag+"-walk.csv"),rows);
    }
}
