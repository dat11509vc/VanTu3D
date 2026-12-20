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
using UnityEngine.UI;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class WelcomeVisit {
    const string Key="welcome-porch-review";static IEnumerator job;static int frame;static double until;
    static UXApp app;static CharacterController cc;static IAvatarMotor motor;static WelcomeComparison swap;
    static List<string> report=new();static List<string> passages=new();static List<string> trail=new();
    static WelcomeVisit(){EditorApplication.update+=Tick;}
    public static void Run(){EditorSceneManager.OpenScene(WelcomeEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
    static void End(int code){File.WriteAllLines(Path.Combine(WelcomeEditor.Root,"Reports/walk.txt"),report);File.WriteAllLines(Path.Combine(WelcomeEditor.Root,"Reports/surfaces.csv"),passages);File.WriteAllLines(Path.Combine(WelcomeEditor.Root,"Reports/trail.csv"),trail);SessionState.EraseBool(Key);EditorApplication.Exit(code);}
    static void Tick(){if(!Application.isPlaying||!SessionState.GetBool(Key,false)||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;swap=UnityEngine.Object.FindAnyObjectByType<WelcomeComparison>();cc=app.actor;motor=app.Motor;job=Go();until=EditorApplication.timeSinceStartup+240;}
            if(EditorApplication.timeSinceStartup>until)throw new Exception("timeout");if(!job.MoveNext())End(0);}catch(Exception e){report.Add("FAIL "+e);End(5);}}
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);report.Add("OK "+text);}
    static void Pose(float x,float y){cc.enabled=false;cc.transform.position=new(x,.065f,y-148);cc.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<25;j++)motor.Tick(1f/60);}
    static IEnumerable<int> Walk(float x,float y){
        for(int i=0;i<4300;i++){var pos=cc.transform.position;var d=new Vector2(x-pos.x,y-148-pos.z);if(d.magnitude<.13f){motor.HardStop();trail.Add(FormattableString.Invariant($"{x},{y},{pos.x:F3},{pos.z+148:F3},{pos.y:F3}"));yield break;}
            motor.SetIntent(d.normalized,0);motor.Tick(1f/60);if(i%36==0)yield return 0;}
        throw new Exception("stopped "+cc.transform.position+" towards "+x+","+y);}
    static void Shoot(Camera c,string name,bool port,int w=960){
        int h=w*9/16;if(port){int a=h;h=w;w=a;}c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/25f/(port?1:c.aspect))*Mathf.Rad2Deg;
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);var before=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(WelcomeEditor.Root,"Views",name+(port?"-P":"")+".png"),tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=before;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);}

    static Vector3 P(float x,float y,float height)=>new(x,height,y-148);
    static IEnumerator Go(){
        for(int i=0;i<12;i++)yield return null;Check(swap.mode==1 && cc.transform.position.z< -143.9,"B at main gate");
        var button=app.Hud.Root.GetComponentsInChildren<Button>(true).Single(o=>o.name=="Welcome comparison");
        Check(button.isActiveAndEnabled,"review selector visible");button.onClick.Invoke();Check(swap.mode==0,"A accessible");button.onClick.Invoke();Check(swap.mode==1,"B accessible");
        app.OpenSettings();yield return null;yield return null;Check(!button.isActiveAndEnabled,"selector hidden in Settings");app.CloseSettings();yield return null;
        var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;
        foreach(var mr in cc.GetComponentsInChildren<Renderer>())mr.enabled=false;
        var cam=new GameObject("Welcome porch visitor eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        foreach(var (station,eye,look,both) in new (string,Vector3,Vector3,bool)[]{
            ("passage",P(-30,15,1.65f),P(-30,44,1.65f),true),
            ("fork",P(-30,28.7f,1.65f),P(-60,28,1.9f),true),
            ("arrival",P(-44,33.1f,1.65f),P(-62,26.5f,2.2f),true),
            ("marker",P(-30,24.5f,1.65f),P(-32.64f,30.6f,1.09f),true),("desk",P(-54.22f,26.40f,2.10f),P(-55.43f,26.40f,2.13f),true),("hatch",P(-50,25.6f,1.65f),P(-56.5f,25.45f,2.0f),false),
            ("porch",P(-53.8f,29.9f,2.10f),P(-67,29.7f,1.95f),true),
            ("north",P(-60,40,1.65f),P(-65,28,2.02f),true),
            ("return",P(-65.5f,31.6f,2.10f),P(0,178,14),true),
            ("axis",P(0,35,1.65f),P(0,178,14),false)}){
            cam.transform.position=eye;cam.transform.LookAt(look);vis.Inspect(eye);for(int j=0;j<4;j++)yield return null;
            for(int mode=0;mode<2;mode++){swap.Select(mode);yield return null;Shoot(cam,station+"-"+"AB"[mode],false);if(both)Shoot(cam,station+"-"+"AB"[mode],true);}
        }
        swap.Select(1);passages.Add("x,site_y,expected_height,measured_height,collider");
        foreach(float y in new[]{27.40f,28.70f,30.00f})for(int j=0;j<=20;j++){
            float x=-51.98f+j*.497f,target=.003f+(-42-x)*.0447f;
            if(!Physics.Raycast(P(x,y,3),Vector3.down,out var hit,5,1<<10)||Mathf.Abs(hit.point.y-target)>.002f)throw new Exception("ramp ray "+x+" "+y+" "+hit.point);
            passages.Add(FormattableString.Invariant($"{x:F3},{y:F3},{target:F4},{hit.point.y:F4},{hit.collider.name}"));
        }
        trail.Add("target_x,target_site_y,x,site_y,foot_height");Pose(0,4);
        var path=new (float x,float y,float h)[]{(0,11.5f,0),(-30,11.5f,0),(-30,28.7f,0),(-41.5f,28.7f,0),(-47,28.7f,.226f),(-53.95f,28.7f,.45f),(-54.04f,25.5f,.45f),(-54.05f,30,.45f),(-65.5f,30,.45f),(-70.9f,30.15f,.45f),(-65.5f,30.15f,.45f),(-65.5f,32.24f,.30f),(-65.5f,32.68f,.15f),(-65.5f,40,0),(-65.5f,30.05f,.45f),(-54.02f,30.05f,.45f),(-53.95f,28.7f,.45f),(-47,28.7f,.226f),(-30,28.7f,0),(-30,40,0),(0,40,0),(0,143,0),(0,172.6f,3.63f)};
        foreach(var p in path){foreach(var _ in Walk(p.x,p.y))yield return null;motor.HardStop();for(int k=0;k<35;k++)motor.Tick(1f/60);
            if(Mathf.Abs(cc.transform.position.y-(p.h+.025f))>.16f)throw new Exception("floor "+p.x+" "+p.y+" "+cc.transform.position);
            if(p.x< -52&&p.y<32)Check(!swap.Next(cc.transform.position),"layout locked under porch");
        }
        Check(cc.transform.position.y>3.60,"went through west portal, up and down grade, steps both directions, to main door");
    }
}
