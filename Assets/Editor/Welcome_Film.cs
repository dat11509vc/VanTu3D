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
[InitializeOnLoad] public static class WelcomeFilm {
    const string Key="welcome-porch-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static WelcomeFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Run()=>Start("east",WelcomeEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
    static IEnumerator Go(UXApp app){
        for(int i=0;i<15;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;
        var actor=app.actor;actor.enabled=false;actor.transform.position=new(-30,.05f,15-148);actor.enabled=true;Physics.SyncTransforms();foreach(var mr in actor.GetComponentsInChildren<Renderer>())mr.enabled=false;
        var motor=app.Motor;motor.HardStop();for(int i=0;i<75;i++)motor.Tick(1f/60);
        var c=new GameObject("Eye crossing ceremonial axis").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;c.aspect=16f/9;c.fieldOfView=2*Mathf.Atan(18f/24/c.aspect)*Mathf.Rad2Deg;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var dir=Path.GetFullPath(Path.Combine(WelcomeEditor.Root,"../../../.utmp/WelcomeFilm"));Directory.CreateDirectory(dir);
        var route=new[]{new Vector2(-30,28.7f),new(-53.95f,28.7f),new(-54.18f,26.42f)};var rows=new List<string>{"frame,x,site_y,eye_height,yaw"};int step=0,hold=0,frameNumber=0;float yaw=0;
        var rt=new RenderTexture(768,432,24);rt.Create();var im=new Texture2D(768,432,TextureFormat.RGB24,false);
        while(hold<22 && frameNumber<340){
            for(int j=0;j<4;j++){
                var pos=actor.transform.position;var d=route[Math.Min(step,route.Length-1)]-new Vector2(pos.x,pos.z+148);
                if(step<route.Length && d.magnitude<.12f)step++;
                if(step==route.Length)motor.HardStop();else motor.SetIntent(d.normalized*.68f,0);
                motor.Tick(1f/60);
            }
            var p=actor.transform.position;c.transform.position=p+Vector3.up*1.65f;
            float aim=step==0?Mathf.Lerp(0,-25,Mathf.InverseLerp(16,26,p.z+148)):step==1?-90:-96;
            yaw=Mathf.MoveTowardsAngle(yaw,aim,3.5f);c.transform.rotation=Quaternion.Euler(step>=2?0:1,yaw,0);vis.Inspect(c.transform.position);yield return null;
            Snap(c,rt,im,Path.Combine(dir,frameNumber.ToString("000")+".jpg"),false);rows.Add(FormattableString.Invariant($"{frameNumber},{p.x:F3},{p.z+148:F3},{c.transform.position.y:F3},{yaw:F2}"));frameNumber++;if(step==route.Length)hold++;
        }
        if(hold<22 || actor.transform.position.y<.43f)throw new Exception("welcome film incomplete "+actor.transform.position);
        File.WriteAllLines(Path.Combine(WelcomeEditor.Root,"Reports/film.csv"),rows);c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);
    }
}
