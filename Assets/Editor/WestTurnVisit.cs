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

[InitializeOnLoad] public static class WestTurnVisit {
 const string Key="west-turn.review";static IEnumerator task;static int frame;static double deadline;
 static WestTurnVisit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorBuildSettings.scenes=WestTurnEditor.Scenes.Select(q=>new EditorBuildSettingsScene(q,true)).ToArray();EditorSceneManager.OpenScene(WestTurnEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);WestBaysEditor.ConfigureScenes();EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(WestTurnEditor.Root,sub,name);
 static void Photo(Camera cam,string name,bool portrait){
  int w=portrait?540:960,h=portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static IEnumerator Survey(UXApp app){
  var west=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();var nt=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();var path=GameObject.Find("WJ1 | north path study");var actor=app.actor;var motor=app.Motor;if(!west||!nt||!path)throw new Exception("study context");
  var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  var cam=new GameObject("End of the gallery").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;var north=UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>();north.eye=cam.transform;
  var st=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();st.eye=cam.transform;double until=EditorApplication.timeSinceStartup+20;while(!west.Bound&&EditorApplication.timeSinceStartup<until)yield return null;if(!west.Bound)throw new Exception("W1 detail");
  foreach(bool on in new[]{false,true}){path.SetActive(on);Physics.SyncTransforms();foreach(var (key,p,t) in new(string,Vector3,Vector3)[]{
   ("under",S(-48,151.7f,1.80f),S(-43,168,.68f)),("end",S(-48,156.4f,1.80f),S(-43.2f,167.5f,.41f)),
   ("bend",S(-46.0f,163.4f,1.69f),S(-36,182,3.05f)),("return",S(-40,173,1.68f),S(-48,153,1.77f)),
   ("hall",S(-9,167.55f,5.26f),S(-47,160,1.04f)),("axis",S(0,108,1.65f),S(0,179,14))}){
   cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);north.Inspect();for(int i=0;i<20||st.Busy;i++)yield return null;foreach(bool port in new[]{false,true})Photo(cam,(on?"WJ1":"v19")+"-"+key,port);}
  }
  Vector2 Curve(float t,float offset){float h=t*t*t*(10+t*(-15+6*t)),dx=240*t*t*(1-t)*(1-t),len=Mathf.Sqrt(324+dx*dx);return new(-48+8*h+18/len*offset,158+18*t-dx/len*offset);}
  var track=new List<string>{"route,step,x,site_y,foot,walk_m"};var totals=new List<string>{"route,end_x,end_site_y,foot,walk_m,max_foot_step"};var motorPaths=new (string id,bool on,bool reverse,float offset)[]{("existing-paving",false,false,0),("existing-direct",false,false,0),("turn",true,false,0),("turn-return",true,true,0),("west-margin",true,false,-.70f),("east-margin",true,false,.70f)};
  foreach(var route in motorPaths){
   path.SetActive(route.on);var points=new List<Vector2>{new(-48+route.offset,157.9f)};
   if(route.id=="existing-paving"){points.Add(new(-48,136));points.Add(new(-40,136));}
   if(route.on)for(int i=0;i<=32;i++)points.Add(Curve(i/32f,route.offset));
   points.Add(new(-40+route.offset,180));if(route.reverse)points.Reverse();
   var start=points[0];actor.enabled=false;actor.transform.position=S(start.x,start.y,route.reverse?.04f:.19f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<35;i++)motor.Tick(1f/60);
   float dist=0,jump=0;int step=0;void Log(){var p=actor.transform.position;track.Add(FormattableString.Invariant($"{route.id},{step},{p.x:F5},{p.z+148:F5},{p.y:F5},{dist:F5}"));}
   Log();for(int i=1;i<points.Count;i++){
    var goal=points[i];bool reached=false;for(int j=0;j<2500;j++){
     var p=actor.transform.position;var d=goal-new Vector2(p.x,p.z+148);if(d.magnitude<.043f){reached=true;break;}
     motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var q=actor.transform.position-p;dist+=new Vector2(q.x,q.z).magnitude;jump=Mathf.Max(jump,Mathf.Abs(q.y));step++;Log();if(j%26==0)yield return null;
    }if(!reached)throw new Exception("blocked "+route.id+" "+goal);
   }
   motor.HardStop();var end=actor.transform.position;totals.Add(FormattableString.Invariant($"{route.id},{end.x:F5},{end.z+148:F5},{end.y:F5},{dist:F5},{jump:F5}"));if(route.on&&jump>.035f)throw new Exception("unexpected foot jump "+route.id+" "+jump);
  }
  File.WriteAllLines(Dest("Reports","paths.csv"),track);File.WriteAllLines(Dest("Reports","route.csv"),totals);
 }
}
