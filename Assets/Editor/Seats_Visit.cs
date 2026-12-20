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
public static class SeatVisit {
    const string Key="plinth-capture";
    static string Tag=>SessionState.GetString(Key,"");static IEnumerator run;static int frame;static double deadline;
    static SeatVisit(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old(){Start("v10",SeatEditor.Base);}public static void New(){Start("v11",SeatEditor.Main);}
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
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(SeatEditor.Root,"Views/"+file+(portrait?"_port":"")+".png"),tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);
    }
    static IEnumerator Survey(UXApp app){
        for(int i=0;i<15;i++)yield return null;
        var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;var cam=new GameObject("Eye at stone seats").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        var mgr=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();mgr.eye=cam.transform;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
        var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        var marks=new[]{Color.magenta,Color.cyan}.Select(cl=>{var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.color=cl;return m;}).ToArray();
        var mr=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&(m.name=="Front_Ashlar"||m.name.StartsWith("R24 Stone neck "))).ToArray();
        if(mr.Length!=3)throw new Exception("stone filters "+mr.Length);
        foreach(var (key,eye,aim,lens) in new (string,Vector3,Vector3,float)[]{
           ("stair",new(0,3.65f,9.4f),new(0,5.0f,20),27),("yard",new(0,1.65f,-40),new(0,14.2f,30),29),
           ("cross",new(-.65f,5.28f,16.6f),new(-3.5f,4.08f,18.2f),31),("west",new(-3.0f,5.28f,16.65f),new(-3.5f,4.02f,18.2f),36),
           ("east",new(3.0f,5.28f,16.65f),new(3.5f,4.02f,18.2f),36),("behind",new(3.6f,5.28f,19.75f),new(3.5f,4.05f,18.2f),31)}){
            cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);for(int j=0;j<5;j++)yield return null;
            while(mgr.Busy || (mgr.Distance(eye)<17&&!mgr.Detailed) || (mgr.Distance(eye)>30&&mgr.Detailed))yield return null;
            Capture(cam,Tag+"-"+key,lens,false);if(key=="cross"||key=="west"||key=="east")Capture(cam,Tag+"-"+key,lens,true);
            if(key=="yard"||key=="stair")continue;
            var save=mr.Select(m=>m.sharedMaterials).ToArray();foreach(var m in mr)m.sharedMaterial=marks[m.name=="Front_Ashlar"?1:0];
            Capture(cam,Tag+"-"+key+"-layers",lens,false);for(int j=0;j<mr.Length;j++)mr[j].sharedMaterials=save[j];
        }
    }
}
