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
[InitializeOnLoad] public static class SeatFilm {
    const string Key="v11-seat-inspection";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static SeatFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old()=>Start("v10",SeatEditor.Base);public static void New()=>Start("v11",SeatEditor.Main);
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
        var actor=app.actor;actor.enabled=false;actor.transform.position=new(-6.5f,3.70f,17f);actor.enabled=true;Physics.SyncTransforms();var motor=app.Motor;motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
        var c=new GameObject("Walking observer").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;c.transform.position=actor.transform.position+Vector3.up*1.65f;while(!stone.Detailed||stone.Busy)yield return null;
        var dir=Path.GetFullPath(Path.Combine(SeatEditor.Root,"../../../.utmp/SeatFilm",Tag));Directory.CreateDirectory(dir);
        var rt=new RenderTexture(768,432,24);rt.Create();var im=new Texture2D(768,432,TextureFormat.RGB24,false);var rows=new List<string>{"frame,actor_x,ground_height,site_y"};
        foreach(var rend in actor.GetComponentsInChildren<Renderer>())rend.enabled=false;
        c.aspect=16f/9;c.fieldOfView=2*Mathf.Atan(18f/27/c.aspect)*Mathf.Rad2Deg;
        for(int i=0;i<108;i++){
            for(int j=0;j<4;j++){motor.SetIntent(new Vector2(.39f,0),0);motor.Tick(1f/60);}
            var p=actor.transform.position;c.transform.position=p+Vector3.up*1.65f;float centre=Mathf.SmoothStep(-3.5f,3.5f,Mathf.InverseLerp(-3.8f,.8f,p.x));c.transform.LookAt(new Vector3(centre,4.18f,18.2f));vis.Inspect(c.transform.position);yield return null;
            Snap(c,rt,im,Path.Combine(dir,i.ToString("000")+".jpg"),false);rows.Add(FormattableString.Invariant($"{i},{p.x:F3},{p.y:F3},{p.z+148:F3}"));
        }
        if(actor.transform.position.x<4.2f)throw new Exception("missed eastern plinth "+actor.transform.position);File.WriteAllLines(Path.Combine(SeatEditor.Root,"Reports/track-"+Tag+".csv"),rows);
        c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);
        foreach(var rend in actor.GetComponentsInChildren<Renderer>())rend.enabled=true;
        // Use approved FollowCamera for a normal approach and the same avatar at a near inspection distance.
        actor.enabled=false;actor.transform.position=new(-2.04f,3.70f,16.6f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<32;j++)motor.Tick(1f/60);
        var poses=new List<string>{"shot,eye_x,height,site_y,boom,avatar_hidden"};
        foreach(bool near in new[]{false,true})foreach(bool portrait in new[]{false,true}){
            int w=portrait?540:960,h=portrait?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=-42;app.Follow.Pitch=near?30:15;if(near)app.Follow.Pinch(2000,540);
            for(int j=0;j<180;j++)app.Follow.Tick(1f/60,portrait,true,Vector3.zero);
            c.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);c.aspect=(float)w/h;c.fieldOfView=app.view.fieldOfView;vis.Inspect(c.transform.position);yield return null;
            var target=new RenderTexture(w,h,24);target.Create();var tex=new Texture2D(w,h,TextureFormat.RGB24,false);string key=(near?"near":"follow")+(portrait?"-P":"-L");Snap(c,target,tex,Path.Combine(SeatEditor.Root,"Views",Tag+"-"+key+".png"),true);
            var eye=c.transform.position;poses.Add(FormattableString.Invariant($"{key},{eye.x:F4},{eye.y:F4},{eye.z+148:F4},{app.Follow.ActualDistance:F4},{app.Follow.AvatarHidden}"));c.targetTexture=null;target.Release();UnityEngine.Object.Destroy(tex);
        }
        File.WriteAllLines(Path.Combine(SeatEditor.Root,"Reports/player-"+Tag+".csv"),poses);
    }
}
