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

[InitializeOnLoad] public static class TerraceVisit {
 const string Key="rt1.rear.visit";static IEnumerator task;static int frame;static double deadline;
 static TerraceVisit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorBuildSettings.scenes=TerraceEditor.Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();EditorSceneManager.OpenScene(TerraceEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);NorthHallEditor.ConfigureScenes();EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(TerraceEditor.Root,sub,name);
 static void Photo(Camera cam,string name,bool portrait){
  int w=portrait?540:960,h=portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static IEnumerator Survey(UXApp app){
  var act=app.actor;var motor=app.Motor;var choice=UnityEngine.Object.FindAnyObjectByType<TerraceChoice>();if(!choice)throw new Exception("missing proposal");
  for(int j=0;j<25;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var rr in act.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Court eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  choice.eye=cam.transform;var shadows=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();shadows.eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var st=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();st.eye=cam.transform;
  var mask=new Material(Shader.Find("Hidden/VanTu/North rear mask"));var report=new List<string>{"mode,station,x,site_y,foot,travel_m"};var stops=new List<string>{"mode,axis_x,dx,stop_x,stop_y,foot"};var perf=new List<string>{"mode,view,sample,draws,setpass,triangles"};
  void Reset(float x,float y,float h){act.enabled=false;act.transform.position=S(x,y,h);act.enabled=true;Physics.SyncTransforms();motor.HardStop();}
  foreach(int mode in new[]{0,1,2}){
   choice.Select(mode);var key=new[]{"v17","wall","edge"}[mode];
   foreach(var (name,p,t) in new(string,Vector3,Vector3)[]{
    ("porch",S(0,225.36f,2.138f),S(0,197.8f,6.0f)),("diagonal",S(-26,211,1.695f),S(-4,197.9f,6.5f)),
    ("landing",S(4.4f,215.5f,1.65f),S(0,198,6.7f)),("shutter",S(8.38f,199.16f,5.265f),S(7.0f,197.82f,6.9f)),("threshold",S(2.0f,199.10f,5.265f),S(.2f,197.8f,5.85f)),
    ("rail",S(-12,198.90f,5.265f),S(1,199.65f,4.6f)),("yard",S(0,108,1.65f),S(0,179,14))}){
    cam.transform.position=p;cam.transform.LookAt(t);courses.Inspect(p);for(int j=0;j<20||st.Busy;j++)yield return null;
    foreach(bool port in new[]{false,true})Photo(cam,key+"-"+name,port);
    if(mode!=0&&(name=="porch"||name=="diagonal"||name=="landing")){
     var marked=choice.skin.GetComponentsInChildren<MeshRenderer>().Concat(UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(o=>o.enabled&&(o.name=="Hall__Stone"||o.name=="Hall__Redwood"||o.name=="Returns_Ashlar"))).Distinct().ToDictionary(o=>o,o=>o.sharedMaterials);
     foreach(var pair in marked)pair.Key.sharedMaterials=pair.Value.Select(_=>mask).ToArray();
     foreach(bool port in new[]{false,true})Photo(cam,key+"-mask-"+name,port);
     foreach(var pair in marked)pair.Key.sharedMaterials=pair.Value;
    }
    if(name=="porch"||name=="yard"){
     var target=new RenderTexture(960,540,24);target.Create();var old=app.view.targetTexture;app.view.targetTexture=target;app.view.transform.SetPositionAndRotation(p,cam.transform.rotation);app.view.aspect=16f/9;app.view.fieldOfView=2*Mathf.Atan(18f/26/(16f/9))*Mathf.Rad2Deg;
     for(int j=0;j<48;j++){yield return null;if(j>=20)perf.Add($"{key},{name},{j},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles}");}
     app.view.targetTexture=old;target.Release();UnityEngine.Object.Destroy(target);
    }
   }
   Reset(-25.55f,198.96f,3.71f);float dist=0;
   IEnumerator Walk(string name,Vector2 target){
    for(int j=0;j<3000;j++){var p=act.transform.position;var d=target-new Vector2(p.x,p.z+148);
     if(d.magnitude<.075f){motor.HardStop();report.Add(FormattableString.Invariant($"{key},{name},{p.x:F4},{p.z+148:F4},{p.y:F4},{dist:F4}"));yield break;}
     motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var q=act.transform.position-p;dist+=new Vector2(q.x,q.z).magnitude;if(j%20==0)yield return null;
    }throw new Exception("blocked "+name+" "+act.transform.position);}
   foreach(var g in new[]{new Vector2(12.8f,198.96f),new Vector2(25.55f,198.96f),new Vector2(0,198.96f)}){
    var it=Walk("deck",g);while(it.MoveNext())yield return it.Current;if(act.transform.position.y<3.6f)throw new Exception("deck fall");}
   motor.SetIntent(Vector2.down,0);for(int i=0;i<120;i++)motor.Tick(1f/60);motor.HardStop();var at=act.transform.position;report.Add(FormattableString.Invariant($"{key},closed-door,{at.x:F4},{at.z+148:F4},{at.y:F4},{dist:F4}"));if(at.z+148<197.62f)throw new Exception("closed door leak");
   foreach(float x in new[]{-24.5f,-21.72f,-17.5f,-8.21f,-3.5f,0f,1.84f,6.1f,17.5f,20.4f,26.0f})foreach(float dx in new[]{0,.32f}){
    Reset(x,198.92f,3.68f);motor.SetIntent(new Vector2(dx,1).normalized,0);for(int i=0;i<165;i++)motor.Tick(1f/60);motor.HardStop();var p=act.transform.position;
    if(mode==2&&(p.z+148>199.60f||p.y<3.6f)||mode!=2&&p.z+148<201)throw new Exception("edge case "+key+" "+p);
    stops.Add(FormattableString.Invariant($"{key},{x},{dx},{p.x:F4},{p.z+148:F4},{p.y:F4}"));
   }
  }

  var trip=new List<string>{"mode,station,x,site_y,foot,travel"};var barriers=new List<string>{"mode,action,x,site_y,foot,contact"};
  foreach(int mode in new[]{0,1,2}){
   choice.Select(mode);string key=new[]{"v17","wall","edge"}[mode];Reset(0,143,.06f);float dist=0;
   var goals=new List<(string,float,float)>{("front stair",0,167.9f),("east porch",26.35f,167.9f),("east return",26.35f,198.96f),("closed rear door",0,198.96f),("west return",-26.35f,198.96f),("west porch",-26.35f,167.9f),("front return",0,167.9f),("courtyard",0,143),("west lane",-40,143),("west turn",-40,190)};
   Vector2 Lane(int side,float t){float u=1-t;return new(side*(40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t),190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t);}
   for(int j=1;j<=16;j++){var q=Lane(-1,j/16f);goals.Add(("NT1 west "+j,q.x,q.y));}
   goals.AddRange(new[]{("north junction",0f,213f),("NT1 apron",0f,221.8f),("NT1 porch",0f,225.4f),("NT1 step down",0f,221.8f),("north return",0f,213f),("east turn",15f,213f)});
   for(int j=1;j<=16;j++){var q=Lane(1,1-j/16f);goals.Add(("NT1 east "+j,q.x,q.y));}
   goals.Add(("east court",40,143));goals.Add(("court again",0,143));
   foreach(var (name,x,y) in goals){bool ok=false;for(int j=0;j<2800;j++){
    var p=act.transform.position;var d=new Vector2(x-p.x,y-p.z-148);if(d.magnitude<.080f){motor.HardStop();trip.Add(FormattableString.Invariant($"{key},{name},{p.x:F3},{p.z+148:F3},{p.y:F3},{dist:F3}"));if(name=="closed rear door"&&p.y<3.60f||name=="NT1 porch"&&p.y<.44f)throw new Exception("missed raised floor");ok=true;break;}
    motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var dq=act.transform.position-p;dist+=new Vector2(dq.x,dq.z).magnitude;if(j%22==0)yield return null;
   }if(!ok)throw new Exception("connection blocked "+name+" "+act.transform.position);}
   foreach(int side in new[]{-1,1}){Reset(.18f,side<0?196.2f:198.94f,3.70f);motor.SetIntent(new Vector2(0,-side),0);for(int i=0;i<140;i++)motor.Tick(1f/60);motor.HardStop();var q=act.transform.position;
    var hits=Physics.RaycastAll(q+Vector3.up*.82f,new Vector3(0,0,-side),1.1f,1<<10,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).ToArray();
    if(hits.Length==0||side<0&&q.z+148>=197.5f||side>0&&q.z+148<=197.71f)throw new Exception("closed from both sides "+q);
    barriers.Add(FormattableString.Invariant($"{key},{side},{q.x:F4},{q.z+148:F4},{q.y:F4},{hits[0].collider.name}"));
   }
  }
  File.WriteAllLines(Dest("Reports","connections.csv"),trip);File.WriteAllLines(Dest("Reports","closed-door.csv"),barriers);
  choice.Select(2);
  var sight=new List<string>{"x,site_y,height,hidden"};
  foreach(var p in new[]{S(0,108),S(-12,108),S(12,108),S(0,140),S(-40,171),S(40,193),S(0,182,5.25f),S(0,213),S(0,145,32)}){
   cam.transform.position=p;cam.transform.LookAt(S(0,198,5));choice.Inspect();courses.Inspect(p);for(int j=0;j<20||st.Busy;j++)yield return null;
   sight.Add(FormattableString.Invariant($"{p.x},{p.z+148},{p.y},{choice.Occluded}"));
   if(choice.Occluded){
    string name="occlusion-"+(sight.Count-1);Photo(cam,name+"-auto",false);foreach(var mr in choice.additions)mr.enabled=true;
    Photo(cam,name+"-forced",false);foreach(var mr in choice.additions)mr.enabled=false;
   }
  }
  File.WriteAllLines(Dest("Reports","occlusion.csv"),sight);
  if(choice.Next(S(0,198.9f,3.6f))||!choice.Next(S(0,213,.04f))||choice.Mode!=0)throw new Exception("comparison switch");
  File.WriteAllLines(Dest("Reports","walk.csv"),report);File.WriteAllLines(Dest("Reports","edge.csv"),stops);File.WriteAllLines(Dest("Reports","cost.csv"),perf);
 }
}
