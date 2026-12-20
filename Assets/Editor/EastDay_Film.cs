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
[InitializeOnLoad] public static class EastLightFilm {
    const string Key="east-veranda-walk";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static EastLightFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorBuildSettings.scenes=new[]{scene,tag=="v13"?EastLightEditor.East:EastLightEditor.OriginalEast,EastLightEditor.Pond}.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old()=>Start("v12",EastLightEditor.Base);public static void New()=>Start("v13",EastLightEditor.Main);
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
        var actor=app.actor;actor.enabled=false;actor.transform.position=new(55,.06f,-42);actor.enabled=true;Physics.SyncTransforms();var motor=app.Motor;motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
        var c=new GameObject("Eye walking to east doors").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;
        var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=actor.transform;c.transform.position=actor.transform.position+Vector3.up*1.65f;while(!stream.Bound)yield return null;
        var detail=UnityEngine.SceneManagement.SceneManager.GetSceneByName(EastHallStream.DetailScene);if(detail.path!=(Tag=="v13"?EastLightEditor.East:EastLightEditor.OriginalEast))throw new Exception(detail.path);
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var dir=Path.GetFullPath(Path.Combine(EastLightEditor.Root,"../../../.utmp/EastLightFilm",Tag));Directory.CreateDirectory(dir);
        var rt=new RenderTexture(768,432,24);rt.Create();var im=new Texture2D(768,432,TextureFormat.RGB24,false);var rows=new List<string>{"frame,x,foot_height,site_y"};
        foreach(var rend in actor.GetComponentsInChildren<Renderer>())rend.enabled=false;
        c.aspect=16f/9;c.fieldOfView=2*Mathf.Atan(18f/27/c.aspect)*Mathf.Rad2Deg;
        for(int i=0;i<120;i++){
            for(int j=0;j<4;j++){motor.SetIntent(new Vector2(0,.32f),0);motor.Tick(1f/60);}
            var p=actor.transform.position;c.transform.position=p+Vector3.up*1.65f;float dest=Mathf.Lerp(4.0f,2.85f,Mathf.InverseLerp(-42,-30,p.z));c.transform.LookAt(new Vector3(55,dest,-27.5f));vis.Inspect(c.transform.position);yield return null;
            Snap(c,rt,im,Path.Combine(dir,i.ToString("000")+".jpg"),false);rows.Add(FormattableString.Invariant($"{i},{p.x:F3},{p.y:F3},{p.z+148:F3}"));
        }
        if(actor.transform.position.y<.87f||actor.transform.position.z< -31)throw new Exception("did not climb approach "+actor.transform.position);
        File.WriteAllLines(Path.Combine(EastLightEditor.Root,"Reports/track-"+Tag+".csv"),rows);c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);
        foreach(var rend in actor.GetComponentsInChildren<Renderer>())rend.enabled=true;
        var native=new List<string>{"key,x,height,site_y,fov,boom"};
        foreach(bool near in new[]{false,true})foreach(bool portrait in new[]{false,true}){
            int w=portrait?540:960,h=portrait?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=0;app.Follow.Pitch=near?-5:9;if(near)app.Follow.Pinch(2000,540);
            for(int j=0;j<180;j++)app.Follow.Tick(1f/60,portrait,true,Vector3.zero);
            c.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);c.aspect=(float)w/h;c.fieldOfView=app.view.fieldOfView;vis.Inspect(c.transform.position);yield return null;
            var target=new RenderTexture(w,h,24);target.Create();var tex=new Texture2D(w,h,TextureFormat.RGB24,false);string key=(near?"reader":"orbit")+(portrait?"-P":"-L");Snap(c,target,tex,Path.Combine(EastLightEditor.Root,"Views",Tag+"-"+key+".png"),true);
            var eye=c.transform.position;native.Add(FormattableString.Invariant($"{key},{eye.x:F3},{eye.y:F3},{eye.z+148:F3},{c.fieldOfView},{app.Follow.ActualDistance:F3}"));c.targetTexture=null;target.Release();UnityEngine.Object.Destroy(tex);
        }
        File.WriteAllLines(Path.Combine(EastLightEditor.Root,"Reports/native-"+Tag+".csv"),native);
        while(actor.transform.position.z>-82){for(int j=0;j<8;j++){motor.SetIntent(Vector2.down,0);motor.Tick(1f/60);}yield return null;}
        while(stream.Bound||UnityEngine.SceneManagement.SceneManager.GetSceneByName(EastHallStream.DetailScene).isLoaded)yield return null;
        if(stream.loads!=1||stream.releases!=1||stream.proxy.Any(o=>!o.enabled))throw new Exception("east detail eviction");
        File.WriteAllText(Path.Combine(EastLightEditor.Root,"Reports/stream-"+Tag+".txt"),"Loaded east detail once, left on the original stair, restored proxy, unloaded detail once.");
    }
}
