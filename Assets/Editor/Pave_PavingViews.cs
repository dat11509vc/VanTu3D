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
public static class PavingViews {
    const string Key="paving-views";
    static string Tag=>SessionState.GetString(Key,"");static IEnumerator run;static int frame;static double deadline;
    static PavingViews(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old(){Start("base",PavingEditor.Base);}public static void New(){Start("new",PavingEditor.Main);}
    
    public static void Mixed(){Start("mixed",PavingEditor.Main);} public static void Screen(){Start("screen",PavingEditor.Main);} public static void Final(){Start("final",PavingEditor.Main);} public static void FlightsOld(){Start("flights-base",PavingEditor.Base);} public static void FlightsNew(){Start("flights-v9",PavingEditor.Main);}
    static void Tick(){
        if(!Application.isPlaying||Tag==""||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(run==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;run=Survey(app);deadline=EditorApplication.timeSinceStartup+150;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Capture timed out");if(!run.MoveNext())End(0);
        }catch(Exception ex){Debug.LogException(ex);End(6);}
    }
    static void End(int result){Shader.SetGlobalFloat("_VT_PorchDisableDiffuse",0);Shader.SetGlobalFloat("_VT_PorchDisableSpecular",0);SessionState.EraseString(Key);EditorApplication.Exit(result);}
    static void Capture(Camera c,string file,float lens,bool portrait){
        int scale=(Tag=="screen"||Tag=="mixed")?2:1;int w=scale*(portrait?540:960),h=scale*(portrait?960:540);c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/lens/(portrait?1:c.aspect))*Mathf.Rad2Deg;
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);var prev=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(PavingEditor.Root,"Views/"+file+(portrait?"_port":"")+".png"),tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);
    }
    static IEnumerator Survey(UXApp app){
        for(int i=0;i<10;i++)yield return null;app.enabled=false;QualitySettings.renderPipeline=app.proofPipeline;var cam=new GameObject("Fixed observer").AddComponent<Camera>();cam.CopyFrom(app.view);SkyEditor.Attach(cam,app.view);cam.enabled=false;
        var shadow=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();if(shadow)shadow.eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
        var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;
        Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);

        foreach(var m in app.actor.GetComponentsInChildren<Renderer>())m.enabled=false;
        foreach(var (name,eye,at,lens) in new (string,Vector3,Vector3,float)[]{
            ("gate",new(.4f,1.65f,-119),new(0,7,-27),29),("yard",new(0,1.65f,-40),new(0,14.1f,30),29),("oblique",new(18,1.65f,-28),new(0,8,18),27),
            ("junction",new(7.3f,1.65f,-20.7f),new(4.7f,.1f,-14),28),("toe",new(1.8f,1.65f,-5.7f),new(.4f,.95f,3.6f),26),("first",new(3.1f,1.65f,-4.5f),new(0,4.7f,16),25),("return",new(2.3f,5.25f,16.9f),new(0,.6f,-34),26),
            ("side",new(-49,1.65f,-53),new(-48,0,-49),29)}){
            if((Tag=="screen"||Tag=="mixed") && name!="junction" && name!="toe" && name!="yard")continue;
            cam.transform.position=eye;cam.transform.LookAt(at);courses.Inspect(eye);for(int i=0;i<10;i++)yield return null;
            if(stone.Distance(eye)<17)while(!stone.Detailed)yield return null;
            if(Tag.StartsWith("flights")){
                var stair=GameObject.Find("R28 A | dressed stone").GetComponent<MeshRenderer>();var prior=stair.sharedMaterials;
                var diagnostic=new Material(Shader.Find("Hidden/VTQA/Court flights"));stair.sharedMaterials=prior.Select(m=>diagnostic).ToArray();
                Capture(cam,Tag+"_"+name,lens,false);stair.sharedMaterials=prior;UnityEngine.Object.Destroy(diagnostic);continue;
            }
            if(Tag=="mixed"){
                var floor0=GameObject.Find("Walks__Paving").GetComponent<MeshRenderer>();var saved=floor0.sharedMaterials;var combo=new Material(saved[1]);combo.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(PavingEditor.Dir+"SlabNormals1024.png"));floor0.sharedMaterials=new[]{saved[0],combo};
                Capture(cam,"mixed_"+name,lens,false);Capture(cam,"mixed_"+name,lens,true);floor0.sharedMaterials=saved;UnityEngine.Object.Destroy(combo);continue;
            }
            Capture(cam,Tag+"_"+name,lens,false);Capture(cam,Tag+"_"+name,lens,true);
            if(Tag!="new" && Tag!="screen")continue;
            var floor=GameObject.Find("Walks__Paving").GetComponent<MeshRenderer>();var original=floor.sharedMaterials;
            var candidate=AssetDatabase.LoadAssetAtPath<Material>(PavingEditor.Dir+"Worked court 1024.mat");var alternate=(Material[])original.Clone();alternate[1]=candidate;floor.sharedMaterials=alternate;
            Capture(cam,(Tag=="screen"?"smallHD_":"small_")+name,lens,false);Capture(cam,(Tag=="screen"?"smallHD_":"small_")+name,lens,true);
            var pink=new Material(Shader.Find("Universal Render Pipeline/Unlit"));pink.color=Color.magenta;alternate[1]=pink;floor.sharedMaterials=alternate;Capture(cam,(Tag=="screen"?"maskHD_":"mask_")+name,lens,false);Capture(cam,(Tag=="screen"?"maskHD_":"mask_")+name,lens,true);floor.sharedMaterials=original;UnityEngine.Object.Destroy(pink);
        }
    }
}


