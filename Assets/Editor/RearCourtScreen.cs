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

[InitializeOnLoad] public static class RearCourtScreen {
 const string Key="rear.court.screen";static IEnumerator task;static int frame;static double deadline;
 static RearCourtScreen(){EditorApplication.update+=Tick;}
 public static void Study(){
  string scratch="Assets/NorthCourtLab/RearCourtReview.unity";Directory.CreateDirectory("Assets/NorthCourtLab");
  var sc=EditorSceneManager.OpenScene(NorthCourtEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,scratch,true))throw new Exception("scratch scene");
  sc=EditorSceneManager.OpenScene(scratch);var source=EditorSceneManager.OpenScene(RearGardenEditor.Main,OpenSceneMode.Additive);
  var garden=source.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="HC1 | planted court");
  garden.SetParent(null,true);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(garden.gameObject,sc);EditorSceneManager.CloseScene(source,true);
  EditorSceneManager.SaveScene(sc);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(Environment.GetEnvironmentVariable("VT_REAR_COURT"),sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("VT_REAR_COURT"),"../../../.utmp/NorthCourt-film"));

 static IEnumerator Survey(UXApp app){
  for(int i=0;i<18;i++)yield return null;
  var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var mr in app.actor.GetComponentsInChildren<Renderer>())mr.enabled=false;
  var cam=new GameObject("Rear garden eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  var nt=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();nt.visitor=cam.transform;
  UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>().eye=cam.transform;
  UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;
  var garden=GameObject.Find("HC1 | planted court");
  var trees=garden.GetComponentsInChildren<LODGroup>(true).Select(o=>o.gameObject).ToArray();
  if(trees.Length!=2)throw new Exception("tree sets "+trees.Length);
  var csv=new List<string>{"station,state,camera_x,site_y,clear_NT1,total,NT1close"};
  foreach(var (name,eye,aim) in new (string,Vector3,Vector3)[]{
   ("west",S(-31,209),S(0,224,3.9f)),("east",S(30,210),S(-3,213,2.4f)),("nt1",S(0,225.36f,2.138f),S(0,194,7)),
   ("to-house",S(-2.6f,204.5f),S(0,228,4.7f)),("east-rail",S(12,198.9f,5.265f),S(4,219,3.2f)),("rear-rail",S(-12,198.9f,5.265f),S(-4,219,3.2f)),("to-nw",S(8,212),S(-59,198,3)),("seat",S(13,210.8f),S(9.5f,207,.8f))}){
   cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);for(int i=0;i<40;i++)yield return null;
   foreach(string state in new[]{"v40","stone","HC1"}){
    garden.SetActive(state!="v40");foreach(var t in trees)t.SetActive(state=="HC1");Physics.SyncTransforms();for(int i=0;i<8;i++)yield return null;
    Photo(cam,state+"-"+name,false);Photo(cam,state+"-"+name,true);
    if(name.Contains("rail")||name=="to-house"||name=="east"||name=="west"){
     var house=GameObject.Find("NT1 | close exterior");if(!house)throw new Exception("missing NT1 close mesh");
     var renderers=house.GetComponentsInChildren<MeshRenderer>().Where(rr=>rr.enabled && !rr.name.StartsWith("Rear__")).ToArray();
     var saved=renderers.Select(rr=>rr.sharedMaterials).ToArray();var mask=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mask.SetColor("_BaseColor",Color.magenta);
     try{foreach(var rr in renderers)rr.sharedMaterials=Enumerable.Repeat(mask,rr.sharedMaterials.Length).ToArray();Photo(cam,"mask-"+state+"-"+name,false);}
     finally{for(int j=0;j<renderers.Length;j++)renderers[j].sharedMaterials=saved[j];UnityEngine.Object.Destroy(mask);}
    }
    int clear=0;
    for(int i=0;i<9;i++)for(int j=0;j<5;j++){
     var dest=S(-2.4f+.6f*i,223.9f,1.1f+.47f*j);var dir=dest-eye;
     if(!Physics.RaycastAll(eye,dir.normalized,dir.magnitude-.025f,~0,QueryTriggerInteraction.Ignore).Any(h=>!h.transform.IsChildOf(app.actor.transform)))clear++;
    }
    csv.Add(FormattableString.Invariant($"{name},{state},{eye.x:F2},{eye.z+148:F2},{clear},45,{nt.Bound}"));
   }
  }
  File.WriteAllLines(Dest("Reports","access-rays.csv"),csv);
 }
}
