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

[InitializeOnLoad] public static class SouthWingsLod{
    const string Key="south-wings-Lod-v27";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static SouthWingsLod(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Walls()=>Begin("SC1",SouthWingsEditor.Main);
    public static void Base()=>Begin("v26",DepartureEditor.Main);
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
    static void Photo(Camera cam,string station,bool portrait){
        int w=portrait?540:960,h=portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
        cam.targetTexture=target;cam.aspect=(float)w/h;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("VT_SOUTH_WINGS"),"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
     for(int j=0;j<18;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
     var actor=app.actor;var avatar=actor.GetComponentsInChildren<Renderer>().Where(rr=>rr.enabled).ToArray();foreach(var ren in avatar)ren.enabled=false;
     var cam=new GameObject("Timber frame eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
     UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
     var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
     var group=GameObject.Find("SC1 | garden walls only");
     var lods=group.GetComponentsInChildren<LODGroup>();var lines=new List<string>{"station,distance_to_west,west_near_tris,west_far_tris"};var west=lods.Single(l=>l.name.Contains("West"));
     foreach(var (station,px,py,eye,tx,ty,tz) in new[]{("screen",-16.6f,17.2f,1.65f,-16.6f,20f,1.48f),("inner",-16f,42f,1.65f,-16.6f,20f,1.48f),("cross",-63f,80f,1.65f,-16.6f,20f,1.5f),("hall",0f,168.2f,5.28f,0f,20f,3.2f)}){
      cam.transform.position=Site(px,py,eye);cam.transform.LookAt(Site(tx,ty,tz));course.Inspect(cam.transform.position);
      cam.fieldOfView=2*Mathf.Atan(18f/32/(16f/9))*Mathf.Rad2Deg;
      foreach(int level in new[]{-1,0,1}){foreach(var lod in lods)lod.ForceLOD(level);for(int n=0;n<6;n++)yield return null;Photo(cam,"lod-"+station+"-"+(level<0?"auto":level==0?"near":"far"),false);}
      var l=west.GetLODs();lines.Add(FormattableString.Invariant($"{station},{Vector3.Distance(cam.transform.position,west.transform.TransformPoint(west.localReferencePoint)):F2},{l[0].renderers[0].GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3},{l[1].renderers[0].GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3}"));
     }foreach(var lod in lods)lod.ForceLOD(-1);
     File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("VT_SOUTH_WINGS"),"Reports/lod.csv"),lines);
    }
}
