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
using VanTu.UX00R02B;

[InitializeOnLoad] public static class SLVisit{
    const string Key="sl-optical-walk";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static SLVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Run()=>Begin("SL",SLEditor.Main);
    public static void Measure()=>Begin("measure",SLEditor.Main);


    static void Finish(int code){
        SessionState.EraseString(Key);
        EditorBuildSettings.scenes=new[]{HallPostsEditor.Main,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorApplication.Exit(code);
    }
    static void Tick(){
        if(Tag==""||!Application.isPlaying||last==Time.frameCount)return;last=Time.frameCount;
        try{
            if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Walk(app);deadline=EditorApplication.timeSinceStartup+200;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("visit timeout");
            if(!task.MoveNext())Finish(0);
        }catch(Exception ex){Debug.LogException(ex);Finish(4);}
    }
    static Vector3 Site(float x,float y,float h)=>new(x,h,y-148);
    static void Photo(Camera cam,string station,bool portrait){
        int w=portrait?540:960,h=portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
        cam.targetTexture=target;cam.aspect=(float)w/h;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(SLEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int j=0;j<18;j++)yield return null;var choice=UnityEngine.Object.FindAnyObjectByType<SLChoice>();
        if(!choice||choice.Opened||!GameObject.Find("MP1 | 18 interior post contacts")||!GameObject.Find("E1__Paving")||!GameObject.Find("G1 | Tam quan MP1"))throw new Exception("context");
        var button=app.Hud.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name=="Side light comparison");
        var pt=RectTransformUtility.WorldToScreenPoint(app.view,button.transform.TransformPoint(button.GetComponent<RectTransform>().rect.center));if(!app.Hud.HitTest(pt))throw new Exception("HUD competition");
        button.onClick.Invoke();if(!choice.Opened)throw new Exception("toggle");button.onClick.Invoke();if(choice.Mode!=2||!choice.practical.enabled)throw new Exception("accent toggle");button.onClick.Invoke();app.OpenSettings();yield return null;yield return null;if(button.gameObject.activeSelf)throw new Exception("settings overlap");app.CloseSettings();yield return null;
        var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var actor=app.actor;var motor=app.Motor;
        foreach(var m in actor.GetComponentsInChildren<Renderer>())m.enabled=false;
        var cam=new GameObject("Matched visitor").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        if(Tag=="measure"){
            var body=GameObject.Find("Folded gauge").GetComponent<MeshRenderer>();var mat=body.sharedMaterial;var marker=new Material(Shader.Find("Hidden/VTLab/Normal zones"));int layer=body.gameObject.layer;
            foreach(bool port in new[]{false,true})foreach(var (site,sy) in new[]{("threshold",171.5f),("pause",181.5f)}){
                app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));
                actor.enabled=false;actor.transform.position=Site(0,sy,3.70f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<30;j++)motor.Tick(1f/60);
                app.Follow.Pitch=13;app.Follow.Yaw=0;for(int k=0;k<160;k++)app.Follow.Tick(1f/60,port,false,Vector3.zero);
                cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.aspect=port?9f/16:16f/9;cam.fieldOfView=app.view.fieldOfView;course.Inspect(cam.transform.position);
                for(int i=0;i<3;i++){choice.Select(i);for(int k=0;k<8;k++)yield return null;Photo(cam,site+"-"+i,port);}
                body.gameObject.layer=31;body.sharedMaterial=marker;int mask=cam.cullingMask;cam.cullingMask=mask|1<<31;Photo(cam,site+"-mask",port);
                var clear=cam.clearFlags;var bg=cam.backgroundColor;cam.cullingMask=1<<31;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;Photo(cam,site+"-iso",port);
                cam.cullingMask=mask;cam.clearFlags=clear;cam.backgroundColor=bg;body.gameObject.layer=layer;body.sharedMaterial=mat;
            }
            yield break;
        }
        var stations=new (string,Vector3,Vector3)[]{
         ("door",Site(0,171.5f,5.28f),Site(0,186,6)),("stop",Site(0,181.5f,5.256f),Site(0,186,6)),
         ("west",Site(-14,185.6f,5.256f),Site(-23.8f,182,6.5f)),("east",Site(14,185.6f,5.256f),Site(23.8f,182,6.5f)),
         ("floor",Site(-18,180,5.256f),Site(-21,183,3.8f)),("across",Site(0,181.5f,5.256f),Site(-21,184,7)),
         ("outside",Site(-34,177,1.65f),Site(-24,182,7)),("yard",Site(0,108,1.65f),Site(0,179,14))};
        foreach(int mode in new[]{0,1,2}){
          choice.Select(mode);
          foreach(var (key,p,t) in stations){
            cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int k=0;k<8;k++)yield return null;
            foreach(bool port in new[]{false,true}){cam.fieldOfView=2*Mathf.Atan(18f/25/(port?1f:16f/9))*Mathf.Rad2Deg;Photo(cam,(mode==2?"lamp-":mode==1?"open-":"closed-")+key,port);}
          }
        }
        var log=new List<string>{"mode,x,site_y,actual_x,actual_y,foot_h,walk_m"};
        foreach(int mode in new[]{0,1,2}){
            choice.Select(mode);actor.enabled=false;actor.transform.position=Site(0,170.4f,3.70f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();float dist=0;
            foreach(var g in new Vector2[]{new(0,175),new(0,181.5f),new(14,181.5f),new(14,190.8f),new(-14,190.8f),new(-14,181.5f),new(0,181.5f),new(0,170.4f)}){
                bool ok=false;for(int k=0;k<1500;k++){var pos=actor.transform.position;var d=g-new Vector2(pos.x,pos.z+148);
                  if(d.magnitude<.08f){motor.HardStop();log.Add(FormattableString.Invariant($"{mode},{g.x},{g.y},{pos.x:F4},{pos.z+148:F4},{pos.y:F4},{dist:F4}"));ok=true;break;}
                  motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var delta=actor.transform.position-pos;dist+=new Vector2(delta.x,delta.z).magnitude;if(k%32==0)yield return null;
                }if(!ok)throw new Exception("stalled "+g);
            }
        }
        File.WriteAllLines(Path.Combine(SLEditor.Root,"Reports/walk.csv"),log);
    }
}
