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
public static class SkyViews {
    const string Key="day-views";
    static string Tag=>SessionState.GetString(Key,"");static IEnumerator run;static int frame;static double deadline;
    static SkyViews(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old(){Start("base",SkyEditor.Base);}public static void New(){Start("new",SkyEditor.Main);}
    public static void Receivers(){Start("receivers",SkyEditor.Main);}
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
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(SkyEditor.Root,"Views/"+file+(portrait?"_port":"")+".png"),tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);
    }
    static IEnumerator Survey(UXApp app){
        for(int i=0;i<10;i++)yield return null;app.enabled=false;QualitySettings.renderPipeline=app.proofPipeline;var cam=new GameObject("Fixed observer").AddComponent<Camera>();cam.CopyFrom(app.view);SkyEditor.Attach(cam,app.view);cam.enabled=false;
        var shadow=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();if(shadow)shadow.eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
        var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;
        Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
        foreach(var (name,eye,at,lens,vertical) in new (string,Vector3,Vector3,float,bool)[]{
           ("front",new(0,1.65f,-40),new(0,14.1f,30),29,true),
           ("arrival",new(0,1.65f,-110),new(0,15,30),31,false),
           ("porch",new(2.5f,5.28f,17.9f),new(-7,7.8f,-52),26,true),
           ("east",new(42,1.65f,22),new(0,13.6f,38),24,false),
           ("west",new(-44,1.65f,34),new(-3,13.2f,36),23,false),
           ("rear",new(4.2f,1.65f,83),new(1,14,41),24,true),
           ("pond",new(-77.2f,1.65f,-80),new(-16,7,0),30,true),
           ("water",new(-42.9f,1.65f,-85.5f),new(-51,.62f,-81),28,false),
           ("joinery",new(-9.2f,5.25f,19.5f),new(2,7.45f,23.3f),30,false),
           ("sun",new(-77,1.65f,-80),new(-82.12f,9.403f,-86.084f),27,false)}){
            if(Tag=="receivers"&&name!="water"&&name!="joinery"&&name!="pond")continue;
            cam.transform.position=eye;cam.transform.LookAt(at);courses.Inspect(eye);
            for(int i=0;i<10;i++)yield return null;
            if(stone.Distance(eye)<17)while(!stone.Detailed)yield return null;
            if(name=="water"||name=="pond"){while(!pond.Bound)yield return null;pond.Evaluate(eye);}
            if(Tag=="receivers"){
                // Same rendered frame with only the surface reflection source exchanged.
                var targets=name=="joinery"?System.Linq.Enumerable.ToArray(UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&m.sharedMaterials.Any(v=>v&&v.shader.name=="VanTu/MP1/Timber in reflected daylight"))):new[]{GameObject.Find("Pond__Water").GetComponent<MeshRenderer>()};
                var originals=targets.ToDictionary(m=>m,m=>m.sharedMaterials);
                Capture(cam,"lit_"+name,lens,false);
                foreach(var item in originals)item.Key.sharedMaterials=item.Value.Select(m=>name!="joinery"?AssetDatabase.LoadAssetAtPath<Material>("Assets/LotusPond/Quiet water.mat"):m.shader.name=="VanTu/MP1/Timber in reflected daylight"?AssetDatabase.LoadAssetAtPath<Material>("Assets/PorchLight/"+m.name+".mat"):m).ToArray();
                Capture(cam,"oldreflection_"+name,lens,false);var pink=new Material(Shader.Find("Universal Render Pipeline/Unlit"));pink.color=Color.magenta;foreach(var item in originals)item.Key.sharedMaterials=item.Value.Select(m=>pink).ToArray();Capture(cam,"reflectmask_"+name,lens,false);
                foreach(var item in originals)item.Key.sharedMaterials=item.Value;UnityEngine.Object.Destroy(pink);continue;
            }
            Capture(cam,Tag+"_"+name,lens,false);if(vertical)Capture(cam,Tag+"_"+name,lens,true);
            if(Tag=="new"&&name!="sun"){
                cam.clearFlags=CameraClearFlags.SolidColor;
                Capture(cam,"noSky_"+name,lens,false);cam.clearFlags=CameraClearFlags.Skybox;
            }
        }
    }
}
