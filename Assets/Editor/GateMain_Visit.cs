using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class TimberVisit {
    const string Key="production-g1-visit";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static TimberVisit(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old()=>Start("v13",TimberEditor.Base);public static void New()=>Start("v14",TimberEditor.Main);
    
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+300;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Photo(Camera c,string station,bool portrait){
        int w=portrait?540:960,h=portrait?960:540;var target=c.targetTexture;float oldFov=c.fieldOfView;float oldAspect=c.aspect;
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/29f/(portrait?1:c.aspect))*Mathf.Rad2Deg;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
        var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(TimberEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=old;c.targetTexture=target;c.fieldOfView=oldFov;c.aspect=oldAspect;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);
    }
    static IEnumerator Go(UXApp app){
        for(int j=0;j<18;j++)yield return null;var live=QualitySettings.renderPipeline;var actor=app.actor;var motor=app.Motor;
        if(Mathf.Abs(actor.transform.position.z+144)>.08f)throw new Exception("spawn");
        Photo(app.view,"player-start",false);app.enabled=false;QualitySettings.renderPipeline=live;
        foreach(var o in actor.GetComponentsInChildren<Renderer>())o.enabled=false;
        var cam=new GameObject("Visitor eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;var deputy=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();deputy.observer=cam.transform;
        if(Tag=="v14"){
            var kit=GameObject.Find("G1 | Tam quan MP1");if(!kit||kit.GetComponentsInChildren<Renderer>().Length!=6||kit.GetComponentsInChildren<Collider>().Length!=14)throw new Exception("gate kit");
            foreach(string name in new[]{"SC1 | south entrance trial","WP1 | welcome court review","G1 | timber gate under review"})if(GameObject.Find(name))throw new Exception(name);
        }
        foreach(var (place,eye,aim) in new (string,Vector3,Vector3)[]{("arrival",new(0,1.65f,-146),new(0,4.2f,-127)),("whole",new(14,1.65f,-147.5f),new(0,5.6f,-128)),("centre",new(.35f,1.65f,-131),new(0,11,30)),("side",new(-7.2f,1.65f,-132),new(-1,11,30)),("canopy",new(1.1f,1.65f,-130),new(-3.6f,6,-125.2f)),("reverse",new(9,1.65f,-108),new(0,5.3f,-128)),("yard",new(0,1.65f,-40),new(0,14.1f,30)),("east",new(55.25f,2.55f,-30.7f),new(55,2.84f,-27.5f))}){
            cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);for(int j=0;j<8;j++)yield return null;
            if(place=="east"){while(!deputy.Bound)yield return null;if(UnityEngine.SceneManagement.SceneManager.GetSceneByName("D2Craft").path!=TimberEditor.East)throw new Exception("wrong east scene");deputy.display.ForceLOD(0);yield return null;}
            Photo(cam,place,false);Photo(cam,place,true);
        }
        var lines=new List<string>{"x,direction,passed,expected_pass,end_site_y"};int total=0;
        foreach(float x in new[]{-30,-10,-7.2f,-4.4f,-2,0,2,4.4f,7.2f,10,30})foreach(int sign in new[]{-1,1}){
            actor.enabled=false;actor.transform.position=new(x,.055f,-128-6*sign);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();motor.SetIntent(new Vector2(0,sign),0);
            for(int k=0;k<260;k++)motor.Tick(1f/60);var pos=actor.transform.position;float clearance=(pos.z+128)*sign;
            bool pass=clearance>5,expected=Math.Abs(x)!=10 && Math.Abs(x)!=4.4f;
            if(pass!=expected||!pass&&clearance> -3.88f)throw new Exception("wrong pier/entry "+pos);
            lines.Add(FormattableString.Invariant($"{x},{sign},{pass},{expected},{pos.z+148:F4}"));total++;
        }File.WriteAllLines(Path.Combine(TimberEditor.Root,"Reports/passages-"+Tag+".csv"),lines);
        actor.enabled=false;actor.transform.position=new(0,.065f,-144);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
        var trail=new List<string>{"x,site_y,actual_x,actual_site_y,foot_height"};
        foreach(var dest in new[]{new Vector2(0,33),new(-7.2f,33),new(-7.2f,10),new(7.2f,10),new(7.2f,40),new(0,40),new(0,143),new(0,172.6f)}){
            bool ok=false;for(int k=0;k<4300;k++){
                var at=actor.transform.position;var delta=dest-new Vector2(at.x,at.z+148);if(delta.magnitude<.13f){motor.HardStop();trail.Add(FormattableString.Invariant($"{dest.x},{dest.y},{at.x:F4},{at.z+148:F4},{at.y:F4}"));ok=true;break;}
                motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);if(k%32==0)yield return null;}
            if(!ok)throw new Exception("route stalled "+dest);
        }
        if(actor.transform.position.y<3.60f||total!=22)throw new Exception("incomplete");File.WriteAllLines(Path.Combine(TimberEditor.Root,"Reports/walk-"+Tag+".csv"),trail);
    }
}
