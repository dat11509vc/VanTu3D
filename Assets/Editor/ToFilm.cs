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
public static class ToFilm {
    const string Key="ancestor-walk-film";
    static string Tag=>SessionState.GetString(Key,"");static IEnumerator run;static int frame;static double deadline;
    static ToFilm(){EditorApplication.update+=Update;}
    public static void Old(){Start("mp1",ToEditor.Base);}public static void New(){Start("study",ToEditor.Main);}
    static void Start(string t,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,t);EditorApplication.EnterPlaymode();}
    static void Update(){
        if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(run==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;run=Go(app);deadline=EditorApplication.timeSinceStartup+120;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Trial timed out");if(!run.MoveNext())End(0);
        }catch(Exception e){Debug.LogException(e);End(5);}
    }
    static void End(int result){SessionState.EraseString(Key);EditorApplication.Exit(result);}
    static IEnumerator Go(UXApp app){
        string path=Path.GetFullPath(Path.Combine(ToEditor.Root,"../../../.utmp/ToFilm",Tag));Directory.CreateDirectory(path);
        app.enabled=false;QualitySettings.renderPipeline=app.proofPipeline;var actor=app.actor;actor.enabled=false;actor.transform.position=new Vector3(-40,.055f,42);actor.enabled=true;Physics.SyncTransforms();
        foreach(var mr in actor.GetComponentsInChildren<Renderer>())mr.enabled=false;var motor=new LocalMotor(actor);motor.Speed=4.8f;
        var cam=new GameObject("Eye approaching the bell").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;cam.fieldOfView=58;cam.aspect=16f/9;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
        var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var rows=new List<string>{"frame,x,y,z"};var rt=new RenderTexture(704,396,24);rt.Create();var im=new Texture2D(704,396,TextureFormat.RGB24,false);cam.targetTexture=rt;
        for(int i=0;i<70;i++)motor.Tick(1f/60);
        var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;
        Vector2 Lane(float t){
            float s=1-t;return new Vector2(-(40*s*s*s+120*s*s*t+90*s*t*t+15*t*t*t),190*s*s*s+618*s*s*t+639*s*t*t+213*t*t*t-148);
        }
        int segment=1;for(int i=0;i<225;i++){
            for(int k=0;k<4;k++){
                var p=actor.transform.position;var target=segment<=32?Lane(segment/32f):new Vector2(-6.5f,65.0f);
                var delta=target-new Vector2(p.x,p.z);if(delta.magnitude<.12f&&segment<=32)segment++;
                motor.SetIntent(delta.magnitude<.08f?Vector2.zero:delta.normalized*.68f,0);motor.Tick(1f/60);
            }
            var pos=actor.transform.position;cam.transform.position=pos+Vector3.up*1.65f;
            float pan=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,95,i));cam.transform.LookAt(Vector3.Lerp(new Vector3(-14,2.9f,73),new Vector3(0,4.5f,80),pan));
            courses.Inspect(cam.transform.position);yield return null;
            var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,704,396),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(Path.Combine(path,i.ToString("000")+".jpg"),im.EncodeToJPG(94));
            rows.Add(FormattableString.Invariant($"{i},{pos.x:F3},{pos.y:F3},{pos.z:F3}"));
        }
        if(actor.transform.position.x< -10||actor.transform.position.z<64.7f)throw new Exception("Traversal incomplete "+actor.transform.position);
        File.WriteAllLines(Path.Combine(ToEditor.Root,"Reports/track-"+Tag+".csv"),rows);cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(rt);
    }
}
