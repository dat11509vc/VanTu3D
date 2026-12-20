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
public static class StoneViews {
    const string Key="stone-views";
    static string Tag=>SessionState.GetString(Key,"");static IEnumerator run;static int frame;static double deadline;
    static StoneViews(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old(){Start("base",StoneEditor.Base);}public static void New(){Start("new",StoneEditor.Main);}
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
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(StoneEditor.Root,"Views/"+file+(portrait?"_port":"")+".png"),tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);
    }
    static IEnumerator Survey(UXApp app){
        for(int i=0;i<10;i++)yield return null;app.enabled=false;var cam=new GameObject("Fixed observer").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;
        var shadow=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();if(shadow)shadow.eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        var targets=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&m.sharedMaterials.Any(v=>v&&AssetDatabase.GetAssetPath(v).StartsWith(StoneEditor.Dir))).ToDictionary(m=>m,m=>m.sharedMaterials);
        var stream=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();if(stream)stream.eye=cam.transform;
        var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.color=Color.magenta;
        foreach(var (name,eye,at,lens,vertical) in new (string,Vector3,Vector3,float,bool)[]{
           ("yard",new(0,1.65f,-40),new(0,14.1f,30),29,true),
           ("stair",new(-4.6f,1.65f,-3.8f),new(1,2.64f,11.6f),32,true),
           ("rise",new(-1.3f,2.85f,6.3f),new(1.4f,2.42f,10.9f),30,true),
           ("down",new(1.8f,5.25f,16.9f),new(-1.4f,1.82f,10.25f),27,true),
           ("landing",new(4.2f,4.05f,12.33f),new(3.1f,2.4f,10.4f),25,false),
           ("porch",new(-11.6f,5.28f,19.65f),new(-5.2f,3.76f,22.1f),29,true),
           ("blocks",new(32,1.65f,20.5f),new(28,1.53f,25.10f),29,true),
           ("west",new(-32,1.65f,35),new(-27.8f,1.78f,27),28,false),
           ("rear",new(17,1.65f,58),new(11,3.10f,51.9f),26,false),
           ("pond",new(-43,1.65f,-86),new(-54,.57f,-81),27,false)}){
            cam.transform.position=eye;cam.transform.LookAt(at);courses.Inspect(eye);for(int i=0;i<4;i++)yield return null;
            if(stream){
                bool close=stream.Distance(eye)<17;bool far=stream.Distance(eye)>30;
                while(stream.Busy||(close&&!stream.Detailed)||(far&&stream.Detailed))yield return null;
                targets=stream.surfaces.ToDictionary(s=>s.target,s=>s.target.sharedMaterials);
            }
            if(name=="pond"){
                var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;while(!pond.Bound)yield return null;pond.Evaluate(eye);Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
            }
            Capture(cam,Tag+"_"+name,lens,false);if(vertical)Capture(cam,Tag+"_"+name,lens,true);
            if(Tag=="new"){
                foreach(var m in targets)m.Key.sharedMaterials=m.Value.Select(_=>mark).ToArray();
                Capture(cam,"mask_"+name,lens,false);foreach(var m in targets)m.Key.sharedMaterials=m.Value;
            }
        }
    }
}
