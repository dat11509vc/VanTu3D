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

[InitializeOnLoad] public static class SLRoute{
    const string Key="approved-circulation-v16";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static SLRoute(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Run()=>Begin("v16",HallPostsEditor.Main);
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
        File.WriteAllBytes(Path.Combine(SLEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int j=0;j<14;j++)yield return null;
        var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var actor=app.actor;var motor=app.Motor;var c=app.view;
        if(!GameObject.Find("MP1 | 18 interior post contacts")||GameObject.Find("Folded gauge")||GameObject.Find("SL1 | lateral daylight study"))throw new Exception("main identity");
        var spawn=actor.transform.position;if(Mathf.Abs(spawn.z+144)>.08f)throw new Exception("south spawn");
        var tracked=new List<string>{"orientation,first_side,site,x,site_y,foot_h,eye_x,eye_y,eye_h,traveled_m,still_frames_inside_wood"};
        var summary=new List<string>{"orientation,first_side,steps,inside,elapsed_s,travel_m"};
        foreach(bool port in new[]{false,true})foreach(int side in new[]{1,-1}){
          app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));
          actor.enabled=false;actor.transform.position=spawn;actor.enabled=true;Physics.SyncTransforms();motor.HardStop();app.Follow.Yaw=0;app.Follow.Pitch=13;
          for(int j=0;j<180;j++)app.Follow.Tick(1f/60,port,false,Vector3.zero);
          var goals=new (string,Vector2)[]{("gate",new(0,31)),("court",new(0,108)),("porch",new(0,171.5f)),("centre",new(0,181.5f)),("side",new(14*side,181.5f)),("rear",new(14*side,190.8f)),("cross",new(-14*side,190.8f)),("side-return",new(-14*side,181.5f)),("axis-return",new(0,181.5f)),("outside",new(0,166)),("gate-return",new(0,5))};
          float dist=0;int inside=0,steps=0;
          bool InWood(Vector3 eye){
           if(eye.y<3.6f||eye.y>12.2f)return false;float radius=eye.y<3.94f?.682f:.55f;
           foreach(float x in new[]{-17.5f,-10.5f,-3.5f,3.5f,10.5f,17.5f})foreach(float y in new[]{178.4f,185.6f,193.8f}){
              float dx=eye.x-x,dy=eye.z+148-y;if(Mathf.Abs(dx)>radius||Mathf.Abs(dy)>radius)continue;
              float a=Mathf.Atan2(dy,dx);float boundary=radius*Mathf.Cos(Mathf.PI/16)/Mathf.Cos(Mathf.Repeat(a,Mathf.PI/8)-Mathf.PI/16);
              if(dx*dx+dy*dy<boundary*boundary)return true;
           }return false;
          }
          foreach(var (key,goal) in goals){
           bool reached=false;
           for(int j=0;j<2400;j++){
            var p=actor.transform.position;var d=goal-new Vector2(p.x,p.z+148);if(d.magnitude<.10f){motor.HardStop();reached=true;break;}
            app.Follow.Yaw=Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg;motor.SetIntent(d.normalized,0);motor.Tick(1f/60);app.Follow.Tick(1f/60,port,false,motor.Velocity);
            var delta=actor.transform.position-p;dist+=new Vector2(delta.x,delta.z).magnitude;steps++;if(InWood(c.transform.position))inside++;
            if(j%48==0)yield return null;
           }
           if(!reached)throw new Exception("route blocked "+key+" "+actor.transform.position);
           int still=0;
           for(int j=0;j<60;j++){motor.Tick(1f/60);app.Follow.Tick(1f/60,port,false,motor.Velocity);if(InWood(c.transform.position))still++;}
           var pos=actor.transform.position;var eye=c.transform.position;
           tracked.Add(FormattableString.Invariant($"{(port?"P":"L")},{side},{key},{pos.x:F3},{pos.z+148:F3},{pos.y:F3},{eye.x:F3},{eye.z+148:F3},{eye.y:F3},{dist:F3},{still}"));
           if((key=="centre"||key=="cross")&&side==1){yield return null;Photo(c,key,port);}
          }
          summary.Add(FormattableString.Invariant($"{(port?"P":"L")},{side},{steps},{inside},{(steps+60*goals.Length)/60f:F3},{dist:F3}"));
        }
        File.WriteAllLines(Path.Combine(SLEditor.Root,"Reports/main-route.csv"),tracked);File.WriteAllLines(Path.Combine(SLEditor.Root,"Reports/main-journey.csv"),summary);
    }
}
