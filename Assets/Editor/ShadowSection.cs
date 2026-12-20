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

[InitializeOnLoad] public static class ShadowSection {
 const string Key="north.shadow.section";static IEnumerator task;static int frame;static double deadline;
 static ShadowSection(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(NorthCornersEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(Environment.GetEnvironmentVariable("VT_PORCH_READ"),sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("VT_PORCH_READ"),"../../../.utmp/NorthCourt-film"));



 static IEnumerator Survey(UXApp app){
  for(int i=0;i<20;i++)yield return null;
  var pipe=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
  if(EditorUtility.IsPersistent(pipe))throw new Exception("expected cloned runtime pipeline");
  var driver=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();driver.enabled=false;
  var sun=RenderSettings.sun;var oldShadows=sun.shadows;
  app.enabled=false;QualitySettings.renderPipeline=pipe;foreach(var mr in app.actor.GetComponentsInChildren<Renderer>())mr.enabled=false;
  var cam=new GameObject("Shadow eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;
  var info=new List<string>{"shot,mode,range_m,split_m,resolution,cascades,shadows"};
  var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.SetColor("_BaseColor",Color.magenta);
  var wall=GameObject.Find(NorthCornersEditor.Module).GetComponentsInChildren<MeshRenderer>().Where(x=>x.name!="Verge").ToList();
  var saved=wall.ToDictionary(x=>x,x=>x.sharedMaterials);
  foreach(var (id,eye,look) in new (string,Vector3,Vector3)[]{("joint",S(88.65f,237.6f,1.65f),S(89.72f,239.69f,1.53f)),("service",S(81,228),S(89.7f,239.69f,1.55f)),("porch",S(-9.4f,168.4f,5.265f),S(0,172.4f,9)),("beam",S(0,165.5f,5.265f),S(0,171,13.2f)),("mid",S(23,140),S(0,178,12)),("court",S(0,107),S(0,178,13.2f))}){
   cam.transform.position=eye;cam.transform.LookAt(look);ArrivalShadow.Apply(pipe,eye.z);course.Inspect(eye);
   for(int i=0;i<24;i++)yield return null;
   foreach(string mode in new[]{"stock","near","reference","no-shadow","band"}){
    pipe.mainLightShadowmapResolution=mode=="reference"?4096:2048;pipe.cascade2Split=(mode=="near"?10f:22.5f)/pipe.shadowDistance;
    sun.shadows=mode=="no-shadow"?LightShadows.None:oldShadows;
    if(mode=="band"){if(id!="joint"&&id!="service")continue;foreach(var pair in saved){var mats=(Material[])pair.Value.Clone();mats[0]=mark;pair.Key.sharedMaterials=mats;}}
    for(int i=0;i<5;i++)yield return null;
    Photo(cam,"shadow-"+mode+"-"+id,false);
    info.Add(FormattableString.Invariant($"{id},{mode},{pipe.shadowDistance:F3},{pipe.cascade2Split*pipe.shadowDistance:F2},{pipe.mainLightShadowmapResolution},{pipe.shadowCascadeCount},{sun.shadows}"));
    if(mode=="band")foreach(var pair in saved)pair.Key.sharedMaterials=pair.Value;
   }
  }
  File.WriteAllLines(Dest("Reports","shadows.csv"),info);
 }
}
