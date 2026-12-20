using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Profiling;
using VanTu.MP1;
using VanTu.UX00R02B;

// One real-time journey through the existing motor/router. No actor placement, direct
// controller.Move, forced detail residency, disabled avatar or staged camera renders.
[InitializeOnLoad] public static class MP1IntegratedVisit {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/",Key="mp1.integrated.visit";
 static IEnumerator task;static int frame;static double deadline;static UXApp app;static MP1Journey journey;
 static RenderTexture rt;static string phase,leg="spawn";static float started,length,nextSample;static Vector3 previous;
 static readonly List<string> trail=new(),checks=new(),events=new(),stats=new();static int finger=2000;
 static ProfilerRecorder cpu,gpu;
 public static void Alpha()=>Begin("alpha");public static void Before()=>Begin("before");public static void After()=>Begin("after");public static void Final()=>Begin("final");public static void Diagnostic()=>Begin("diagnostic");
 static bool Revised=>phase=="after"||phase=="final"||phase=="alpha";
 static MP1IntegratedVisit(){EditorApplication.update+=Tick;}
 static void Begin(string stage){
  string profile=Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH"),store=Environment.GetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH");
  if(string.IsNullOrEmpty(profile)||File.Exists(profile)||string.IsNullOrEmpty(store)||File.Exists(store))throw new Exception("Fresh owned profile/journey fixtures required");
  CharacterProfile.TryCreate("Khách tham quan",CharacterProfile.Female,"tied","linen",out var p);File.WriteAllText(profile,JsonUtility.ToJson(p));
  EditorSceneManager.OpenScene("Assets/GableApproach/MP1Visit.unity");SessionState.SetString(Key,stage);EditorApplication.EnterPlaymode();
 }
 static void Tick(){
  if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{
   if(task==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready||app.EntryGate)return;journey=app.GetComponent<MP1Journey>();if(!journey||!journey.Initialized)return;phase=SessionState.GetString(Key,"");task=Visit();deadline=EditorApplication.timeSinceStartup+450;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Continuous journey deadline exceeded");
   if(!task.MoveNext()){Flush();SessionState.EraseString(Key);EditorApplication.Exit(0);}
  }catch(Exception e){checks.Add("FAIL "+e);Flush();Debug.LogException(e);SessionState.EraseString(Key);EditorApplication.Exit(8);}
 }
 static string F(FormattableString s)=>s.ToString(System.Globalization.CultureInfo.InvariantCulture);
 static void Flush(){File.WriteAllLines(Root+"integrated-"+phase+"-route.csv",trail);File.WriteAllLines(Root+"integrated-"+phase+"-checks.txt",checks);File.WriteAllLines(Root+"integrated-"+phase+"-events.csv",events);File.WriteAllLines(Root+"integrated-"+phase+"-load.csv",stats);}
 static void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);Flush();if(!ok)throw new Exception(message);}
 static void Note(string text){events.Add(F($"{Time.unscaledTime-started:F3},{leg},{text}"));Flush();}
 static void Sample(){
  var p=app.actor.transform.position;float d=Vector2.Distance(new(previous.x,previous.z),new(p.x,p.z));length+=d;previous=p;
  if(d>.5f)throw new Exception("Unexpected actor discontinuity "+d);
  if(p.y<-.15f||p.y>5.5f)throw new Exception("Unexpected actor height "+p);
  if(Time.unscaledTime<nextSample)return;nextSample=Time.unscaledTime+.2f;
  var c=app.view.transform.position;
  trail.Add(F($"{Time.unscaledTime-started:F3},{leg},{p.x:F4},{p.z+148:F4},{p.y:F4},{length:F3},{app.actor.isGrounded},{c.x:F3},{c.z+148:F3},{c.y:F3},{app.Follow.ActualDistance:F3}"));
  stats.Add(F($"{Time.unscaledTime-started:F3},{leg},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles},{(cpu.Valid?cpu.LastValue:-1)},{(gpu.Valid?gpu.LastValue:-1)},{SceneManager.sceneCount},{UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()}"));
 }
 static IEnumerator Wait(float seconds){float end=Time.unscaledTime+seconds;while(Time.unscaledTime<end){yield return null;Sample();}}
 static IEnumerator Walk(float x,float site,string name=null){
  leg=name??F($"walk-{x:F1}-{site:F1}");Vector2 target=new(x,site-148);float began=Time.unscaledTime,nearest=float.MaxValue,lastProgress=began;
  int id=++finger;var origin=new Vector2(app.MoveRegion.xMin+app.MoveRegion.width*.4f,app.Usable.yMin+app.Usable.height*.26f);
  app.Router.Begin(id,origin);Check(app.Router.Role(id)==PointerRole.Move,"Joystick owns walking input: "+leg);
  while(true){
   var p=app.actor.transform.position;Vector2 delta=target-new Vector2(p.x,p.z);float distance=delta.magnitude;
   if(distance<.12f)break;
   if(distance<nearest-.04f){nearest=distance;lastProgress=Time.unscaledTime;}
   if(Time.unscaledTime-lastProgress>4||Time.unscaledTime-began>65){Capture("blocked-"+leg);throw new Exception(F($"Route blocked at {p}, target {x}/{site}, residual {distance}, leg {leg}"));}
   float yaw=Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg;app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,yaw)*Mathf.Min(1,Time.unscaledDeltaTime*3);
   var local=Quaternion.Euler(0,-app.Follow.ViewYaw,0)*new Vector3(delta.x,0,delta.y).normalized;
   float intent=Mathf.Clamp(distance/(app.Prefs.movementSpeed*.15f),.18f,1);float raw=app.Router.DeadZone+(1-app.Router.DeadZone)*intent;
   app.Router.Drag(id,origin+new Vector2(local.x,local.z)*app.Router.Radius*raw);app.Router.Flush();
   yield return null;Sample();
  }
  app.Router.End(id,origin,true);app.Motor.HardStop();Note(F($"arrived x={app.actor.transform.position.x:F3} site={app.actor.transform.position.z+148:F3} foot={app.actor.transform.position.y:F3}"));
 }
 static IEnumerator Face(float yaw,float pitch=13,float seconds=1){app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,yaw);app.Follow.Pitch=pitch;var w=Wait(seconds);while(w.MoveNext())yield return null;}
 static void Capture(string name){
  var old=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();
  File.WriteAllBytes(Root+"Views/integrated-"+phase+"-"+name+".png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);RenderTexture.active=old;Note("capture "+name);
 }
 static IEnumerator Card(int index,string name){
  journey.RefreshNearest();Check(journey.Nearest==index&&!journey.PanelOpen,"Optional proximity at "+name);
  var wait=Wait(.3f);while(wait.MoveNext())yield return null;Check(journey.Buttons.ContainsKey("info"),"Small information hint at "+name);Capture(name);
  var p=app.actor.transform.position;journey.Buttons["info"].onClick.Invoke();wait=Wait(.25f);while(wait.MoveNext())yield return null;
  Check(journey.PanelOpen&&app.ExplorationOpen,"Explicit card opens "+name);Capture(name+"-card");journey.Buttons["close"].onClick.Invoke();
  Check(!journey.PanelOpen&&!app.ExplorationOpen&&app.Router.Value==Vector2.zero&&Vector3.Distance(p,app.actor.transform.position)<.02f,"Close restores input without actor movement "+name);
 }
 static T Private<T>(object obj,string field)=>(T)obj.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
 static IEnumerator Bell(){
  app.RefreshInteraction();Check(app.NearBell,"Existing east gallery bell reached continuously");var wait=Face(90,0);while(wait.MoveNext())yield return null;Capture("bell-ready");
  var audio=Private<AudioSource>(journey,"bellVoice");int count=app.InteractionCount;
  app.Hud.Buttons["interact"].onClick.Invoke();
  if(Revised){app.Interact();Check(app.InteractionCount==count+1,"Same-frame duplicate strike is rejected");}
  wait=Wait(.65f);while(wait.MoveNext())yield return null;
  Note($"bell first countDelta={app.InteractionCount-count} playing={audio.isPlaying} focus={Private<bool>(journey,"focused")} appFocus={Application.isFocused} listenerPause={AudioListener.pause} clip={audio.clip.loadState}");
  Check(app.InteractionCount==count+1&&audio.isPlaying,"Bell first strike has audio");float first=audio.time;Capture("bell-strike");
  app.Hud.Buttons["interact"].onClick.Invoke();wait=Wait(.2f);while(wait.MoveNext())yield return null;
  Note(F($"bell second countDelta={app.InteractionCount-count} firstAudio={first:F3} secondAudio={audio.time:F3} playing={audio.isPlaying}"));
  if(!Revised)checks.Add("OBSERVE second strike accepted="+(app.InteractionCount==count+2)+" audio restarted="+(audio.time<first));
  else {
   Check(app.InteractionCount==count+1&&audio.time>first,"Cooldown preserves the first resonance without a silent visual retrigger");
   var button=app.Hud.Buttons["interact"];var rect=button.GetComponent<RectTransform>();var pixel=(Vector2)RectTransformUtility.WorldToScreenPoint(app.view,rect.TransformPoint(rect.rect.center));
   var pivot=(Vector2)RectTransformUtility.WorldToScreenPoint(app.view,button.transform.position);
   Note($"bell UI interactable={button.interactable} centerHit={app.Hud.HitTest(pixel)} pivotHit={app.Hud.HitTest(pivot)} center={pixel} pivot={pivot} dock={app.Hud.DockRect}");
   Check(!button.interactable&&app.Hud.HitTest(pixel),"Cooling bell button stays a blocked UI hit region");
   int id=++finger;app.Router.Begin(id,pixel);app.Router.Drag(id,pixel+Vector2.right*80);Check(app.Router.Role(id)==PointerRole.UI&&app.Router.Value==Vector2.zero,"Touching cooling button cannot leak into walk/look");app.Router.End(id,pixel,true);
  }
  wait=Wait(4.1f);while(wait.MoveNext())yield return null;app.Hud.Buttons["interact"].onClick.Invoke();wait=Wait(.2f);while(wait.MoveNext())yield return null;
  Check(audio.isPlaying&&audio.time<.5f,"Bell can strike again after resonance interval");
  app.OpenSettings();wait=Wait(.2f);while(wait.MoveNext())yield return null;int before=app.InteractionCount;app.Interact();Check(app.InteractionCount==before,"Settings blocks bell");app.CloseSettings();
  if(Revised){
   journey.ToggleSound();Check(!audio.isPlaying,"Sound setting stops current bell");wait=Wait(4.5f);while(wait.MoveNext())yield return null;before=app.InteractionCount;app.Interact();wait=Wait(.2f);while(wait.MoveNext())yield return null;
   Check(app.InteractionCount==before+1&&!audio.isPlaying,"Muted interaction retains visual response without audio");journey.ToggleSound();wait=Wait(.3f);while(wait.MoveNext())yield return null;Check(!audio.isPlaying,"Unmute does not replay a past strike");
   journey.SendMessage("OnApplicationFocus",false);Check(!audio.isPlaying,"Focus loss stops bell");journey.SendMessage("OnApplicationFocus",true);
  }
 }
 static IEnumerator Visit(){
  started=Time.unscaledTime;previous=app.actor.transform.position;
  Check(Vector2.Distance(new(previous.x,previous.z),new Vector2(0,4-148))<.2f,"Natural main scene spawn; no actor resets");
  app.TestMode=true;app.Prefs=new Preferences{locale="vi",movementSpeed=4.8f,hud=true};app.L.Locale="vi";
  // Settings are redirected to owned temp before any callback can persist them.
  app.Store=new SettingsStore(Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH")+".settings");
  journey.State.sound=true;journey.State.guide=true;string originalState=JsonUtility.ToJson(journey.State);
  app.OverrideViewport(1280,720,new Rect(0,0,1280,720));rt=RenderTexture.GetTemporary(1280,720,24);app.view.targetTexture=rt;app.view.enabled=true;
  ShaderUtil.allowAsyncCompilation=false;cpu=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);gpu=ProfilerRecorder.StartNew(ProfilerCategory.Render,"GPU Frame Time",1);
  trail.Add("seconds,leg,x,site,foot,distance_m,grounded,camera_x,camera_site,camera_y,boom_m");events.Add("seconds,leg,event");stats.Add("seconds,leg,draw_calls,setpass,triangles,main_thread_ns,gpu_ns,scenes,allocated_bytes");
  SceneManager.sceneLoaded+=(s,m)=>Note("loaded "+s.name);SceneManager.sceneUnloaded+=s=>Note("unloaded "+s.name);
  Note($"initial audio focus={Private<bool>(journey,"focused")} appFocus={Application.isFocused} batch={Application.isBatchMode}");
  // Batch Editor is not a foreground game window. Simulate the foreground lifecycle
  // callback explicitly, as in prior audio checks; do not change the runtime policy.
  journey.SendMessage("OnApplicationFocus",true);Note("audio foreground lifecycle simulated for this batch run");
  if(phase=="alpha"){
   var sources=journey.GetComponentsInChildren<AudioSource>().Select(a=>a.name).OrderBy(n=>n).ToArray();
   Check(sources.SequenceEqual(new[]{"Bell response","Garden birds","Garden breeze"}),"Only approved ambience and bell sources are present");
  }
  if(phase=="diagnostic"){
   foreach(var p in new[]{new Vector2(0,40),new Vector2(40,40),new Vector2(40,136),new Vector2(48,136),new Vector2(48,139.4f),new Vector2(48.4f,148)}){var step=Walk(p.x,p.y);while(step.MoveNext())yield return null;}
   var bell=Bell();while(bell.MoveNext())yield return null;Note("DIAGNOSTIC COMPLETE; short arrival only; not whole-site circuit");yield break;
  }
  var sequence=new List<IEnumerator>();void W(float x,float y,string n=null)=>sequence.Add(Walk(x,y,n));void C(int i,string n)=>sequence.Add(Card(i,n));
  W(0,11.5f,"tam-quan");C(0,"gate");W(-30,11.5f);W(-30,28.7f);W(-53.95f,28.7f);W(-54.18f,26.42f,"map-desk");sequence.Add(Map());C(1,"welcome");
  W(-54.05f,30);W(-65.5f,30.15f);W(-65.5f,40);W(-40,40);W(-40,80,"lotus-bank");C(2,"lotus");
  W(-40,92);W(-59,92);W(-59,102);W(-59,105.45f,"bell-pavilion-stairs");W(-57.4f,105.6f);W(-57.4f,110,"bell-pavilion");sequence.Add(View("pavilion",0));W(-57.4f,113.4f);W(-60.85f,113.4f);W(-60.85f,106.3f);W(-59,105.45f);W(-59,102);
  W(-48,99);W(-48,110);W(-48,122);W(-48,130.5f,"west-gallery");C(3,"gallery");W(-48,145.4f);W(-53.15f,145.4f);W(-56.3f,145.4f);W(-58.5f,147.8f,"west-rest");sequence.Add(View("west-rest",180));
  W(-58.15f,144.3f);W(-58.15f,140.1f);W(-66,140.1f);W(-66,135.7f);W(-53.15f,135.7f);W(-53.15f,145.4f);W(-48,145.4f);W(-48,157.9f);
  for(int k=1;k<=24;k++){float t=k/24f,s=t*t*t*(10+t*(-15+6*t));W(-48+8*s,158+18*t,"west-connector-"+k);}W(-40,180);W(-40,190);
  for(int k=1;k<=16;k++){var p=Lane(-1,k/16f);W(p.x,p.y,"northwest-lane-"+k);}W(0,213,"rear-court");C(5,"court");
  W(0,221.8f);W(0,225.4f,"north-porch");sequence.Add(View("north-porch",180));W(0,221.8f);W(14.3f,221);W(14.3f,223.82f);W(6.3f,223.82f,"north-ramp-up");W(14.3f,223.82f,"north-ramp-down");W(15,213);
  for(int k=1;k<=16;k++){var p=Lane(1,1-k/16f);W(p.x,p.y,"northeast-lane-"+k);}W(40,142);W(40,136);W(48,136);W(48,140.65f);W(51,145.4f);W(56.8f,145.4f);W(64.87f,146,"east-rest");sequence.Add(View("east-rest",-90));
  W(58.5f,144.8f);W(58.5f,140.6f);W(58.5f,135.2f);W(48,135.2f);W(48,139.4f);W(48.4f,148,"east-bell");sequence.Add(Bell());W(48,155.5f);W(40,155.5f);W(40,142);W(0,142);
  W(0,172.6f,"main-stair-ascent");sequence.Add(View("main-porch",0));W(0,181.5f,"main-hall");C(4,"hall");
  if(phase=="alpha"){
   sequence.Add(AlphaView("interior-axis",0,-5));
   W(0,192,"interior-main-bay");sequence.Add(AlphaView("rear-bay",0,0));
   W(14,192);W(21,192);W(21,181.1f,"interior-east");sequence.Add(AlphaView("east-aisle",-20,-12));
   W(14,181.1f);W(14,191.5f);W(-14,191.5f);W(-21,191.5f);W(-21,181.1f,"interior-west");
   sequence.Add(AlphaView("west-aisle",25,-12));W(-14,181.1f);W(0,181.1f);
   sequence.Add(AlphaView("roof-rise",0,-46));W(0,194.3f,"interior-before-podium");W(0,181.5f);
  }else{W(14,181.5f);W(14,190.8f);W(-14,190.8f);W(-14,181.5f);W(0,181.5f);}
  W(0,167.9f);W(0,142,"main-stair-descent");
  W(0,40,"axis-return");W(0,11.5f);W(0,4,"gate-return");sequence.Add(View("return",0));
  foreach(var step in sequence)while(step.MoveNext())yield return null;
  Check(JsonUtility.ToJson(journey.State)==originalState,"Free exploration does not mutate legacy journey progress");
  foreach(var s in UnityEngine.Object.FindObjectsByType<WestBayStream>(FindObjectsSortMode.None))Note($"W1 loads={s.Loads} drops={s.Drops} bound={s.Bound}");
  foreach(var s in UnityEngine.Object.FindObjectsByType<NorthHallResidency>(FindObjectsSortMode.None))Note($"NT1 loads={s.Loads} drops={s.Drops} bound={s.Bound}");
  foreach(var s in UnityEngine.Object.FindObjectsByType<EastHallStream>(FindObjectsSortMode.None))Note($"D2 loads={s.loads} drops={s.releases} bound={s.Bound}");
  foreach(var s in UnityEngine.Object.FindObjectsByType<PondResidency>(FindObjectsSortMode.None))Note($"pond loads={s.loads} drops={s.releases} bound={s.Bound}");
  Note(F($"COMPLETE distance={length:F3} elapsed={Time.unscaledTime-started:F3} actor_resets=0"));cpu.Dispose();gpu.Dispose();app.view.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
 static IEnumerator AlphaView(string name,float yaw,float pitch){
  var wait=Face(yaw,pitch,1.1f);while(wait.MoveNext())yield return null;
  Capture(name+"-after");
  var restore=MP1AlphaLighting.RestoreBaselineForCapture();
  try {wait=Wait(.25f);while(wait.MoveNext())yield return null;Capture(name+"-before");}
  finally {restore();}
  wait=Wait(.25f);while(wait.MoveNext())yield return null;
 }
 static Vector2 Lane(int sign,float t){float u=1-t;return new Vector2(sign*(40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t),190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t);}
 static IEnumerator View(string name,float yaw){var f=Face(yaw);while(f.MoveNext())yield return null;Capture(name);}
 static IEnumerator Map(){
  // Orbit and zoom through the existing follow-camera parameters; no transform override.
  float original=app.Follow.ZoomGoal;app.Follow.Pinch(2000,720);var face=Face(-90,0,1.5f);while(face.MoveNext())yield return null;Capture("map-read");
  var point=app.view.WorldToScreenPoint(MP1MapReader.Point(2));Check(point.z>0&&app.Usable.Contains(point),"Map marker visible from continuous walking position");
  int id=++finger;app.Router.Begin(id,point);app.Router.End(id,point);Check(journey.PanelOpen,"Physical map tap opens existing optional card");var wait=Wait(.3f);while(wait.MoveNext())yield return null;Capture("map-card");journey.Buttons["close"].onClick.Invoke();
  app.Follow.Pinch(-original*720/(app.actor.GetComponent<R32ViewSettings>().farDistance*1.7f),720);face=Face(0,13,1.5f);while(face.MoveNext())yield return null;
 }
}
