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

[InitializeOnLoad] public static class BayLocalVisit{
    const string Key="cb1-local-review";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static BayLocalVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Run()=>Begin("local",BayLocalEditor.Main);
    public static void Baseline()=>Begin("v16",HallPostsEditor.Main);
    static void Finish(int code){
        SessionState.EraseString(Key);
        EditorBuildSettings.scenes=new[]{HallPostsEditor.Main,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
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
        File.WriteAllBytes(Path.Combine(BayLocalEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int j=0;j<18;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     var actor=app.actor;var motor=app.Motor;foreach(var r in actor.GetComponentsInChildren<Renderer>())r.enabled=false;
     var local=GameObject.Find("MP1 | central bay finish");if((Tag=="local")!=(local!=null)||UnityEngine.Object.FindAnyObjectByType<CBChoice>())throw new Exception("wrong scene");
     var cam=new GameObject("Interior eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
     UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
     var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;var stream=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stream.eye=cam.transform;
     foreach(var (name,p,t,lens) in new(string,Vector3,Vector3,float)[]{
       ("bay",Site(-1.9f,177,5.26f),Site(1,185,5.45f),24),("foot",Site(1.8f,184.1f,4.7f),Site(3.5f,185.6f,4.15f),36),
       ("east",Site(14,181.5f,5.256f),Site(0,186,5.9f),26),("yard",Site(0,108,1.65f),Site(0,179,14),29),
       ("untouched",Site(13,184.6f,5.26f),Site(21,193,5),30),("entry-joint",Site(-4,174.5f,5.26f),Site(-3.2f,178.3f,3.62f),28)}){
       cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int j=0;j<28||stream.Busy;j++)yield return null;
       foreach(bool port in new[]{false,true}){cam.fieldOfView=2*Mathf.Atan(18f/lens/(port?1f:16f/9))*Mathf.Rad2Deg;Photo(cam,name,port);}
     }
     void Reset(float x,float y){actor.enabled=false;actor.transform.position=Site(x,y,3.70f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();}
     foreach(bool port in new[]{false,true}){
      app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));Reset(0,171.5f);for(int j=0;j<30;j++)motor.Tick(1f/60);
      app.Follow.Pitch=13;app.Follow.Yaw=0;for(int j=0;j<160;j++)app.Follow.Tick(1f/60,port,false,Vector3.zero);
      cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;course.Inspect(cam.transform.position);for(int j=0;j<6;j++)yield return null;Photo(cam,"door",port);
      if(local){var ren=GameObject.Find("CB1 Body").GetComponent<MeshRenderer>();var mat=ren.sharedMaterial;int layer=ren.gameObject.layer;var marker=new Material(Shader.Find("Hidden/VTLab/Normal zones"));ren.sharedMaterial=marker;ren.gameObject.layer=31;int all=cam.cullingMask;cam.cullingMask=all|1<<31;Photo(cam,"door-mask",port);
       cam.cullingMask=1<<31;var clear=cam.clearFlags;var bg=cam.backgroundColor;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;Photo(cam,"door-iso",port);cam.clearFlags=clear;cam.backgroundColor=bg;cam.cullingMask=all;ren.sharedMaterial=mat;ren.gameObject.layer=layer;UnityEngine.Object.Destroy(marker);}
     }
     Reset(0,170.4f);float dist=0;var rows=new List<string>{"x,site_y,foot,walk"};var steps=new List<string>{"west_to_east_x,site_y,foot"};var contacts=new List<string>{"post_x,post_y,direction,stop_x"};
     foreach(var g in new Vector2[]{new(0,175),new(0,181.5f),new(14,181.5f),new(14,190.8f),new(-14,190.8f),new(-14,181.5f),new(0,181.5f),new(0,170.4f)}){
      bool ok=false;for(int k=0;k<1600;k++){var p=actor.transform.position;var d=g-new Vector2(p.x,p.z+148);
       if(d.magnitude<.08f){motor.HardStop();rows.Add(FormattableString.Invariant($"{p.x:F4},{p.z+148:F4},{p.y:F4},{dist:F4}"));ok=true;break;}
       motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var q=actor.transform.position;dist+=new Vector2(q.x-p.x,q.z-p.z).magnitude;
       if(g.x==14&&g.y==181.5f)steps.Add(FormattableString.Invariant($"{q.x:F4},{q.z+148:F4},{q.y:F4}"));if(k%32==0)yield return null;
      }if(!ok)throw new Exception("stuck "+g);
     }
     foreach(float x in new[]{-3.5f,3.5f})foreach(float y in new[]{178.4f,185.6f})foreach(int sign in new[]{-1,1}){
      Reset(x-sign*1.65f,y);motor.SetIntent(new(sign,0),0);for(int k=0;k<90;k++)motor.Tick(1f/60);
      float xx=actor.transform.position.x;if((xx-x)*sign>-.54f)throw new Exception("post leaked");contacts.Add(FormattableString.Invariant($"{x},{y},{sign},{xx:F4}"));
     }
     foreach(var (name,lines) in new[]{("walk",rows),("cross-edge",steps),("contact",contacts)})File.WriteAllLines(Path.Combine(BayLocalEditor.Root,"Reports",Tag+"-"+name+".csv"),lines);
    }
}
