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

[InitializeOnLoad] public static class GableApproachViews {
 const string Key="gable_approach.views";static IEnumerator task;static int frame;static double deadline;
 static GableApproachViews(){EditorApplication.update+=Tick;}
 public static void Control()=>Start("v44",PorchBoardsEditor.Main);
 public static void Study()=>Start("study","Assets/GableApproach/Approach.unity");
 
 public static void Product()=>Start("v45",GableApproachEditor.Product);
 static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseString(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(Environment.GetEnvironmentVariable("VT_GABLE_APPROACH"),sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("VT_GABLE_APPROACH"),"../../../.utmp/NorthCourt-film"));


 static IEnumerator Survey(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Porch eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var tag=SessionState.GetString(Key,"");var stones=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();var rows=new List<string>();
  var shots=new (string,Vector3,Vector3)[]{
   ("gallery",S(48,148,1.8f),S(5,179,12)),("exit",S(41,157),S(8,178,12)),("side",S(40,179),S(23,182,8.8f)),
   ("corner",S(33,160),S(22.5f,173,9.8f)),("court",S(22,145),S(0,176,12)),("axis",S(0,142),S(0,177,12)),
   ("near",S(26.5f,181,5.265f),S(22,186.6f,9.4f)),("under",S(26.5f,167.8f,5.265f),S(24.5f,181.5f,11.3f)),
   ("return",S(26.5f,195,5.265f),S(23,181,9.3f)),("west",S(-40,179),S(-23,182,8.8f))};  var root=GameObject.Find(GableApproachEditor.Module); foreach(string mode in tag!="study"?new[]{tag}:new[]{"lime","frame"}){if(root)foreach(Transform child in root.transform)if(child.name.Contains("Upper"))child.gameObject.SetActive(mode=="frame"); foreach(var (id,eye,aim) in shots){
   cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);for(int j=0;j<40;j++)yield return null;
   while(stones.Busy)yield return null;Photo(cam,mode+"-"+id,false);Photo(cam,mode+"-"+id,true);
   rows.Add(FormattableString.Invariant($"{id},{eye.x},{eye.z+148},{eye.y},{stones.Detailed}"));
  }
  } File.WriteAllLines(Dest("Reports",tag+"-eyes.csv"),rows);
 }
}



