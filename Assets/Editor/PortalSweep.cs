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
[InitializeOnLoad] public static class PortalSweep {
    const string Key="neutral-door-width";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static PortalSweep(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Run()=>Start("east","Assets/HallLightLab/LightLab.unity");
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}

    static string Root=>Environment.GetEnvironmentVariable("VT_PORTAL");
    static int Capture(Camera c, RenderTexture rt,Texture2D im,string file=null){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;
        if(file!=null)File.WriteAllBytes(Path.Combine(Root,"Views",file+".png"),im.EncodeToPNG());
        if(file!=null)return -1;
        int area=0;foreach(var p in im.GetRawTextureData<Color32>())if(p.r>190&&p.b>190&&p.g<85)area++;
        return area;
    }
    static IEnumerator Go(UXApp app){
        for(int j=0;j<12;j++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;
        var lab=UnityEngine.Object.FindAnyObjectByType<HallLightSwitch>();var c=new GameObject("Door-width observer").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var marker=new Material(Shader.Find("Universal Render Pipeline/Unlit"));marker.color=Color.magenta;var body=lab.gauge[0];int all=c.cullingMask;int originalLayer=body.gameObject.layer;
        if(UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Any(a=>a.gameObject.layer==31))throw new Exception("reserved reference layer is occupied");
        var rows=new List<string>{"orientation,player_x,player_y,eye_x,eye_y,eye_height,fov,visible,unobstructed"};
        foreach(bool portrait in new[]{false,true}){
            int w=portrait?540:960,h=portrait?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));var rt=new RenderTexture(w,h,24);rt.Create();var im=new Texture2D(w,h,TextureFormat.RGBA32,false);string tag=portrait?"P":"L";
            for(int i=-12;i<=12;i++){
                float x=i*.25f;var cc=app.actor;cc.enabled=false;cc.transform.position=new(x,3.695f,23.5f);cc.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();for(int j=0;j<30;j++)app.Motor.Tick(1f/60);
                app.Follow.Yaw=0;app.Follow.Pitch=13;for(int j=0;j<160;j++)app.Follow.Tick(1f/60,portrait,false,Vector3.zero);
                c.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);c.aspect=(float)w/h;c.fieldOfView=app.view.fieldOfView;vis.Inspect(c.transform.position);lab.Select(2);yield return null;
                var position=cc.transform.position;if(Mathf.Abs(position.x-x)>.03f||Mathf.Abs(position.z-23.5f)>.03f)throw new Exception("pose collision "+position);
                if(i%4==0||Math.Abs(i)==6)Capture(c,rt,im,tag+"_"+i);
                body.sharedMaterial=marker;body.gameObject.layer=31;c.cullingMask=all|1<<31;
                int visible=Capture(c,rt,im);var clear=c.clearFlags;var sky=c.backgroundColor;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Color.black;c.cullingMask=1<<31;int refArea=Capture(c,rt,im);
                c.clearFlags=clear;c.backgroundColor=sky;c.cullingMask=all;body.gameObject.layer=originalLayer;lab.Select(2);
                if(refArea<300||visible>refArea*1.01)throw new Exception("mask area "+visible+" vs "+refArea);
                var eye=c.transform.position;rows.Add(FormattableString.Invariant($"{tag},{position.x:F3},{position.z+148:F3},{eye.x:F3},{eye.z+148:F3},{eye.y:F3},{c.fieldOfView},{visible},{refArea}"));
            }
            c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(rt);
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/width.csv"),rows);
    }
}
