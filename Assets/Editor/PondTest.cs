using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static class PondTest {
    static PondTest(){EditorApplication.update+=Tick;}
    const string Key="pond-proof-walk";static string Stage=>SessionState.GetString(Key,"");static IEnumerator job;static int frame;static double deadline;
    static UXApp app;static CharacterController actor;static IAvatarMotor motor;static readonly List<string> log=new();
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old(){Start("base",PondEditor.Base);}public static void New(){Start("new",PondEditor.Main);}
    static void Tick(){if(!Application.isPlaying||Stage==""||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;actor=app.actor;motor=app.Motor;job=Run();deadline=EditorApplication.timeSinceStartup+180;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timed out at "+actor.transform.position);if(!job.MoveNext())Done(0);
        }catch(Exception ex){log.Add("FAIL "+ex);Done(5);}}
    static void Done(int code){File.WriteAllLines(Path.Combine(PondEditor.Root,"Reports/walk-"+Stage+".txt"),log);Shader.SetGlobalFloat("_VT_PondReviewClock",0);SessionState.EraseString(Key);EditorApplication.Exit(code);}
    static void Check(bool ok,string note){log.Add((ok?"OK ":"FAIL ")+note);if(!ok)throw new Exception(note);}
    public static void Shot(Camera c,string name,bool vert,float lens,bool native=false){
        int w=vert?540:960,h=vert?960:540;c.aspect=(float)w/h;if(!native)c.fieldOfView=2*Mathf.Atan(18f/lens/(vert?1:c.aspect))*Mathf.Rad2Deg;
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(PondEditor.Root,"Views/"+name+(vert?"_port":"")+".png"),tex.EncodeToPNG());
        c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);
    }
    static IEnumerable<int> Move(float x,float z){
        for(int k=0;k<4400;k++){var p=actor.transform.position;var d=new Vector2(x-p.x,z-p.z);if(d.magnitude<.13f){motor.HardStop();Check(p.y>-.1f,"walk "+p.ToString("F3"));yield break;}
            motor.SetIntent(d.normalized,0);motor.Tick(1f/60);app.Follow.Tick(1f/60,false,false,motor.Velocity);if(k%18==0)yield return 0;}
        throw new Exception("Stopped "+actor.transform.position+" toward "+x+","+z);}
    static IEnumerator Run(){
        for(int i=0;i<12;i++)yield return null;bool candidate=Stage=="new";var stream=UnityEngine.Object.FindAnyObjectByType<PondResidency>();var east=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();
        Check(Mathf.Abs(actor.transform.position.z+144)<.15f&&!SceneManager.GetSceneByName(PondResidency.Addon).isLoaded,"original gate spawn, detailed lotus cold");
        app.enabled=false;var cam=new GameObject("Pond observer").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;var shadow=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();shadow.eye=cam;
        var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
        if(stream)stream.observer=cam.transform;
        foreach(var (station,eye,aim,lens,portrait) in new (string,Vector3,Vector3,float,bool)[]{
            ("approach",new(-36,1.65f,-92),new(-60,.75f,-78),29,true),("eastbank",new(-42.9f,1.65f,-85.5f),new(-51,.62f,-81),28,true),
            ("blossom",new(-43.9f,1.65f,-83.8f),new(-46.45f,1.06f,-83.42f),45,true),
            ("south",new(-60,1.65f,-101.45f),new(-59,2.65f,-54),27,false),
            ("westhall",new(-77.2f,1.65f,-80),new(-16,7,0),30,true),("axis",new(0,1.65f,-70),new(0,11,28),29,false)}){
            cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);
            for(int i=0;i<8;i++)yield return null;if(stream&&station!="axis"){while(!stream.Bound)yield return null;stream.Evaluate(eye);}
            Shot(cam,Stage+"_"+station,false,lens);if(portrait)Shot(cam,Stage+"_"+station,true,lens);
            if(stream&&station=="eastbank"){Shader.SetGlobalFloat("_VT_PondReviewSeconds",5.25f);Shot(cam,"wave_later",false,lens);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);}
        }
        if(stream){stream.observer=app.view.transform;while(stream.Bound||SceneManager.GetSceneByName(PondResidency.Addon).isLoaded)yield return null;}
        shadow.eye=app.view;courses.enabled=true;var baseLoads=stream?stream.loads:0;var baseReleases=stream?stream.releases:0;
        foreach(var target in new[]{new Vector2(0,-104),new(-40,-104),new(-42,-85),new(-43,-79)})foreach(var _ in Move(target.x,target.y))yield return null;
        if(stream){while(!stream.Bound)yield return null;Check(stream.distant.Any(m=>!m.enabled)&&stream.distant.Any(m=>m.enabled),"mixed tiers beside pond");}
        Shot(app.view,Stage+"_walking",false,29,true);
        foreach(var (x,z,dx,dz) in new (float,float,float,float)[]{(-42,-79,-1,0),(-60,-102,0,1),(-78,-79,1,0),(-60,-56,0,-1)}){
            actor.enabled=false;actor.transform.position=new Vector3(x,.06f,z);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();motor.SetIntent(new Vector2(dx,dz),0);
            for(int j=0;j<130;j++)motor.Tick(1f/60);var p=actor.transform.position;float rr=Mathf.Sqrt(Mathf.Pow((p.x+60)/16,2)+Mathf.Pow((p.z+79)/21,2));Check(rr>1&&rr<1.06f&&p.y<.15f,"rim contact "+p.ToString("F3"));motor.HardStop();
        }
        foreach(var target in new[]{new Vector2(-60,-55),new(-49,-49),new(0,-49),new(55,-49),new(55,-31.1f)})foreach(var _ in Move(target.x,target.y))yield return null;
        while(!east.Bound)yield return null;Check(actor.transform.position.y>.85f,"east detail and porch reachable");
        if(stream){while(stream.Bound||SceneManager.GetSceneByName(PondResidency.Addon).isLoaded)yield return null;Check(stream.loads>baseLoads&&stream.releases>baseReleases,"lotus detail loaded and released on route");}
        foreach(var target in new[]{new Vector2(55,-49),new(0,-49),new(0,24.6f)})foreach(var _ in Move(target.x,target.y))yield return null;Check(actor.transform.position.y>3.5f,"main hall door reached");
    }
}
