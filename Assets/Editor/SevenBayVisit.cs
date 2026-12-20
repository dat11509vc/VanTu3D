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

[InitializeOnLoad] public static class SevenBayVisit{
    const string Key="seven-bay-interior-proof";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static SevenBayVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Reference()=>Begin("stone",SevenBayEditor.Main);
    public static void Study()=>Begin("SB1",SevenBayEditor.Main);

    static void Finish(int code){
        SessionState.EraseString(Key);
        EditorBuildSettings.scenes=new[]{EastLinksEditor.Main,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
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
        File.WriteAllBytes(Path.Combine(SevenBayEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static int Mask(Camera c,bool portrait){
        var rt=RenderTexture.GetTemporary(portrait?360:640,portrait?640:360,24);var old=RenderTexture.active;c.targetTexture=rt;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
        int count=0;foreach(var p in tex.GetRawTextureData<Color32>())if(p.r>195&&p.b>195&&p.g<82)count++;
        c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);return count;
    }
    static IEnumerator Walk(UXApp app){
        for(int j=0;j<14;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
        var actor=app.actor;var motor=app.Motor;foreach(var o in actor.GetComponentsInChildren<Renderer>())o.enabled=false;
        var cam=new GameObject("Survey eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        bool proposal=Tag=="SB1";var floor=GameObject.Find("SB1 | floor study");var posts=GameObject.Find("SB1 | interior contacts");floor.SetActive(proposal);posts.SetActive(proposal);Physics.SyncTransforms();
        var body=GameObject.Find("Folded gauge").GetComponent<Renderer>();var finish=body.sharedMaterial;var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.color=Color.magenta;
        var checks=new List<string>{"x,site_y,direction,final_signed_offset,blocked"};
        void Reset(Vector2 xy){actor.enabled=false;actor.transform.position=Site(xy.x,xy.y,3.70f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();}
        foreach(float x in new[]{-17.5f,-10.5f,-3.5f,3.5f,10.5f,17.5f})foreach(float y in new[]{178.4f,185.6f,193.8f})foreach(int sign in new[]{-1,1}){
            Reset(new(x-1.5f*sign,y));motor.SetIntent(new Vector2(sign,0),0);for(int k=0;k<76;k++)motor.Tick(1f/60);
            float end=(actor.transform.position.x-x)*sign;bool blocked=end<-.52f;checks.Add(FormattableString.Invariant($"{x},{y},{sign},{end:F4},{blocked}"));
            if(proposal&&!blocked)throw new Exception("column leak "+x+" "+y+" "+end);
        }
        File.WriteAllLines(Path.Combine(SevenBayEditor.Root,"Reports/column-motor-"+Tag+".csv"),checks);
        var rows=new List<string>{"name,orientation,eye_x,eye_site_y,eye_height,visible,isolated"};
        var stations=new List<(string,Vector2,bool)>{("threshold",new(0,171.5f),true),("outside-left",new(-1.5f,171.5f),true),("outside-right",new(1.5f,171.5f),true)};
        foreach(var y in new[]{181.5f,190.8f})foreach(int x in new[]{-21,-14,-7,0,7,14,21})stations.Add(($"bay-{x}-{(y<185?"S":"N")}",new(x,y),false));
        stations.Add(("east-turn",new(14,185.6f),false));stations.Add(("west-turn",new(-14,185.6f),false));
        foreach(var (key,xy,follow) in stations)foreach(bool port in new[]{false,true}){
            var eye=Site(xy.x,xy.y,5.256f);app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));
            if(follow){Reset(xy);for(int k=0;k<24;k++)motor.Tick(1f/60);app.Follow.Yaw=0;app.Follow.Pitch=13;
                for(int k=0;k<140;k++)app.Follow.Tick(1f/60,port,false,Vector3.zero);
                cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;
            }else{cam.transform.position=eye;cam.transform.LookAt(Site(0,186,6));cam.fieldOfView=2*Mathf.Atan(18f/26/(port?1:16f/9))*Mathf.Rad2Deg;}
            cam.aspect=port?9f/16:16f/9;courses.Inspect(cam.transform.position);for(int k=0;k<4;k++)yield return null;
            if(key=="threshold"||key=="bay-0-S"||key=="bay-21-S"||key=="bay--14-N"||key=="east-turn")Photo(cam,key,port);
            int layer=body.gameObject.layer;var all=cam.cullingMask;var clear=cam.clearFlags;var bg=cam.backgroundColor;
            body.gameObject.layer=31;body.sharedMaterial=mark;cam.cullingMask=all|(1<<31);int vis=Mask(cam,port);
            cam.cullingMask=1<<31;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;int iso=Mask(cam,port);
            cam.cullingMask=all;cam.clearFlags=clear;cam.backgroundColor=bg;body.gameObject.layer=layer;body.sharedMaterial=finish;
            if(iso<30||vis>iso+4)throw new Exception(key+" mask "+vis+" "+iso);
            var c=cam.transform.position;rows.Add(FormattableString.Invariant($"{key},{(port?"P":"L")},{c.x:F4},{c.z+148:F4},{c.y:F4},{vis},{iso}"));
        }
        File.WriteAllLines(Path.Combine(SevenBayEditor.Root,"Reports/sight-"+Tag+".csv"),rows);
        Reset(new(0,170.4f));var log=new List<string>{"target_x,target_y,actual_x,actual_y,foot_height,distance_m"};float dist=0;
        var goals=new List<Vector2>{new(0,175),new(0,181.5f),new(21,181.5f),new(14,181.5f),new(14,190.8f),new(21,190.8f),new(-21,190.8f),new(-14,190.8f),new(-14,181.5f),new(-21,181.5f),new(0,181.5f),new(0,170.4f)};
        foreach(var g in goals){
            bool ok=false;for(int k=0;k<1400;k++){var p=actor.transform.position;var d=g-new Vector2(p.x,p.z+148);
                if(d.magnitude<.08f){motor.HardStop();log.Add(FormattableString.Invariant($"{g.x},{g.y},{p.x:F4},{p.z+148:F4},{p.y:F4},{dist:F4}"));ok=true;break;}
                motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var step=actor.transform.position-p;dist+=new Vector2(step.x,step.z).magnitude;if(k%30==0)yield return null;
            }if(!ok)throw new Exception("stalled "+g+" "+actor.transform.position);
        }
        File.WriteAllLines(Path.Combine(SevenBayEditor.Root,"Reports/routes-"+Tag+".csv"),log);
    }
}
