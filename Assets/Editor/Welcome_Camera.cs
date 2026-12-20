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
[InitializeOnLoad] public static class WelcomeCamera {
    const string Key="wp1-player-view";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static WelcomeCamera(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Run()=>Start("east","Assets/WelcomeStudy/WestWelcome.unity");
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}

    static string Root=>Environment.GetEnvironmentVariable("VT_WELCOME");
    static int Capture(Camera c, RenderTexture rt,Texture2D im,string file=null){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;
        if(file!=null)File.WriteAllBytes(Path.Combine(Root,"Views",file+".png"),im.EncodeToPNG());
        if(file!=null)return -1;
        int area=0;foreach(var p in im.GetRawTextureData<Color32>())if(p.r>190&&p.b>190&&p.g<85)area++;
        return area;
    }

    static IEnumerator Go(UXApp app){
        for(int j=0;j<15;j++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;
        var c=new GameObject("Player camera witness").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;
        var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.color=Color.magenta;
        var route=GameObject.Find("WP1__MapRoute").GetComponent<MeshRenderer>();var original=route.sharedMaterial;
        var rows=new List<string>{"station,orientation,orbit_distance,eye_x,eye_height,eye_site_y,route_ink_pixels"};
        foreach(var (name,x,y,z,yaw,pitch,zoom) in new (string,float,float,float,float,float,bool)[]{("gate",-30,22,.035f,0,13,false),("turn",-30,28.7f,.035f,-90,13,false),("counter",-54.10f,26.45f,.485f,-90,13,false),("reader",-54.10f,26.45f,.485f,-90,1,true)}){
            var cc=app.actor;cc.enabled=false;cc.transform.position=new(x,z,y-148);cc.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();for(int j=0;j<25;j++)app.Motor.Tick(1f/60);
            foreach(bool port in new[]{false,true}){
                int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=pitch;if(zoom)app.Follow.Pinch(2000,540);
                for(int j=0;j<180;j++)app.Follow.Tick(1f/60,port,true,Vector3.zero);
                c.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);c.aspect=(float)w/h;c.fieldOfView=app.view.fieldOfView;vis.Inspect(c.transform.position);yield return null;
                var rt=new RenderTexture(w,h,24);rt.Create();var im=new Texture2D(w,h,TextureFormat.RGBA32,false);string key=port?"P":"L";Capture(c,rt,im,"phone-"+name+"-"+key);route.sharedMaterial=mark;int area=Capture(c,rt,im);route.sharedMaterial=original;
                c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(rt);
                var e=c.transform.position;rows.Add(FormattableString.Invariant($"{name},{key},{app.Follow.ActualDistance:F3},{e.x:F3},{e.y:F3},{e.z+148:F3},{area}"));
            }
        }File.WriteAllLines(Path.Combine(Root,"Reports/phone-camera.csv"),rows);
    }
}
