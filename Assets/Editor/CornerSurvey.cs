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

[InitializeOnLoad] public static class CornerSurvey {
 const string Key="north.corners.study";static IEnumerator task;static int frame;static double deadline;
 static CornerSurvey(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(NorthCornersEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(NorthCornersEditor.Root,sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(NorthCornersEditor.Root,"../../../.utmp/NorthCourt-film"));

 static IEnumerator Survey(UXApp app){
  for(int i=0;i<18;i++)yield return null;
  var actor=app.actor;var motor=app.Motor;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  var cam=new GameObject("North garden eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  var north=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();north.visitor=cam.transform;
  UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>().eye=cam.transform;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var root=GameObject.Find(NorthCornersEditor.Module);
  void Mode(string state){foreach(Transform child in root.transform)child.gameObject.SetActive(state=="v43"||(state=="north"&&child.name.StartsWith("North")));Physics.SyncTransforms();}
  var rays=new List<string>{"station,state,eye_x,site_y,up,horizontal_rays,north_wall_first,scenery_rays,other_first"};
  var probes=new (string,Vector3,Vector3)[]{
   ("west-knee",S(-81,228),S(-89.7f,239.69f,1.55f)),("east-knee",S(81,228),S(89.7f,239.69f,1.55f)),("east-porch",S(76.37f,200,2.10f),S(89.72f,220,1.4f)),("west-porch",S(-76.05f,198,2.10f),S(-89.72f,220,1.4f)),("end",S(83,206),S(89.72f,215,1.28f)),("joint",S(88.65f,237.6f,1.65f),S(89.72f,239.69f,1.53f)),("west-window",S(-36,228),S(-36,245,1.65f)),("east-window",S(36,228),S(36,245,1.65f)),
   ("behind-NT1",S(0,236),S(0,245,1.65f)),("west-works",S(-72,228),S(-72,245,2.0f)),("east-works",S(72,228),S(72,245,2.0f)),
   ("west-walk",S(-40,192),S(-1,227,3.65f)),("rear-court",S(0,212),S(0,226.2f,3.5f)),("from-main",S(-12,198.9f,5.265f),S(-4,219,3.2f)),
   ("beside-house",S(24,219),S(22,242,2.65f)),("west-return",S(-44,233),S(-3,228,3.1f))};
  foreach(var (id,p,target) in probes){
   cam.transform.position=p;cam.transform.LookAt(target);course.Inspect(p);for(int i=0;i<40;i++)yield return null;
   foreach(string state in new[]{"v42","north","v43"}){
    Mode(state);for(int i=0;i<5;i++)yield return null;Photo(cam,state+"-"+id,false);Photo(cam,state+"-"+id,true);
    int wall=0,other=0,sky=0;
    for(int deg=-30;deg<=30;deg++){var d=Quaternion.Euler(0,deg,0)*Vector3.forward;
     var hits=Physics.RaycastAll(p,d,100,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(actor.transform)&&!h.collider.name.StartsWith("Review boundary")).OrderBy(h=>h.distance).ToArray();
     if(hits.Length==0)sky++;else if(hits[0].transform.IsChildOf(root.transform))wall++;else other++;
    }
    rays.Add(FormattableString.Invariant($"{id},{state},{p.x:F3},{p.z+148:F3},{p.y:F3},61,{wall},{sky},{other}"));
   }
  }
  File.WriteAllLines(Dest("Reports","north-rays.csv"),rays);
  var side=new List<string>{"state,side,site_y,stop_x,foot,first_hit"};
  var contacts=new List<string>{"state,x,start_site_y,stop_site_y,foot,first_collider"};
  foreach(string mode in new[]{"v42","v43"}){
   Mode(mode);
   foreach(float x in new[]{-72f,-36f,0f,36f,72f}){
    actor.enabled=false;actor.transform.position=S(x,236,.05f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
    for(int j=0;j<210;j++){motor.SetIntent(Vector2.up,0);motor.Tick(1f/60);if(j%30==0)yield return null;}motor.HardStop();var pos=actor.transform.position;
    var hits=Physics.RaycastAll(pos+Vector3.up*.72f,Vector3.forward,2f,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(actor.transform)).OrderBy(h=>h.distance).ToArray();
    if(!hits.Any()||pos.z+148>240)throw new Exception("boundary contact "+pos);
    contacts.Add(FormattableString.Invariant($"{mode},{x:F2},236,{pos.z+148:F3},{pos.y:F3},{hits[0].collider.name}"));
   }
  }
  foreach(var state in new[]{"v42","v43"}){
   Mode(state);
   foreach(float sign in new[]{-1f,1f})foreach(float y in new[]{207f,213f,226f,238.8f}){
    actor.enabled=false;actor.transform.position=S(sign*85,y,.05f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
    for(int j=0;j<190;j++){motor.SetIntent(Vector2.right*sign,0);motor.Tick(1f/60);if(j%30==0)yield return null;}motor.HardStop();var pos=actor.transform.position;
    var hit=Physics.RaycastAll(pos+Vector3.up*.72f,Vector3.right*sign,2f,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(actor.transform)).OrderBy(h=>h.distance).First();
    bool shouldTouch=state=="v43"&&y>209.69f;if(hit.transform.IsChildOf(root.transform)!=shouldTouch)throw new Exception("return hit "+hit.transform.name);
    side.Add(FormattableString.Invariant($"{state},{sign},{y},{pos.x:F3},{pos.y:F3},{hit.transform.name}"));
   }
  }
  File.WriteAllLines(Dest("Reports","side-contacts.csv"),side);
  File.WriteAllLines(Dest("Reports","contacts.csv"),contacts);
 }
}
