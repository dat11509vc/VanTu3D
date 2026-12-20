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
[InitializeOnLoad] public static class GateFilm {
    const string Key="g1-main-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static GateFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old()=>Start("v13",TimberEditor.Base);public static void New()=>Start("v14",TimberEditor.Main);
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
        var actor=app.actor;actor.enabled=false;actor.transform.position=new(1.50f,.06f,-142);actor.enabled=true;Physics.SyncTransforms();var motor=app.Motor;motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
        var c=new GameObject("Walking through the middle gate").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var dir=Path.GetFullPath(Path.Combine(TimberEditor.Root,"../../../.utmp/GateMainFilm",Tag));Directory.CreateDirectory(dir);
        var rt=new RenderTexture(768,432,24);rt.Create();var im=new Texture2D(768,432,TextureFormat.RGB24,false);var rows=new List<string>{"frame,x,foot_height,site_y,yaw,upward_pitch"};
        foreach(var rend in actor.GetComponentsInChildren<Renderer>())rend.enabled=false;
        c.aspect=16f/9;c.fieldOfView=2*Mathf.Atan(18f/23/c.aspect)*Mathf.Rad2Deg;
        for(int i=0;i<132;i++){
            for(int j=0;j<4;j++){motor.SetIntent(new Vector2(-.035f,.64f),0);motor.Tick(1f/60);}
            var p=actor.transform.position;c.transform.position=p+Vector3.up*1.65f;float y=p.z+148;
            float peek=Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,17.8f,y))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(18.7f,27.5f,y)));
            float yaw=-31*peek,up=4+29*peek;c.transform.rotation=Quaternion.Euler(-up,yaw,0);vis.Inspect(c.transform.position);yield return null;
            Snap(c,rt,im,Path.Combine(dir,i.ToString("000")+".jpg"),false);rows.Add(FormattableString.Invariant($"{i},{p.x:F4},{p.y:F4},{y:F4},{yaw:F3},{up:F3}"));
        }if(actor.transform.position.z+148<31)throw new Exception("gate passage incomplete");File.WriteAllLines(Path.Combine(TimberEditor.Root,"Reports/film-"+Tag+".csv"),rows);
        c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);
    }
}
