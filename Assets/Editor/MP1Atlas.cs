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

[InitializeOnLoad] public static class MP1Atlas {
 const string Key="mp1.site.atlas";static IEnumerator task;static int frame;static double deadline;
 static MP1Atlas(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(EastWorksEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(Environment.GetEnvironmentVariable("VT_MP1_REVIEW"),sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("VT_MP1_REVIEW"),"../../../.utmp/NorthCourt-film"));

 static IEnumerator Survey(UXApp app){
  for(int i=0;i<15;i++)yield return null;var pipe=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=pipe;
  var actor=app.actor;foreach(var rr in actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("MP1 walking eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var east=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();east.observer=cam.transform;
  var west=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();
  var nt=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();nt.visitor=cam.transform;
  var elev=UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>();elev.eye=cam.transform;
  var stones=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stones.eye=cam.transform;
  var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;
  var rows=new List<string>{"station,x,site_y,eye_z,W1,D2,NT1,pond,stone"};
  var poses=new (string,Vector3,Vector3)[]{("gate",S(2.4f,4.6f,1.65f),S(0f,20f,5.6f)),("welcome",S(-41f,28.8f,1.65f),S(-60.6f,26.2f,2.45f)),("visitor",S(41f,29f,1.65f),S(58f,26f,2.3f)),("bell",S(-47f,97.3f,1.65f),S(-59f,109.6f,6.2f)),("deputy",S(38.4f,103f,1.65f),S(55f,123f,5.6f)),("westrest",S(-51.2f,137f,1.65f),S(-60f,145.3f,2.2f)),("eastrest",S(52.3f,137.1f,1.65f),S(61.3f,145.5f,2.35f)),("westgallery",S(-48.1f,110.3f,1.8f),S(-48f,150.6f,2.45f)),("eastgallery",S(41.3f,134.4f,1.65f),S(47f,149f,2.55f)),("northwest",S(-40f,190f,1.65f),S(-61f,198f,2.6f)),("eastworks",S(80.5f,187.6f,1.65f),S(71.9f,200f,2.5f)),("ancestor",S(-9.5f,210.1f,1.65f),S(0f,228f,4f)),("main",S(0f,107f,1.65f),S(0f,178f,13.2f)),("diagonal",S(23f,140f,1.65f),S(0f,178f,12f)),("under",S(-9.4f,168.4f,5.265f),S(0f,172.4f,9f)),("inside",S(0f,173f,5.265f),S(0f,190f,6f)),("northrail",S(-12f,198.9f,5.265f),S(-4f,219f,3.2f)),("edge",S(36f,228f,1.65f),S(36f,245f,1.65f))};
  foreach(var (name,p,t) in poses){
   actor.enabled=false;actor.transform.position=p-1.615f*Vector3.up;actor.enabled=true;Physics.SyncTransforms();
   cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);elev.Inspect();
   for(int i=0;i<55||stones.Busy||(name=="deputy"&&!east.Bound)||(name=="westgallery"&&!west.Bound)||(name=="ancestor"&&!nt.Bound)||(name=="bell"&&!pond.Bound);i++)yield return null;
   Photo(cam,name,false);Photo(cam,name,true);
   rows.Add(FormattableString.Invariant($"{name},{p.x:F3},{p.z+148:F3},{p.y:F3},{west.Bound},{east.Bound},{nt.Bound},{pond.Bound},{stones.Detailed}"));
  }
  File.WriteAllLines(Dest("Reports","views.csv"),rows);
 }
}
