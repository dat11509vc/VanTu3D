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

[InitializeOnLoad] public static class WestConnectionVisit {
 const string Key="west-connection.v20.visit";static IEnumerator task;static int frame;static double deadline;
 static WestConnectionVisit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(WestConnectionEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(WestConnectionEditor.Root,sub,name);
 static void Photo(Camera cam,string name,bool portrait){
  int w=portrait?540:960,h=portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static IEnumerator Survey(UXApp app){
  var actor=app.actor;var motor=app.Motor;var west=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();var nt=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();var north=UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>();
  if(!west||!nt||!north||!GameObject.Find("G1 | Tam quan MP1")||!GameObject.Find("E1__Paving")||!GameObject.Find("MP1 | 18 interior post contacts"))throw new Exception("approved context");
  var st=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();var east=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  var cam=new GameObject("West walk eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;north.eye=cam.transform;st.eye=cam.transform;east.observer=actor.transform;pond.observer=actor.transform;
  var rows=new List<string>{"station,x,site_y,foot,walk_m,W1_bound,NT1_bound,W1_loads,W1_drops"};var contacts=new List<string>{"target,x,site_y,foot,stopped_distance"};var checks=new List<string>();float dist=0;
  void Check(bool ok,string label){if(!ok)throw new Exception(label);checks.Add(label);}
  void Log(string key){var p=actor.transform.position;rows.Add(FormattableString.Invariant($"{key},{p.x:F4},{p.z+148:F4},{p.y:F4},{dist:F4},{west.Bound},{nt.Bound},{west.Loads},{west.Drops}"));}
  IEnumerator Move(string name,float x,float y){
   for(int j=0;j<4300;j++){var p=actor.transform.position;var d=new Vector2(x-p.x,y-p.z-148);
    if(d.magnitude<.075f){motor.HardStop();Log(name);yield break;}
    motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var q=actor.transform.position-p;dist+=new Vector2(q.x,q.z).magnitude;if(j%16==0)yield return null;
   }throw new Exception("stalled "+name+" at "+actor.transform.position);
  }
  IEnumerator WaitFor(Func<bool> ready,string label){double end=EditorApplication.timeSinceStartup+25;while(!ready()&&EditorApplication.timeSinceStartup<end)yield return null;Check(ready(),label);}
  IEnumerator Picture(string key,Vector3 p,Vector3 aim){
   cam.transform.position=p;cam.transform.LookAt(aim);course.Inspect(p);north.Inspect();for(int i=0;i<24||st.Busy;i++)yield return null;Photo(cam,key,false);Photo(cam,key,true);
  }
  Vector2 Lane(int side,float t){float u=1-t;return new(side*(40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t),190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t);}
  Check((actor.transform.position-S(0,4,.04f)).magnitude<.1f&&!west.Bound&&west.Loads==0,"Original G1 spawn and no W1 close scene");Log("G1 spawn");
  var goals=new List<(string,float,float)>{("inside G1",0,28),("crossing",0,99),("west entry",-48,99),("inside south end",-48,110),("enter W1",-48,122),("middle bay",-48,130.5f),("north seat",-48,135.5f),("north end",-48,157.9f)};
  Vector2 Turn(float t,float off=0){float smooth=t*t*t*(10+t*(-15+6*t)),dx=240*t*t*(1-t)*(1-t),le=Mathf.Sqrt(324+dx*dx);return new(-48+8*smooth+18/le*off,158+18*t-dx/le*off);}
  for(int i=0;i<=24;i++){var q=Turn(i/24f);goals.Add(("WJ1 "+i,q.x,q.y));}
  goals.Add(("common lane",-40,180));goals.Add(("NT1 turn",-40,190));
  for(int k=1;k<=16;k++){var p=Lane(-1,k/16f);goals.Add(("north west "+k,p.x,p.y));}
  goals.AddRange(new[]{("rear axis",0f,213f),("north apron",0f,221.8f),("north porch",0f,225.4f),("back to apron",0f,221.8f),("west of ramp",14.3f,221f),("ramp low",14.3f,223.82f),("ramp high",6.3f,223.82f),("ramp down",14.3f,223.82f),("east branch",15f,213f)});
  for(int k=1;k<=16;k++){var p=Lane(1,1-k/16f);goals.Add(("north east "+k,p.x,p.y));}
  goals.AddRange(new[]{("deputy link",40f,142f),("processional stair",0f,142f),("main porch",0f,172.6f),("south deck",0f,167.9f),("east high walk",26.35f,167.9f),("rear edge",26.35f,198.96f),("rear closed",0f,198.96f),("west high walk",-26.35f,198.96f),("west front",-26.35f,167.9f),("front again",0f,167.9f),("yard",0f,142f),("west court",-40f,110f),("pond",-40f,80f),("south west",-40f,40f),("south axis",0f,40f),("through G1",0f,4f)});
  foreach(var (name,x,y) in goals){
   var go=Move(name,x,y);while(go.MoveNext())yield return go.Current;
   if(name=="enter W1"){
    var ready=WaitFor(()=>west.Bound,"W1 detailed kit active before sample");while(ready.MoveNext())yield return ready.Current;
    var shot=Picture("approach",S(-48,120,1.80f),S(-48.2f,134,2.65f));while(shot.MoveNext())yield return shot.Current;
   }
   if(name=="middle bay"){
    Check(actor.transform.position.y>.15f&&actor.transform.position.y<.22f,"W1 platform contact");
    foreach(var (key,p,t) in new[]{("along",S(-48,129.25f,1.80f),S(-48.3f,139,2.65f)),("rest",S(-50.16f,125.5f,1.32f),S(0,179,12)),("court",S(-45.12f,130.5f,1.80f),S(0,181,12))}){
     // Native automatic LOD and the approved authored level must be identical at these close cameras.
     west.display.ForceLOD(-1);var shot=Picture(key,p,t);while(shot.MoveNext())yield return shot.Current;
     west.display.ForceLOD(0);shot=Picture(key+"-W1",p,t);while(shot.MoveNext())yield return shot.Current;
     west.display.ForceLOD(1);shot=Picture(key+"-v18",p,t);while(shot.MoveNext())yield return shot.Current;west.display.ForceLOD(-1);
    }
   }
   if(name=="north end"){var shot=Picture("end",S(-48,157.9f,1.80f),S(-41,169,.6f));while(shot.MoveNext())yield return shot.Current;}
   if(name=="north porch"){var ready=WaitFor(()=>nt.Bound&&!west.Bound,"NT1 streams while W1 close geometry unloads");while(ready.MoveNext())yield return ready.Current;Check(actor.transform.position.y>.44f,"NT1 porch");var shot=Picture("north-return",S(0,225.36f,2.138f),S(0,197.8f,6));while(shot.MoveNext())yield return shot.Current;}
   if(name=="ramp high")Check(actor.transform.position.y>.44f,"NT1 east ramp");
   if(name=="deputy link"){var ready=WaitFor(()=>east.Bound,"D2 still streams");while(ready.MoveNext())yield return ready.Current;}
   if(name=="main porch")Check(actor.transform.position.y>3.6f,"Main hall reached");
   if(name=="rear closed"){var shot=Picture("north-deck",S(-12,198.9f,5.265f),S(1,199.65f,4.6f));while(shot.MoveNext())yield return shot.Current;}
   if(name=="pond"){var ready=WaitFor(()=>pond.Bound,"Lotus detail still streams");while(ready.MoveNext())yield return ready.Current;}
  }
  var exit=WaitFor(()=>!west.Bound&&!UnityEngine.SceneManagement.SceneManager.GetSceneByName(WestBayStream.Detail).isLoaded,"W1 released at gate");while(exit.MoveNext())yield return exit.Current;
  void Place(float x,float y,float h){actor.enabled=false;actor.transform.position=S(x,y,h);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();}
  foreach(float y in new[]{125.5f,135.5f}){Place(-48,y,.19f);motor.SetIntent(Vector2.left,0);for(int j=0;j<120;j++)motor.Tick(1f/60);var p=actor.transform.position;Check(p.x> -50&&p.x< -49.5f,"Seat contact "+y);contacts.Add(FormattableString.Invariant($"seat,{p.x:F4},{p.z+148:F4},{p.y:F4},{p.x+50.275f:F4}"));}
  foreach(float x in new[]{-50.5f,-45.5f})foreach(float y in new[]{123,128,133,138}){float side=x< -48?-1:1;Place(x-side*1.4f,y,.19f);motor.SetIntent(Vector2.right*side,0);for(int j=0;j<100;j++)motor.Tick(1f/60);var p=actor.transform.position;float off=(x-p.x)*side;Check(off>.25f&&off<1,"Shaft contact "+x+" "+y);contacts.Add(FormattableString.Invariant($"shaft,{p.x:F4},{p.z+148:F4},{p.y:F4},{off:F4}"));}
  Place(-48,130,.19f);var again=WaitFor(()=>west.Bound,"W1 reload");while(again.MoveNext())yield return again.Current;Check(west.display.GetLODs()[0].renderers.Length==11&&west.display.GetLODs()[1].renderers.Length==3,"Near and far levels complete");
  Check(UnityEngine.SceneManagement.SceneManager.GetSceneByName(WestBayStream.Detail).GetRootGameObjects().Single().GetComponentsInChildren<Collider>(true).Length==0,"Contacts belong to main scene");

  var junction=GameObject.Find("MP1 | north connection from W1");Check(junction&&junction.GetComponentsInChildren<MeshRenderer>().Length==2,"Selected WJ1 present");
  var pathProof=new List<string>{"route,end_x,end_y,travel_m,max_foot_step"};var pathShots=new List<string>{"route,step,x,site_y,foot,walk_m"};
  foreach(var (key,off,reverse) in new[]{("turn",0f,false),("turn-return",0f,true),("west-margin",-.7f,false),("east-margin",.7f,false)}){
   var points=new List<Vector2>{new(-48+off,157.9f)};for(int i=0;i<=32;i++)points.Add(Turn(i/32f,off));points.Add(new(-40+off,180));if(reverse)points.Reverse();Place(points[0].x,points[0].y,reverse?.04f:.19f);
   for(int i=0;i<35;i++)motor.Tick(1f/60);float distance=0,jump=0;int step=0;
   void Foot(){var h=actor.transform.position;pathShots.Add(FormattableString.Invariant($"{key},{step},{h.x:F5},{h.z+148:F5},{h.y:F5},{distance:F5}"));}
   Foot();
   for(int i=1;i<points.Count;i++){bool reached=false;for(int k=0;k<2300;k++){var p=actor.transform.position;var d=points[i]-new Vector2(p.x,p.z+148);if(d.magnitude<.043f){reached=true;break;}motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var q=actor.transform.position-p;distance+=new Vector2(q.x,q.z).magnitude;jump=Mathf.Max(jump,Mathf.Abs(q.y));step++;Foot();if(k%26==0)yield return null;}if(!reached)throw new Exception(key);}
   motor.HardStop();var at=actor.transform.position;pathProof.Add(FormattableString.Invariant($"{key},{at.x:F5},{at.z+148:F5},{distance:F5},{jump:F5}"));
  }
  foreach(var (key,p,t) in new(string,Vector3,Vector3)[]{("under",S(-48,151.7f,1.80f),S(-43,168,.68f)),("end",S(-48,156.4f,1.80f),S(-43.2f,167.5f,.41f)),("bend",S(-46.0f,163.4f,1.69f),S(-36,182,3.05f)),("return",S(-40,173,1.68f),S(-48,153,1.77f)),("hall",S(-9,167.55f,5.26f),S(-47,160,1.04f)),("axis",S(0,108,1.65f),S(0,179,14))}){
   var shot=Picture("v20-"+key,p,t);while(shot.MoveNext())yield return shot.Current;
  }
  File.WriteAllLines(Dest("Reports","turn.csv"),pathProof);File.WriteAllLines(Dest("Reports","foot.csv"),pathShots);
  File.WriteAllLines(Dest("Reports","journey.csv"),rows);File.WriteAllLines(Dest("Reports","contacts.csv"),contacts);File.WriteAllLines(Dest("Reports","runtime.txt"),checks);
 }
}
