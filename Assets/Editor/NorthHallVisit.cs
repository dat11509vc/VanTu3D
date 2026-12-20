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

[InitializeOnLoad] public static class NorthHallVisit {
 const string Key="northhall.v17.visit";static IEnumerator task;static int frame;static double deadline;
 static NorthHallVisit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(NorthHallEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(NorthHallEditor.Root,sub,name);
 static void Photo(Camera cam,string name,bool portrait){
  int w=portrait?540:960,h=portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static IEnumerator Survey(UXApp app){
  var nt=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();var actor=app.actor;var motor=app.Motor;
  var logs=new List<string>{"station,x,site_y,foot,walk_m,NT1_loaded,NT1_bound,loads,drops"};var proof=new List<string>();
  var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  if(!nt||!GameObject.Find("MP1 | 18 interior post contacts")||!GameObject.Find("E1__Paving")||!GameObject.Find("G1 | Tam quan MP1"))throw new Exception("v16 baseline");
  if(Vector2.Distance(new(actor.transform.position.x,actor.transform.position.z),new(0,-144))>.05f)throw new Exception("spawn moved");
  var cam=new GameObject("North hall visitor eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var st=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();st.eye=cam.transform;
  var east=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();
  var oldEast=east.observer;var oldPond=pond.observer;east.observer=actor.transform;pond.observer=actor.transform;
  foreach(var rr in actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var seen=new HashSet<string>();float length=0;
  void State(string key){
   var p=actor.transform.position;
   logs.Add(FormattableString.Invariant($"{key},{p.x:F4},{p.z+148:F4},{p.y:F4},{length:F4},{UnityEngine.SceneManagement.SceneManager.GetSceneByName(NorthHallResidency.DetailScene).isLoaded},{nt.Bound},{nt.Loads},{nt.Drops}"));
  }
  IEnumerator Walk(string key,float x,float y){
   for(int k=0;k<3300;k++){var p=actor.transform.position;var d=new Vector2(x-p.x,y-148-p.z);if(d.magnitude<.085f){motor.HardStop();State(key);yield break;}
    motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var delta=actor.transform.position-p;length+=new Vector2(delta.x,delta.z).magnitude;
    if(k%16==0){yield return null;for(int si=0;si<UnityEngine.SceneManagement.SceneManager.sceneCount;si++)seen.Add(UnityEngine.SceneManagement.SceneManager.GetSceneAt(si).name);}
   }throw new Exception("route stalled "+key+" "+actor.transform.position);
  }
  IEnumerator Settle(bool on){
   double until=EditorApplication.timeSinceStartup+20;while(EditorApplication.timeSinceStartup<until){var loaded=UnityEngine.SceneManagement.SceneManager.GetSceneByName(NorthHallResidency.DetailScene).isLoaded;if(nt.Bound==on&&loaded==on)yield break;yield return null;}throw new Exception("NT1 residency timeout "+on);
  }
  IEnumerator Shot(string label,Vector3 toward){
   var p=actor.transform.position;cam.transform.position=p+Vector3.up*1.65f;cam.transform.LookAt(toward);course.Inspect(p);for(int j=0;j<25||st.Busy;j++)yield return null;
   Photo(cam,label,false);Photo(cam,label,true);
  }
  void Check(bool valid,string label){if(!valid)throw new Exception(label);proof.Add(label);}
  Vector2 Lane(int sign,float t){float u=1-t;return new(sign*(40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t),190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t);}
  var route=new List<(string,float,float)>{("G1",0,28),("yard",0,108),("main-porch",0,172.6f),("stair-return",0,142),("west-cross",-40,142),("west-turn",-40,190)};
  for(int i=1;i<=16;i++){var p=Lane(-1,i/16f);route.Add(("west-"+i,p.x,p.y));}
  route.AddRange(new[]{("rear-axis",0f,213f),("NT1-foot",0f,221.8f),("NT1-porch",0f,225.4f)});
  State("spawn");Check(!nt.Bound&&nt.Loads==0,"No close kit required at tam quan");
  foreach(var (key,x,y) in route){
   var run=Walk(key,x,y);while(run.MoveNext())yield return run.Current;
   if(key=="main-porch")Check(actor.transform.position.y>3.60f,"Main hall door from gate");
   if(key=="rear-axis"){var w=Settle(true);while(w.MoveNext())yield return w.Current;Check(nt.group.enabled&&nt.group.GetLODs().Length==2,"Both original NT1 screen-size levels bound");}
   if(key=="yard"||key=="west-6"||key=="rear-axis"||key=="NT1-foot"||key=="NT1-porch"){
    var aim=key=="yard"?S(0,179,13):key=="NT1-porch"?S(8,226.7f,2.55f):S(0,228,4.3f);var shot=Shot(key,aim);while(shot.MoveNext())yield return shot.Current;
   }
  }
  Check(actor.transform.position.y>.44f,"NT1 reached by central steps");var pre=actor.transform.position;
  motor.SetIntent(Vector2.up,0);for(int i=0;i<120;i++)motor.Tick(1f/60);motor.HardStop();var door=actor.transform.position;length+=new Vector2(door.x-pre.x,door.z-pre.z).magnitude;
  Check(door.z>77.6f&&door.z<78.98f,"Closed central door stops motor");State("NT1-closed");
  route.Clear();route.AddRange(new[]{("porch-return",0f,225f),("NT1-apron",0f,221f),("east-apron",14.3f,221f),("ramp-low",14.3f,223.82f),("ramp-high",6.3f,223.82f),("ramp-down",14.3f,223.82f),("east-return",15f,213f)});
  for(int i=1;i<=16;i++){var p=Lane(1,1-i/16f);route.Add(("east-"+i,p.x,p.y));}
  route.AddRange(new[]{("east-passage",40f,142f),("centre-return",0f,142f),("west-court",-40f,110f),("pond",-40f,80f),("south-cross",-40f,40f),("entrance-path",0f,40f),("back-through-G1",0f,4f)});
  foreach(var (key,x,y) in route){
   var run=Walk(key,x,y);while(run.MoveNext())yield return run.Current;
   if(key=="ramp-high"){Check(actor.transform.position.y>.44f,"East ramp climbs to same porch");var shot=Shot(key,S(-5,224.3f,1.6f));while(shot.MoveNext())yield return shot.Current;}
   if(key=="east-passage"){var w=Settle(false);while(w.MoveNext())yield return w.Current;double until=EditorApplication.timeSinceStartup+20;while(!east.Bound&&EditorApplication.timeSinceStartup<until)yield return null;Check(east.Bound,"D2 close level still streams");}
   if(key=="pond"){double until=EditorApplication.timeSinceStartup+20;while(!pond.Bound&&EditorApplication.timeSinceStartup<until)yield return null;Check(pond.Bound,"Lotus level still streams");}
  }
  Check(nt.Drops>=1&&!nt.Bound&&nt.far.All(o=>o.enabled),"Distant NT1 restored after return");
  // Rapid second approach, independently of the unbroken motor route above.
  void Place(float x,float y){actor.enabled=false;actor.transform.position=S(x,y,.07f);actor.enabled=true;Physics.SyncTransforms();}
  Place(0,221);yield return null;Place(0,104);for(int i=0;i<110;i++)yield return null;var hold=Settle(false);while(hold.MoveNext())yield return hold.Current;
  Place(0,221);var back=Settle(true);while(back.MoveNext())yield return back.Current;
  Check(nt.group.GetLODs()[0].renderers.Length==10&&nt.group.GetLODs()[1].renderers.Length==8,"Close kit returns after rapid reversal");
  var close=UnityEngine.SceneManagement.SceneManager.GetSceneByName(NorthHallResidency.DetailScene);Check(close.GetRootGameObjects().Single().GetComponentsInChildren<Collider>(true).Length==0,"Contact stays in main scene");
  Place(0,4);east.observer=oldEast;pond.observer=oldPond;
  File.WriteAllLines(Dest("Reports","journey.csv"),logs);File.WriteAllLines(Dest("Reports","runtime.txt"),proof);
 }
}
