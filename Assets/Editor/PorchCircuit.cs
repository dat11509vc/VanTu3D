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

[InitializeOnLoad] public static class PorchCircuit {
 const string Key="mp1-board-circuit";static IEnumerator task;static int frame;static double deadline;
 static PorchCircuit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(PorchBoardsEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(PorchBoardsEditor.Root,sub,name);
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
  Check(GameObject.Find("MP1 | GChu1 lakeside bell").GetComponentsInChildren<MeshRenderer>().Length==14,"GChu1 on current MP1");
  var goals=new List<(string,float,float)>{("outer axis",0,11.5f),("east garden turn",30,11.5f),("east ribbon",30,28.7f),("visitor approach",42.9f,27.27f),("service porch",52.5f,26.25f),("inside lobby",57.65f,26.25f),("privacy turn",57.65f,29.83f),("round screen",59.75f,29.83f),("new guest door",60.24f,28.11f),("return round screen",59.75f,29.83f),("turn out",57.65f,29.83f),("back to porch",57.65f,26.25f),("porch exit",54.7f,26.25f),("return crosswalk",54.75f,40),("perimeter",82,40),("works lane",82,31.6f),("lower service landing",76.05f,31.6f),("upper service landing",76.05f,23.65f),("new staff door",72.98f,23.65f),("service descent",76.05f,23.65f),("back to lane",76.05f,31.6f),("perimeter again",82,31.6f),("cross again",82,40),("east crossing",30,40),("garden out",30,11.5f),("outer turn",-30,11.5f),("west garden",-30,28.7f),("west grade",-53.95f,28.7f),("map desk",-54.18f,26.42f),("welcome elbow",-54.05f,30),("welcome exit",-65.5f,30.15f),("welcome steps",-65.5f,40),("west yard",-40,40),("east bank",-40,92),("north bank",-59,92),("bell apron",-59,102),("top stair",-59,105.45f),("right of striker",-57.4f,105.6f),("bronze",-57.4f,110),("north east of bell",-57.4f,113.4f),("north west of bell",-60.85f,113.4f),("left of striker",-60.85f,106.3f),("leave stair",-59,105.45f),("down",-59,102),("west entry",-48,99),("inside south end",-48,110),("enter W1",-48,122),("middle bay",-48,130.5f),("north seat",-48,135.5f),("north end",-48,157.9f)};
  Vector2 Turn(float t,float off=0){float smooth=t*t*t*(10+t*(-15+6*t)),dx=240*t*t*(1-t)*(1-t),le=Mathf.Sqrt(324+dx*dx);return new(-48+8*smooth+18/le*off,158+18*t-dx/le*off);}
  for(int i=0;i<=24;i++){var q=Turn(i/24f);goals.Add(("WJ1 "+i,q.x,q.y));}
  goals.Add(("common lane",-40,180));goals.AddRange(new[]{("west crosswalk",-40f,180f),("west perimeter",-82f,180f),("NW turn",-82f,189.6f),("NW slope foot",-76f,189.6f),("NW landing",-76f,198f),("NW closed door",-74.25f,198f),("NW return landing",-76f,198f),("NW return toe",-76f,189.6f),("back to perimeter",-82f,189.6f),("north on west lane",-82f,226f),("NW corner",-88.1f,237.9f),("west opening",-36f,236f),("behind NT1",0f,236f),("east opening",36f,236f),("NE corner",88.1f,237.9f),("down east lane",82f,226f),("east junction",82f,180f),("return via north road",40f,180f),("back toward NT1",40f,190f),("east to rear apron",31f,208f),("rear east apron",14f,213f),("rear west apron",-15f,213f),("back west",-32f,208f),("NT1 turn",-40f,190f)});
  for(int k=1;k<=16;k++){var p=Lane(-1,k/16f);goals.Add(("north west "+k,p.x,p.y));}
  goals.AddRange(new[]{("rear axis",0f,213f),("north apron",0f,221.8f),("north porch",0f,225.4f),("back to apron",0f,221.8f),("west of ramp",14.3f,221f),("ramp low",14.3f,223.82f),("ramp high",6.3f,223.82f),("ramp down",14.3f,223.82f),("east branch",15f,213f)});
  for(int k=1;k<=16;k++){var p=Lane(1,1-k/16f);goals.Add(("north east "+k,p.x,p.y));}
  goals.AddRange(new[]{("east crosswalk",40f,180f),("road turn",82f,180f),("works lower",82f,190.8f),("UT1 toe",76.37f,190.8f),("UT1 head",76.37f,200f),("UT1 doors",72.46f,200f),("UT1 porch return",76.37f,200f),("UT1 descending",76.37f,190.8f),("road again",82f,190.8f),("south of works",82f,180f),("east lane again",40f,180f),("deputy link",40f,142f),("processional stair",0f,142f),("main porch",0f,172.6f),("central pause",0f,181.5f),("east aisle",14f,181.5f),("east rear",14f,190.8f),("west rear",-14f,190.8f),("west aisle",-14f,181.5f),("return pause",0f,181.5f),("south deck",0f,167.9f),("east high walk",26.35f,167.9f),("rear edge",26.35f,198.96f),("rear closed",0f,198.96f),("west high walk",-26.35f,198.96f),("west front",-26.35f,167.9f),("front again",0f,167.9f),("yard",0f,142f),("west court",-40f,110f),("pond",-40f,80f),("south west",-40f,40f),("south axis",0f,40f),("through G1",0f,4f)});
  foreach(var (name,x,y) in goals){
   var go=Move(name,x,y);while(go.MoveNext())yield return go.Current;
   if(name=="inside south end"||name=="middle bay"||name=="north end"){
    var pos=actor.transform.position+Vector3.up*1.615f;float y0=actor.transform.position.z+148;
    var shot=Picture("gallery-"+name.Replace(' ','-'),pos,S(-48,name=="north end"?y0-12:y0+12,2.6f));while(shot.MoveNext())yield return shot.Current;
   }
   if(name=="NW closed door")Check(actor.transform.position.y>.44f,"NW1 door landing");
   if(name=="map desk")Check(actor.transform.position.y>.44f,"Welcome desk reached");
   if(name=="top stair"||name=="bronze")Check(Mathf.Abs(actor.transform.position.y-.485f)<.03f,"pavilion floor "+name);
   if(name=="down")Check(actor.transform.position.y<.07f,"return to grade");
   
   if(name=="inside south end"||name=="north end"){
    var close=UnityEngine.SceneManagement.SceneManager.GetSceneByName(WestBayStream.Detail);
    Check(west.Bound&&close.path==GalleryCompletionEditor.Detail,"v35 gallery selected at "+name);
    var ends=close.GetRootGameObjects()[0].GetComponentsInChildren<MeshRenderer>(true);
    Check(ends.Single(o=>o.name=="Outer frame").sharedMaterials.Length==4&&ends.Single(o=>o.name=="Outer roof and soffit").sharedMaterials.Length==2,"end frame and soffit active "+name);
   }
   if(name=="north seat"){
    foreach(var (label,xx,yy) in new[]{("W1 crossing",-48f,145.4f),("low strip",-53.15f,145.4f),("rest inside",-56.3f,145.4f),("bell seat",-58.5f,147.8f),("south porch",-58.15f,144.3f),("bell outlook",-58.15f,140.10f),("south incline low",-66f,140.10f),("cross lane",-66f,135.7f),("return to level lane",-53.15f,135.7f),("return landing",-53.15f,145.4f),("W1 reentry",-48f,145.4f)}){
     var run=Move(label,xx,yy);while(run.MoveNext())yield return run.Current;
     if(label=="bell seat"||label=="bell outlook")Check(actor.transform.position.y>.445f,"deck "+label);
    }
   }
   if(name=="middle bay"){
    Check(west.Bound,"W1 streamed");
    foreach(float yy in new[]{108,113,118,143,148,153,158})foreach(float x0 in new[]{-50.5f,-45.5f}){
      float sign=x0< -48?-1:1;var origin=S(x0-sign,yy,.19f);
      Check(Physics.Raycast(origin,Vector3.right*sign,out var hit,1.1f,~0,QueryTriggerInteraction.Ignore)&&hit.collider.name=="Outer gallery shoe"&&Mathf.Abs(hit.distance-.715f)<.035f,"stone foot at "+x0+" / "+yy+" gap "+hit.distance);
    }
   }

   if(name=="rear axis"){
    foreach(var (label,xx,yy) in new[]{("west apron",-9.5f,211f),("west seat",-10.89f,208.75f),("west apron again",-10.89f,209.6f),("east apron",10.89f,209.6f),("east seat",10.89f,208.75f),("east apron again",10.89f,209.6f),("middle",0f,209.6f),("centre south",0f,204.36f),("middle return",0f,213f)}){
     var leg=Move(label,xx,yy);while(leg.MoveNext())yield return leg.Current;
     if(label.EndsWith("seat")){var p=actor.transform.position;Check(Physics.Raycast(p+Vector3.up*.40f,Vector3.back,out var low,1f,~0,QueryTriggerInteraction.Ignore)&&low.collider.name=="HC2 timber seats on stone","seat face "+label);}
    }
   }
   if(name=="north porch"){var ready=WaitFor(()=>nt.Bound&&!west.Bound,"NT1 streams while W1 close geometry unloads");while(ready.MoveNext())yield return ready.Current;Check(actor.transform.position.y>.44f,"NT1 porch");var shot=Picture("north-return",S(0,225.36f,2.138f),S(0,197.8f,6));while(shot.MoveNext())yield return shot.Current;}
   if(name=="ramp high")Check(actor.transform.position.y>.44f,"NT1 east ramp");
   if(name=="deputy link"){var ready=WaitFor(()=>east.Bound,"D2 still streams");while(ready.MoveNext())yield return ready.Current;}
   if(name=="deputy link"){
    foreach(var (label,xx,yy) in new[]{("turn to E1 south",40f,136f),("ramp arrival",48f,136f),("east seat",48f,140.65f),("new west threshold",51f,145.4f),("rest pavilion",56.8f,145.4f),("rest seat",64.87f,146f),("south bay",58.5f,144.8f),("new stair foot",58.5f,140.6f),("east rest path",58.5f,135.2f),("E1 toe again",48f,135.2f),("south slope again",48f,139.4f),("bell stop",48.4f,148f),("north opening",48f,155.5f),("westward exit",40f,155.5f),("return to axis",40f,142f)}){
     var eastLeg=Move(label,xx,yy);while(eastLeg.MoveNext())yield return eastLeg.Current;
     app.RefreshInteraction();
     if(label=="east seat")Check(!app.NearBell&&actor.transform.position.y>.15f,"seat clear of bell action");
     if(label=="rest seat")Check(actor.transform.position.y>.44f,"rest deck reached on integrated route");
     if(label=="bell stop"){int n=app.InteractionCount;app.Interact();Check(app.InteractionCount==n+1,"bell used on continuous site walk");}
    }
   }
   if(name=="new guest door"||name=="new staff door")Check(actor.transform.position.y>.44f,name+" reached above courtyard");
   if(name=="UT1 doors")Check(actor.transform.position.y>.44f,"service doorway at plinth height");
   if(name=="main porch"){var h=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshFilter>().Single(o=>o.name=="Facade__Honey"&&o.GetComponent<MeshRenderer>().enabled);Check(h.sharedMesh.name=="Honey porch boards","v44 honey porch batch");}
   if(name=="main porch")Check(actor.transform.position.y>3.6f,"Main hall reached");
   if(name=="rear closed"){var shot=Picture("north-deck",S(-12,198.9f,5.265f),S(1,199.65f,4.6f));while(shot.MoveNext())yield return shot.Current;}
   if(name=="pond"){var ready=WaitFor(()=>pond.Bound,"Lotus detail still streams");while(ready.MoveNext())yield return ready.Current;}
  }
  var exit=WaitFor(()=>!west.Bound&&!UnityEngine.SceneManagement.SceneManager.GetSceneByName(WestBayStream.Detail).isLoaded,"W1 released at gate");while(exit.MoveNext())yield return exit.Current;
  actor.enabled=false;actor.transform.position=S(-56.9f,110,.51f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();motor.SetIntent(Vector2.left,0);
  for(int j=0;j<100;j++)motor.Tick(1f/60);Check(actor.transform.position.x> -57.9f&&actor.transform.position.x< -57.15f,"bronze blocks motor "+actor.transform.position);
  File.WriteAllLines(Dest("Reports","circuit.csv"),rows);File.WriteAllLines(Dest("Reports","circuit.txt"),checks);
  // Independent return traverse starts at the north junction after the original G1 circuit.
  var back=new List<string>{"station,x,site_y,foot,walk_m,W1_bound,NT1_bound,W1_loads,W1_drops"};
  actor.enabled=false;actor.transform.position=S(-47.83f,162,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
  var backReady=WaitFor(()=>west.Bound,"gallery available on return from WJ1");while(backReady.MoveNext())yield return backReady.Current;
  float backStart=dist;
  foreach(var (label,yy) in new[]{("WJ1 return",159f),("north end",154f),("towards court",145.3f),("bench",135.5f),("cross W1",122.5f),("pond end",108f),("bell path",103f)}){
   var step=Move(label,-48,yy);while(step.MoveNext())yield return step.Current;back.Add(rows[rows.Count-1]);
   if(label=="towards court"){var eye=actor.transform.position+Vector3.up*1.615f;var view=Picture("outlook-to-main",eye,S(-20.1f,171.6f,9.8f));while(view.MoveNext())yield return view.Current;}
  }
  Check(dist-backStart>58f&&dist-backStart<60f,"west return distance "+(dist-backStart).ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
  File.WriteAllLines(Dest("Reports","return.csv"),back);File.WriteAllLines(Dest("Reports","circuit.txt"),checks);

 }
}
