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

[InitializeOnLoad] public static class FlankLodProbe{
    const string Key="v32-foot-lod-probe";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static FlankLodProbe(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    
    public static void Candidate()=>Begin("v32",FlankingPostsEditor.Main);
    public static void Base()=>Begin("v31",HallAislesEditor.Main);
    static void Finish(int code){
        SessionState.EraseString(Key);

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

    static IEnumerator Walk(UXApp app){
     for(int j=0;j<16;j++)yield return null;
     var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     var lod=GameObject.Find("SP1 | six flanking posts").GetComponent<LODGroup>();var levels=lod.GetLODs();
     var near=levels[0].renderers.Single();var far=levels[1].renderers.Single();near.gameObject.layer=far.gameObject.layer=31;
     var shader=Shader.Find("Universal Render Pipeline/Unlit");var a=new Material(shader);var b=new Material(shader);
     a.SetColor("_BaseColor",Color.red);b.SetColor("_BaseColor",Color.green);near.sharedMaterial=a;far.sharedMaterial=b;
     var cam=new GameObject("Foot LOD witness").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.cullingMask=1<<31;cam.allowMSAA=false;cam.farClipPlane=600;
     var rows=new List<string>{"format,distance_from_anchor,nominal_eye_spacing,red_pixels_near,green_pixels_far"};
     foreach(bool port in new[]{false,true})foreach(float d in new[]{3f,14f,45f,85f,150f,280f}){
      int w=port?540:960,h=port?960:540;var aim=Site(10.5f,185.6f,3.77f);
      cam.transform.position=aim+new Vector3(d*.45f,1.48f,-d*.893029f);cam.transform.LookAt(aim);cam.aspect=(float)w/h;cam.fieldOfView=port?58:55;
      var rt=RenderTexture.GetTemporary(w,h,24);cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};for(int j=0;j<5;j++){yield return null;RenderPipeline.SubmitRenderRequest(cam,req);}
      var prior=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new(0,0,w,h),0,0);im.Apply();var pix=im.GetPixels32();int red=pix.Count(c=>c.r>100&&c.r>c.g*2),green=pix.Count(c=>c.g>100&&c.g>c.r*2);
      RenderTexture.active=prior;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(im);
      rows.Add(FormattableString.Invariant($"{(port?"P":"L")},{Vector3.Distance(cam.transform.position,lod.transform.TransformPoint(lod.localReferencePoint)):F3},{d},{red},{green}"));
     }
     File.WriteAllLines(Path.Combine(FlankingPostsEditor.Root,"Reports/lod-probe.csv"),rows);
    }
}
