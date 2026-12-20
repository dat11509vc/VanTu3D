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
[InitializeOnLoad]
public static class PorchViews {
    const string Key="porch-light-play";
    static string Tag=>SessionState.GetString(Key,"");static IEnumerator run;static int frame;static double deadline;
    static PorchViews(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old(){Start("base",PorchEditor.Base);}public static void New(){Start("new",PorchEditor.Main);}
    static void Tick(){
        if(!Application.isPlaying||Tag==""||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(run==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;run=Survey(app);deadline=EditorApplication.timeSinceStartup+150;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Capture timed out");if(!run.MoveNext())End(0);
        }catch(Exception ex){Debug.LogException(ex);End(6);}
    }
    static void End(int result){Shader.SetGlobalFloat("_VT_PorchDisableDiffuse",0);Shader.SetGlobalFloat("_VT_PorchDisableSpecular",0);SessionState.EraseString(Key);EditorApplication.Exit(result);}
    static void Capture(Camera c,string file,float lens,bool portrait){
        int w=portrait?540:960,h=portrait?960:540;c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/lens/(portrait?1:c.aspect))*Mathf.Rad2Deg;
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);var prev=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(PorchEditor.Root,"Views/"+file+(portrait?"_port":"")+".png"),tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);
    }
    static IEnumerator Survey(UXApp app){
        for(int i=0;i<10;i++)yield return null;app.enabled=false;var cam=new GameObject("Fixed observer").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;
        var shadow=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();if(shadow)shadow.eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        var targets=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.sharedMaterials.Any(v=>v&&v.shader.name=="VanTu/MP1/Timber in reflected daylight")).ToDictionary(m=>m,m=>m.sharedMaterials);
        var mats=targets.Values.SelectMany(v=>v).Distinct().Where(m=>m&&m.shader.name=="VanTu/MP1/Timber in reflected daylight").ToArray();
        var live=mats.ToDictionary(m=>m,m=>new Material(m));foreach(var pair in targets)pair.Key.sharedMaterials=pair.Value.Select(m=>live.ContainsKey(m)?live[m]:m).ToArray();
        var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.color=Color.magenta;
        foreach(var (name,eye,at,lens,vertical) in new (string,Vector3,Vector3,float,bool)[]{
           ("yard",new(0,1.65f,-40),new(0,14.1f,30),29,false),("steps",new(-5,2.85f,8),new(0,7.5f,24.5f),30,true),
           ("threshold",new(-1.35f,5.25f,19.8f),new(1.2f,6.3f,24.8f),27,true),
           ("along",new(-9.2f,5.25f,19.5f),new(2,7.45f,23.3f),30,false),
           ("gatebay",new(0,5.25f,16.25f),new(0,7.4f,25.1f),26,false),
           ("joinery",new(-2.6f,5.25f,21.1f),new(-3.4f,9.4f,24.8f),34,false),
           ("west",new(-27,5.25f,29),new(-24.1f,6.25f,36),27,false),("east",new(27,5.25f,29),new(24.1f,6.25f,36),27,false),
           ("rear",new(12,1.65f,64),new(3,7.8f,50),31,false)}){
            cam.transform.position=eye;cam.transform.LookAt(at);courses.Inspect(eye);for(int i=0;i<4;i++)yield return null;
            foreach(string which in Tag=="new"?new[]{"new","bounce","zero","mask"}:new[]{"base"}){
                Shader.SetGlobalFloat("_VT_PorchDisableSpecular",which=="new"?0:1);
                Shader.SetGlobalFloat("_VT_PorchDisableDiffuse",which=="zero"?1:0);
                foreach(var pair in targets)pair.Key.sharedMaterials=pair.Value.Select(m=>live.ContainsKey(m)?(which=="mask"?mark:live[m]):m).ToArray();
                Capture(cam,which+"_"+name,lens,false);if(vertical)Capture(cam,which+"_"+name,lens,true);
            }
        }
    }
}
