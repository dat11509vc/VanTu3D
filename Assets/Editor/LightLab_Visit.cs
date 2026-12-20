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
using UnityEngine.UI;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static partial class HallLightVisit {
    const string Key="light-trial-sample";static IEnumerator job;static double until;static int frame;
    static List<string> events=new();static UXApp app;static HallLightSwitch lab;
    static HallLightVisit(){EditorApplication.update+=Tick;}
    public static void Play(){EditorSceneManager.OpenScene(HallLight.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
    static void End(int code){SessionState.EraseBool(Key);bool film=SessionState.GetBool("hall-light-film",false);SessionState.EraseBool("hall-light-film");File.WriteAllLines(Path.Combine(HallLight.Root,film?"Reports/film.txt":"Reports/visit.txt"),events);EditorApplication.Exit(code);}
    public static void Trail(){SessionState.SetBool("hall-light-film",true);Play();}
    static void Tick(){
        if(!Application.isPlaying||!SessionState.GetBool(Key,false)||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;lab=UnityEngine.Object.FindAnyObjectByType<HallLightSwitch>();job=SessionState.GetBool("hall-light-film",false)?Film():Go();until=EditorApplication.timeSinceStartup+170;}
        if(EditorApplication.timeSinceStartup>until)throw new Exception("timed out");if(!job.MoveNext())End(0);}catch(Exception e){events.Add(e.ToString());End(4);}
    }
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);events.Add(text);}
    static void Shot(Camera c,int w,int h,string key){
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;c.aspect=(float)w/h;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();
        File.WriteAllBytes(Path.Combine(HallLight.Root,"Views",key+".png"),im.EncodeToPNG());RenderTexture.active=prev;c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(rt);
    }
    static IEnumerator Go(){
        for(int i=0;i<12;i++)yield return null;
        Check(Mathf.Abs(app.actor.transform.position.z-23.5f)<.08f && lab.mode==0,"native spawn and default A");
        Check(!ShaderUtil.ShaderHasError(lab.measured.shader),"receiver shader compiled");
        var button=app.Hud.Root.GetComponentsInChildren<Button>(true).Single(o=>o.name=="Lighting comparison");
        for(int i=0;i<3;i++){button.onClick.Invoke();Check(lab.mode==(i+1)%3 && lab.sideLight.enabled==(lab.mode==2),"button selects state "+lab.mode);}
        app.OpenSettings();yield return null;yield return null;Check(!button.gameObject.activeSelf,"settings hides study control");app.CloseSettings();yield return null;yield return null;Canvas.ForceUpdateCanvases();
        Check(app.Hud.HitTest(RectTransformUtility.WorldToScreenPoint(app.view,button.transform.TransformPoint(button.GetComponent<RectTransform>().rect.center))),"study button claims touch");
        var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;Check(((UniversalRenderPipelineAsset)live).supportsAdditionalLightShadows,"live player shadow pipeline");
        var c=new GameObject("Threshold daylight observer").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;
        var shadow=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();shadow.eye=c;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;
        var avatar=app.actor.GetComponentsInChildren<Renderer>();var tag=new Material(Shader.Find("Hidden/VTLab/Normal zones"));var parity=new Material(lab.measured);parity.SetFloat("_UseField",0);
        var rows=new List<string>{"shot,x,height,site_y,fov,width,height_px"};
        foreach(var (station,x,z,ground,portrait,native) in new (string,float,float,float,bool,bool)[]{
            ("threshold-L",0,23.5f,3.63f,false,true),("threshold-P",0,23.5f,3.63f,true,true),("eye",0,23.5f,3.63f,false,false),("east",1.25f,23.5f,3.63f,false,false),
            ("flutes",2.7f,32.8f,3.6f,false,false),("wide",2.5f,23.5f,3.63f,false,false),("foot",0,-5.7f,0,false,false),("yard",0,-40,0,false,false)}){
            var cc=app.actor;cc.enabled=false;cc.transform.position=new(x,ground+.065f,z);cc.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();for(int j=0;j<25;j++)app.Motor.Tick(1f/60);
            int w=portrait?540:960,h=portrait?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=0;app.Follow.Pitch=13;
            for(int j=0;j<150;j++)app.Follow.Tick(1f/60,portrait,false,Vector3.zero);
            if(native){c.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);c.fieldOfView=app.view.fieldOfView;}
            else{c.transform.position=new(x,ground+1.65f,z);c.transform.LookAt(new Vector3(0,6,38));c.fieldOfView=portrait?58:55;}
            foreach(var g in avatar)g.enabled=native;courses.Inspect(c.transform.position);for(int j=0;j<6;j++)yield return null;
            var eye=c.transform.position;rows.Add(FormattableString.Invariant($"{station},{eye.x},{eye.y},{eye.z+148},{c.fieldOfView},{w},{h}"));
            for(int i=0;i<3;i++){lab.Select(i);yield return null;Shot(c,w,h,station+"-"+("ABC"[i]));}
            if(station=="yard"){
                lab.Select(1);lab.measured.SetFloat("_MaskKnownRoof",0);Shot(c,w,h,"yard-B-no-roof-mask");lab.measured.SetFloat("_MaskKnownRoof",1);
                var current=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                float distance=current.shadowDistance, split=current.cascade2Split;current.shadowDistance=210;current.cascade2Split=22.5f/210;
                lab.Select(0);Shot(c,w,h,"yard-A-extended-shadow");current.shadowDistance=distance;current.cascade2Split=split;
            }
            if(station=="flutes"){lab.sideLight.shadows=LightShadows.None;Shot(c,w,h,"flutes-no-shadow");lab.sideLight.shadows=LightShadows.Hard;}
            lab.Select(1);foreach(var g in lab.gauge)g.sharedMaterial=parity;Shot(c,w,h,station+"-parity");
            lab.gauge[0].sharedMaterial=tag;lab.gauge[1].enabled=false;Shot(c,w,h,station+"-mask");lab.gauge[0].enabled=false;Shot(c,w,h,station+"-empty");foreach(var g in lab.gauge)g.enabled=true;
        }
        File.WriteAllLines(Path.Combine(HallLight.Root,"Reports/cameras.csv"),rows);
        foreach(var g in avatar)g.enabled=true;lab.Select(2);
        var actor=app.actor;actor.enabled=false;actor.transform.position=new(0,3.69f,23.5f);actor.enabled=true;app.Motor.HardStop();Physics.SyncTransforms();
        app.Motor.SetIntent(Vector2.up,0);for(int j=0;j<520;j++)app.Motor.Tick(1f/60);app.Motor.HardStop();
        Check(actor.transform.position.z>36&&actor.transform.position.z<38 && actor.transform.position.y>3.5f,"from door, reached clay stand "+actor.transform.position.ToString("F3"));
        foreach(var dest in new[]{new Vector2(2.2f,36.4f),new(2.2f,39.5f),new(-2.2f,39.5f),new(-2.2f,36.4f),new(0,34),new(0,23.5f)}){
            for(int j=0;j<800;j++){
                var p=actor.transform.position;var diff=dest-new Vector2(p.x,p.z);if(diff.magnitude<.12f)break;
                app.Motor.SetIntent(diff.normalized,0);app.Motor.Tick(1f/60);if(j==799)throw new Exception("stalled at "+p+" to "+dest);
            }app.Motor.HardStop();events.Add("walk "+actor.transform.position.ToString("F3"));
        }
    }
}





