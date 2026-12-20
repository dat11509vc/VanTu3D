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
[InitializeOnLoad] public static class SouthFilm {
    const string Key="south-approach-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static SouthFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Run()=>Start("east",SouthEditor.Main);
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
        var actor=app.actor;actor.enabled=false;actor.transform.position=new(30,.05f,9-148);actor.enabled=true;Physics.SyncTransforms();foreach(var mr in actor.GetComponentsInChildren<Renderer>())mr.enabled=false;
        var motor=app.Motor;motor.HardStop();for(int i=0;i<75;i++)motor.Tick(1f/60);
        var c=new GameObject("Eye crossing ceremonial axis").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;c.aspect=16f/9;c.fieldOfView=2*Mathf.Atan(18f/24/c.aspect)*Mathf.Rad2Deg;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var states=UnityEngine.Object.FindAnyObjectByType<EntranceComparison>();
        var dir=Path.GetFullPath(Path.Combine(SouthEditor.Root,"../../../.utmp/SouthFilm"));foreach(string tag in new[]{"A","B"})Directory.CreateDirectory(Path.Combine(dir,tag));
        var rows=new List<string>{"frame,x,eye_height,site_y,yaw"};var rt=new RenderTexture(768,432,24);rt.Create();var im=new Texture2D(768,432,TextureFormat.RGB24,false);
        for(int i=0;i<120;i++){
            states.Select(1);for(int j=0;j<4;j++){motor.SetIntent(new Vector2(0,.75f),0);motor.Tick(1f/60);}
            var pos=actor.transform.position;float turn=Mathf.SmoothStep(0,1,i/72f);
            c.transform.position=pos+Vector3.up*1.65f;c.transform.rotation=Quaternion.Euler(-3,Mathf.Lerp(-52,-10,turn),0);vis.Inspect(c.transform.position);yield return null;
            for(int mode=0;mode<2;mode++){states.Select(mode);Snap(c,rt,im,Path.Combine(dir,mode==0?"A":"B",i.ToString("000")+".jpg"),false);}
            rows.Add(FormattableString.Invariant($"{i},{pos.x:F3},{c.transform.position.y:F3},{pos.z+148:F3},{c.transform.eulerAngles.y:F2}"));
        }
        if(actor.transform.position.z+148<28)throw new Exception("incomplete east crossing "+actor.transform.position);File.WriteAllLines(Path.Combine(SouthEditor.Root,"Reports/film-trace.csv"),rows);c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);
    }
}
