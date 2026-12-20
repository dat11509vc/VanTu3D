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
[InitializeOnLoad] public static class EastLightVisit {
    const string Key="east-incident-hdr";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static EastLightVisit(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorBuildSettings.scenes=new[]{scene,tag=="v13"?EastLightEditor.East:EastLightEditor.OriginalEast,EastLightEditor.Pond}.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old()=>Start("v12",EastLightEditor.Base);public static void New()=>Start("v13",EastLightEditor.Main);
    public static void Probes()=>Start("probes",EastLightEditor.Base);
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+300;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Photo(Camera c,string station,bool portrait){
        int w=portrait?540:960,h=portrait?960:540;var target=c.targetTexture;float oldFov=c.fieldOfView;float oldAspect=c.aspect;
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/29f/(portrait?1:c.aspect))*Mathf.Rad2Deg;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
        var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(EastLightEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=old;c.targetTexture=target;c.fieldOfView=oldFov;c.aspect=oldAspect;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);
    }
    static IEnumerator Go(UXApp app){
        for(int i=0;i<12;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;
        var c=new GameObject("East hall survey eye").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=c.transform;c.transform.position=new(55,2,-33);vis.Inspect(c.transform.position);while(!stream.Bound)yield return null;stream.display.ForceLOD(0);
        var detail=UnityEngine.SceneManagement.SceneManager.GetSceneByName(EastHallStream.DetailScene);if(detail.path!=(Tag=="v13"?EastLightEditor.East:EastLightEditor.OriginalEast))throw new Exception(detail.path);var root=detail.GetRootGameObjects().Single();var all=root.GetComponentsInChildren<MeshRenderer>(true).Concat(stream.proxy.Cast<MeshRenderer>()).Where(o=>o.name.EndsWith("__Wood")).ToArray();if(all.Length!=4)throw new Exception("wood "+all.Length);
        if(Tag=="probes"){
            c.allowHDR=true;c.fieldOfView=90;c.aspect=1;c.nearClipPlane=.035f;c.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            var rt=new RenderTexture(64,64,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);rt.Create();var tex=new Texture2D(64,64,TextureFormat.RGBAHalf,false,true);
            var rows=new List<string>{"id,x,y,z,face,rx,ry,rz,ux,uy,uz,fx,fy,fz"};var pts=new List<Vector3>();
            foreach(float z in new[]{-33.85f,-30.85f,-27.85f})foreach(float h in new[]{1.5f,2.94f,4.38f})foreach(float x in new[]{45,50,55,60,65})pts.Add(new(x,h,z));
            pts.Add(new(52.3f,2.25f,-29.45f));pts.Add(new(58.6f,3.67f,-32.2f));pts.Add(new(47.2f,2.65f,-28.15f));pts.Add(new(55,2.94f,-42));
            using(var file=File.Create(Path.Combine(EastLightEditor.Root,"Models/incident.half"))){
                for(int i=0;i<pts.Count;i++){var p=pts[i];c.transform.position=p;yield return null;int face=0;
                    foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
                        c.transform.rotation=Quaternion.LookRotation(d,Mathf.Abs(d.y)>.9f?Vector3.forward:Vector3.up);
                        var u=c.transform.up;var h=c.transform.right;rows.Add(FormattableString.Invariant($"{i},{p.x},{p.y},{p.z},{face++},{h.x},{h.y},{h.z},{u.x},{u.y},{u.z},{d.x},{d.y},{d.z}"));
                        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
                        var prev=RenderTexture.active;RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,64,64),0,0);tex.Apply();RenderTexture.active=prev;var bytes=tex.GetRawTextureData();file.Write(bytes,0,bytes.Length);
                    }
                }
            }c.targetTexture=null;rt.Release();File.WriteAllLines(Path.Combine(EastLightEditor.Root,"Reports/probes.csv"),rows);yield break;
        }
        var orig=all.Select(m=>m.sharedMaterials).ToArray();var flat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));flat.color=Color.magenta;
        var alu=orig.Select(set=>set.Select(m=>{var a=new Material(flat);a.color=m.GetColor("_BaseColor");a.SetTexture("_BaseMap",m.GetTexture("_BaseMap"));return a;}).ToArray()).ToArray();var context=new Material(flat);context.color=Color.cyan;
        foreach(var (name,eye,aim,lod,both) in new (string,Vector3,Vector3,int,bool)[]{
            ("entrance",new(53,1.65f,-36),new(54,6,-22),0,true),("walk",new(55,1.65f,-46),new(55,4.3f,-25),0,true),("screen",new(55.25f,2.55f,-30.70f),new(55.0f,2.84f,-27.5f),0,true),
            ("oblique",new(47.2f,1.65f,-35),new(54,3.25f,-27.75f),0,false),("back",new(69,1.65f,-10),new(55,3.5f,-24),0,false),
            ("far",new(29,1.65f,-51),new(55,4,-24),1,true),("switch-far",new(54,1.65f,-43),new(55,4,-25),1,false),("switch-near",new(54,1.65f,-43),new(55,4,-25),0,false)}){
            stream.display.ForceLOD(lod);c.transform.position=eye;c.transform.LookAt(aim);vis.Inspect(eye);for(int j=0;j<6;j++)yield return null;
            Photo(c,name,false);if(both)Photo(c,name,true);
            for(int j=0;j<all.Length;j++)all[j].sharedMaterials=orig[j].Select(_=>flat).ToArray();Photo(c,name+"-wood",false);
            if(Tag=="v13"){for(int j=0;j<all.Length;j++)all[j].sharedMaterials=orig[j].Select((_,i)=>i==1?flat:context).ToArray();Photo(c,name+"-members",false);}
            for(int j=0;j<all.Length;j++)all[j].sharedMaterials=alu[j];Photo(c,name+"-albedo",false);
            for(int j=0;j<all.Length;j++)all[j].sharedMaterials=orig[j];
            if(Tag=="v13"&&(name=="entrance"||name=="screen")){
                Shader.SetGlobalFloat("_VT_EastNoDiffuse",1);Photo(c,name+"-spec-only",false);Shader.SetGlobalFloat("_VT_EastNoDiffuse",0);
                Shader.SetGlobalFloat("_VT_EastNoSpec",1);Photo(c,name+"-diffuse-only",false);Shader.SetGlobalFloat("_VT_EastNoSpec",0);
            }
        }
    }
}

