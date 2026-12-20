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

[InitializeOnLoad] public static class BellTerraceVisit{
    const string Key="west-rest-bell-terrace";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static BellTerraceVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=(tag=="v37"?EastRestEditor.Scenes:WestRestEditor.Scenes).Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Base()=>Begin("v37",EastRestEditor.Main);
    public static void Study()=>Begin("v38",WestRestEditor.Main);

    static void Finish(int code){
        SessionState.EraseString(Key);
        EditorBuildSettings.scenes=WestRestEditor.Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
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
        cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(WestRestEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int i=0;i<15;i++)yield return null;var rp=QualitySettings.renderPipeline;var actor=app.actor;var motor=app.Motor;
        app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
        var cam=new GameObject("Survey eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=cam.transform;
        actor.enabled=false;actor.transform.position=Site(-48,145.4f,.19f);actor.enabled=true;Physics.SyncTransforms();
        var west=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();for(int i=0;i<500&&!west.Bound;i++)yield return null;if(!west.Bound)throw new Exception("W1 did not load");
        var poses=new (string,Vector3,Vector3)[]{
            ("entry",Site(-48.2f,144.6f,1.8f),Site(-59.8f,146.4f,1.85f)),("crossing",Site(-53.15f,141.1f,1.65f),Site(-53.15f,147,1.05f)),
            ("south",Site(-65.8f,135.4f,1.65f),Site(-60.4f,144.1f,1.95f)),("seat",Site(-57.2f,143.8f,2.1f),Site(-62f,148.72f,1.1f)),
            ("bell",Site(-58.5f,148.58f,1.63f),Site(-59,110,5.4f)),("landing",Site(-58.1f,139.65f,2.10f),Site(-59,110,5.8f)),
            ("axis",Site(0,108,1.65f),Site(0,179,14))};
        foreach(var (name,eye,look) in poses){
            cam.transform.position=eye;cam.transform.LookAt(look);course.Inspect(eye);
            for(int i=0;i<20;i++)yield return null;
            Photo(cam,name,false);Photo(cam,name,true);
        }
        if(Tag=="v37")yield break;
        var bronze=GameObject.Find("BellSkin__Cast").GetComponent<MeshRenderer>();
        bronze.shadowCastingMode=ShadowCastingMode.Off;
        var house=GameObject.Find("MP1 | west rest bell terrace");
        var foreground=house.GetComponentsInChildren<MeshRenderer>().Concat(new[]{"Clay","Granite","Timber"}.Select(k=>GameObject.Find("REST_W__"+k).GetComponent<MeshRenderer>())).ToArray();
        foreach(var (tag,x) in new[]{("west-bay",-63.5f),("east-bay",-58.5f),("beside-post",-61.42f)}){
         cam.transform.position=Site(x,148.58f,1.63f);cam.transform.LookAt(Site(-59,110,5.4f));course.Inspect(cam.transform.position);
         for(int i=0;i<12;i++)yield return null;
         foreach(bool bare in new[]{false,true}){
          foreach(var obj in foreground)obj.forceRenderingOff=bare;
          foreach(bool show in new[]{true,false}){bronze.forceRenderingOff=!show;Photo(cam,"mask-"+tag+"-"+(bare?"bare":"built")+"-"+(show?"on":"off"),false);}
         }
         bronze.forceRenderingOff=false;foreach(var obj in foreground)obj.forceRenderingOff=false;
        }
        var list=new List<string>{"station,x,site_y,foot_y,metres,bell_in_range"};var steps=new List<string>{"leg,x,site_y,foot_y"};
        float metres=0;
        IEnumerator Move(string label,float x,float y){
         for(int j=0;j<1200;j++){var p=actor.transform.position;var dir=new Vector2(x-p.x,y-p.z-148);
          if(dir.magnitude<.045f){motor.HardStop();app.RefreshInteraction();list.Add(FormattableString.Invariant($"{label},{p.x:F4},{p.z+148:F4},{p.y:F4},{metres:F4},{app.NearBell}"));yield break;}
          motor.SetIntent(dir.normalized,0);motor.Tick(1f/60);var q=actor.transform.position;metres+=new Vector2(p.x-q.x,p.z-q.z).magnitude;
          if(j%4==0)steps.Add(FormattableString.Invariant($"{label},{q.x:F4},{q.z+148:F4},{q.y:F4}"));if(j%16==0)yield return null;
         }throw new Exception("motor stuck at "+label+" "+actor.transform.position);
        }
        var loop=new (string,float,float)[]{("W1",-48,145.4f),("descent",-51.6f,145.4f),("low crossing",-53.15f,145.4f),("steps up",-55.18f,145.4f),("east bay",-58.5f,147.9f),("west bay",-63.5f,147.8f),("porch",-58.15f,144.2f),("viewing landing",-58.15f,140.10f),("low landing",-66.05f,140.10f),("crosswalk",-66.05f,135.7f),("branch mouth",-53.15f,135.7f),("level return",-53.15f,145.4f),("finish",-48f,145.4f)};
        foreach(var (label,x,y) in loop){var leg=Move(label,x,y);while(leg.MoveNext())yield return null;
         if((label=="steps up"||label=="viewing landing")&&actor.transform.position.y<.445f)throw new Exception("missing deck");}
        foreach(var (label,x,y) in loop.Reverse()){var leg=Move("reverse "+label,x,y);while(leg.MoveNext())yield return null;}
        File.WriteAllLines(Path.Combine(WestRestEditor.Root,"Reports/walk.csv"),list);
        File.WriteAllLines(Path.Combine(WestRestEditor.Root,"Reports/feet.csv"),steps);
        var rays=new List<string>{"section,x,site_y,measured,expected,owner"};
        const string paving="West stepped entry and bell terrace";
        void Probe(string tag,float x,float y,float expected,string owner){
         if(!Physics.Raycast(Site(x,y,1.3f),Vector3.down,out var h,2f,~0,QueryTriggerInteraction.Ignore)||Mathf.Abs(h.point.y-expected)>.001f||h.collider.name!=owner)throw new Exception(tag+" "+x+" / "+h.collider?.name+" at "+h.point.y);
         rays.Add(FormattableString.Invariant($"{tag},{x:F4},{y:F4},{h.point.y:F5},{expected:F5},{h.collider.name}"));
        }
        foreach(float y in new[]{144.39f,145.4f,146.41f}){
         Probe("W1",-50.99f,y,.15f,"contact GALLERY_W floor");foreach(float x in new[]{-51.02f,-51.75f,-52.48f})Probe("east incline",x,y,(x+52.5f)*.1f,paving);
         Probe("level break",-53.15f,y,0,paving);for(int j=0;j<3;j++)Probe("steps",-54f-.4f*j,y,.15f*(j+1),paving);
         Probe("platform",-55.01f,y,.45f,"contact REST_W plinth");
        }
        foreach(float y in new[]{139.19f,140.1f,141.01f}){
         Probe("lower landing",-65.2f,y,0,paving);foreach(float x in new[]{-65.08f,-64f,-62.1f,-60f,-59.12f})Probe("south incline",x,y,.075f*(x+65.1f),paving);
         Probe("turn landing",-58.8f,y,.45f,paving);
        }
        File.WriteAllLines(Path.Combine(WestRestEditor.Root,"Reports/surfaces.csv"),rays);
        var through=new List<string>{"x,start_site_y,end_site_y,foot"};
        foreach(float xx in new[]{-52.85f,-53.15f,-53.45f})foreach(float sg in new[]{1f,-1f}){
         float start=sg>0?143.3f:147.5f;actor.enabled=false;actor.transform.position=Site(xx,start,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
         var leg=Move("grass strip",xx,start+sg*4.2f);while(leg.MoveNext())yield return null;var end=actor.transform.position;
         through.Add(FormattableString.Invariant($"{xx:F3},{start:F3},{end.z+148:F4},{end.y:F4}"));
        }
        File.WriteAllLines(Path.Combine(WestRestEditor.Root,"Reports/through.csv"),through);
    }
}
