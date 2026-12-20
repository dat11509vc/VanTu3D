using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static class PondFilm {
    const string Key="lotus-film";
    static string Tag=>SessionState.GetString(Key,"");static IEnumerator run;static int frame;static double deadline;
    static PondFilm(){EditorApplication.update+=Update;}
    public static void Old(){Start("base",PondEditor.Base);}public static void New(){Start("new",PondEditor.Main);}
    static void Start(string t,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,t);EditorApplication.EnterPlaymode();}
    static void Update(){
        if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(run==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;run=Go(app);deadline=EditorApplication.timeSinceStartup+120;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Trial timed out");if(!run.MoveNext())End(0);
        }catch(Exception e){Debug.LogException(e);End(5);}
    }
    static void End(int result){SessionState.EraseString(Key);EditorApplication.Exit(result);}
    static IEnumerator Go(UXApp app){
        string path=Path.GetFullPath(Path.Combine(PondEditor.Root,"../../../.utmp/PondFilm",Tag));Directory.CreateDirectory(path);
        app.enabled=false;var actor=app.actor;actor.enabled=false;actor.transform.position=new Vector3(-43.25f,.04f,-88);actor.enabled=true;Physics.SyncTransforms();
        foreach(var mr in actor.GetComponentsInChildren<Renderer>())mr.enabled=false;var motor=new LocalMotor(actor);motor.Speed=4.8f;
        var cam=new GameObject("Eye on east bank").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.fieldOfView=53;cam.aspect=16f/9;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
        var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var rows=new List<string>{"frame,x,y,z"};var rt=new RenderTexture(704,396,24);rt.Create();var im=new Texture2D(704,396,TextureFormat.RGB24,false);cam.targetTexture=rt;
        for(int i=0;i<70;i++)motor.Tick(1f/60);
        var stream=UnityEngine.Object.FindAnyObjectByType<PondResidency>();
        cam.transform.position=actor.transform.position+Vector3.up*1.65f;
        if(stream){stream.observer=cam.transform;while(!stream.Bound)yield return null;}
        Shader.SetGlobalFloat("_VT_PondReviewClock",1);
        for(int i=0;i<120;i++){
            for(int k=0;k<4;k++){motor.SetIntent(Vector2.up*.28f,0);motor.Tick(1f/60);}
            var pos=actor.transform.position;cam.transform.position=pos+Vector3.up*1.65f;
            float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(22,110,i));
            cam.transform.LookAt(Vector3.Lerp(new Vector3(-46.45f,1.06f,-83.42f),new Vector3(-61,.8f,-73),t));
            Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f+i/15f);
            courses.Inspect(cam.transform.position);yield return null;
            var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,704,396),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(Path.Combine(path,i.ToString("000")+".jpg"),im.EncodeToJPG(94));
            rows.Add(FormattableString.Invariant($"{i},{pos.x:F3},{pos.y:F3},{pos.z:F3}"));
        }
        if(actor.transform.position.z< -79.5f||actor.transform.position.y<-.08f)throw new Exception("Traversal incomplete "+actor.transform.position);
        File.WriteAllLines(Path.Combine(PondEditor.Root,"Reports/track-"+Tag+".csv"),rows);cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(rt);
    }
}
