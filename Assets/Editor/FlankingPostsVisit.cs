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

[InitializeOnLoad] public static class FlankingPostsVisit{
    const string Key="mp1-flanking-posts-v32";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static FlankingPostsVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    
    public static void Candidate()=>Begin("v32",FlankingPostsEditor.Main);
    public static void Base()=>Begin("v31",HallAislesEditor.Main);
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
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("VT_FLANKING_POSTS"),"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int i=0;i<18;i++)yield return null;
     var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     var camera=new GameObject("Eye at 1.65 m").AddComponent<Camera>();camera.CopyFrom(app.view);camera.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;camera.enabled=false;
     var actor=app.actor;var motor=app.Motor;var art=actor.GetComponentsInChildren<Renderer>().Where(q=>q.enabled).ToArray();var shadow=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();shadow.eye=camera;
     var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=camera.transform;
     var rows=new List<string>{"station,x,site_y,foot,route_m,largest_step_m"};var checks=new List<string>{"x,site_y,support,height"};float length=0;
     foreach(var (name,x,y,yaw,tx,ty,tz) in new[]{
      ("court",0f,108f,0f,0f,178f,13f),("porch",0f,170f,0f,0f,186f,6.3f),("pause",0f,181.5f,0f,0f,186f,6.1f),
      ("east",14f,181.5f,-10f,14f,190.8f,4.6f),("along",13.2f,183.4f,-25f,10.5f,193.8f,6.15f),("seat",12.15f,184.9f,-60f,10.5f,185.6f,3.98f),("head",12.15f,184.9f,-70f,10.5f,185.6f,10.6f),("east-back",14f,190.8f,-90f,0f,190.8f,4.75f),
      ("rear",0f,190.8f,-95f,0f,185.8f,6.2f),("west-back",-14f,190.8f,180f,-14f,181.5f,4.55f),
      ("west",-14f,181.5f,45f,-10.5f,185.6f,4.9f),("return",0f,181.5f,180f,0f,170f,5f)}){
      float jump=0;bool done=false;for(int i=0;i<5000;i++){
       var pos=actor.transform.position;var d=new Vector2(x-pos.x,y-148-pos.z);if(d.magnitude<.07f){motor.HardStop();done=true;break;}
       motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var q=actor.transform.position-pos;length+=new Vector2(q.x,q.z).magnitude;jump=Mathf.Max(jump,Mathf.Abs(q.y));if(i%30==0)yield return null;
      }if(!done)throw new Exception("motor stalled "+name);var at=actor.transform.position;rows.Add(FormattableString.Invariant($"{name},{at.x:F4},{at.z+148:F4},{at.y:F4},{length:F4},{jump:F4}"));
      foreach(bool port in new[]{false,true}){
       int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.view.aspect=(float)w/h;
       app.Follow.Yaw=yaw;app.Follow.Pitch=name=="court"?7:10;var clearance=app.view.GetComponent<SiteCameraClearance>();
       for(int i=0;i<140;i++){app.Follow.Tick(1f/60,port,false,Vector3.zero);clearance.Resolve(1f/60);}
       foreach(bool eye in new[]{false,true}){foreach(var ren in art)ren.enabled=!eye;
        if(eye){camera.transform.position=Site(x,y,(name=="court"?0:3.6f)+1.65f);camera.transform.LookAt(Site(tx,ty,tz));camera.fieldOfView=2*Mathf.Atan(18f/25/(port?1:16f/9))*Mathf.Rad2Deg;}
        else{camera.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);camera.fieldOfView=app.view.fieldOfView;}
        course.Inspect(camera.transform.position);for(int j=0;j<8||stone.Busy;j++)yield return null;Photo(camera,name+"-"+(eye?"eye":"play"),port);
       }foreach(var ren in art)ren.enabled=true;
      }
     }
     var detailed=GameObject.Find("SP1 | six flanking posts");
     if(detailed){
      var lod=detailed.GetComponent<LODGroup>();foreach(var ren in art)ren.enabled=false;
      foreach(var shot in new[]{("close",12.15f,184.9f,10.5f,185.6f,3.98f),("row",-14f,181.5f,10.5f,185.6f,4.5f),("side",21.5f,195f,0f,181.5f,4.2f),("porch",0f,170f,0f,185.6f,5f),("court",0f,108f,0f,179f,12f)}){
       camera.transform.position=Site(shot.Item2,shot.Item3,shot.Item1=="court"?1.65f:5.25f);camera.transform.LookAt(Site(shot.Item4,shot.Item5,shot.Item6));camera.fieldOfView=2*Mathf.Atan(18f/25/(16f/9))*Mathf.Rad2Deg;course.Inspect(camera.transform.position);
       for(int k=-1;k<=1;k++){lod.ForceLOD(k);for(int j=0;j<12||stone.Busy;j++)yield return null;Photo(camera,"lod-"+shot.Item1+"-"+(k<0?"auto":k==0?"near":"far"),false);}
      }
      lod.ForceLOD(-1);foreach(var ren in art)ren.enabled=true;
     }
     checks=new List<string>{"x,site_y,azimuth,height,hit_distance,owner"};
     foreach(float x in new[]{-10.5f,10.5f})foreach(float y in new[]{178.4f,185.6f,193.8f})foreach(float h in new[]{3.71f,4.7f})for(int j=0;j<8;j++){
      float ang=j*Mathf.PI/4;var outward=new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang));
      if(!Physics.Raycast(Site(x,y,h)+2*outward,-outward,out var hit,2f,1<<10,QueryTriggerInteraction.Ignore)||hit.collider.name!="MP1 | 18 interior post contacts")throw new Exception("missing column collider");
      checks.Add(FormattableString.Invariant($"{x},{y},{j*45},{h},{hit.distance:F5},{hit.collider.name}"));
     }
     File.WriteAllLines(Path.Combine(FlankingPostsEditor.Root,"Reports",Tag+"-walk.csv"),rows);File.WriteAllLines(Path.Combine(FlankingPostsEditor.Root,"Reports",Tag+"-support.csv"),checks);
    }
}
