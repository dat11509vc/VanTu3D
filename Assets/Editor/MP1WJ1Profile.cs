using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEditor.Profiling;
using Unity.Profiling;
using VanTu.MP1;
using VanTu.UX00R02B;
using Debug=UnityEngine.Debug;

// Focused diagnosis only. Two local passes, not a repeat of the accepted site circuit.
[InitializeOnLoad] public static class MP1WJ1Profile {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/",Key="mp1.wj1.profile";
 static readonly ProfilerMarker StepMarker=new("MP1.WJ1Probe.Step"),ReadMarker=new("MP1.WJ1Probe.ReadProfiler");
 static IEnumerator job;static UXApp app;static RenderTexture rt;static int lastTick,lastProfiler=-1,dumps;static bool oldEnabled,oldEditor;
 static double deadline;static string phase="setup";static float started;static int finger=5000;
 static readonly List<string> frames=new(5000),samples=new(40000),route=new(5000),events=new(100);
 static ProfilerRecorder cpu,gc;
 static MP1WJ1Profile(){EditorApplication.update+=Tick;}
 static string F(FormattableString s)=>s.ToString(System.Globalization.CultureInfo.InvariantCulture);
 static string Q(string s)=>"\""+s.Replace("\"","\"\"")+"\"";
 public static void Run(){
  string profile=Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");if(string.IsNullOrEmpty(profile)||File.Exists(profile))throw new Exception("Fresh owned profile fixture required");
  CharacterProfile.TryCreate("Khách tham quan",CharacterProfile.Female,"tied","linen",out var p);File.WriteAllText(profile,JsonUtility.ToJson(p));
  EditorSceneManager.OpenScene("Assets/GableApproach/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||lastTick==Time.frameCount)return;lastTick=Time.frameCount;
  try{
   if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready||app.EntryGate||!app.GetComponent<MP1Journey>().Initialized)return;job=Study();deadline=EditorApplication.timeSinceStartup+140;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Bounded WJ1 diagnosis timed out");
   bool more;using(StepMarker.Auto())more=job.MoveNext();
   if(phase!="setup"&&phase!="done"){using(ReadMarker.Auto())ReadFrames();var p=app.actor.transform.position;route.Add(F($"{Time.frameCount},{ProfilerDriver.lastFrameIndex},{Time.unscaledTime-started:F5},{phase},{p.x:F5},{p.z+148:F5},{(cpu.Valid?cpu.LastValue:-1)},{(gc.Valid?gc.LastValue:-1)},{GC.CollectionCount(0)},{GC.CollectionCount(1)},{GC.CollectionCount(2)},{SceneManager.sceneCount}"));}
   if(!more){Finish();SessionState.EraseBool(Key);EditorApplication.Exit(0);}
  }catch(Exception e){events.Add(Q(e.ToString()));Finish();Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(8);}
 }
 static void ReadFrames(){
  int end=ProfilerDriver.lastFrameIndex;
  for(int f=Mathf.Max(lastProfiler+1,ProfilerDriver.firstFrameIndex);f<=end;f++){
   using var v=ProfilerDriver.GetRawFrameDataView(f,0);if(!v.valid)continue;
   frames.Add(F($"{f},{phase},{Time.frameCount},{Time.unscaledTime-started:F5},{v.frameTimeMs:F5},{v.sampleCount},{Q(v.threadName)}"));
   if(v.frameTimeMs<35||dumps>=16)continue;dumps++;
   for(int thread=0;thread<64;thread++){
    using var data=ProfilerDriver.GetRawFrameDataView(f,thread);if(!data.valid)break;
    if(data.threadName!="Main Thread"&&data.threadName!="Render Thread")continue;
    var parents=new Stack<(int end,string path)>();
    for(int i=0;i<data.sampleCount;i++){
     while(parents.Count>0&&i>parents.Peek().end)parents.Pop();
     string name=data.GetSampleName(i),path=(parents.Count>0?parents.Peek().path+"/":"")+name;
     int children=data.GetSampleChildrenCount(i);double duration=data.GetSampleTimeMs(i),self=duration;int child=i+1;
     for(int k=0;k<children;k++){self-=data.GetSampleTimeMs(child);child+=1+data.GetSampleChildrenCountRecursive(child);}
     if(duration>=.05)samples.Add(F($"{f},{phase},{Q(data.threadName)},{i},{data.GetSampleStartTimeMs(i):F6},{duration:F6},{Math.Max(0,self):F6},{Q(path)}"));
     if(children>0)parents.Push((i+data.GetSampleChildrenCountRecursive(i),path));
    }
   }
  }
  lastProfiler=end;
 }
 static void Event(string text)=>events.Add(F($"{Time.unscaledTime-started:F5},{Time.frameCount},{ProfilerDriver.lastFrameIndex},{phase},{Q(text)}"));
 static IEnumerator Wait(float s){float end=Time.unscaledTime+s;while(Time.unscaledTime<end)yield return null;}
 static IEnumerator Walk(float x,float site){
  Vector2 target=new(x,site-148);int id=++finger;var origin=new Vector2(app.MoveRegion.xMin+app.MoveRegion.width*.4f,app.Usable.yMin+app.Usable.height*.26f);app.Router.Begin(id,origin);
  if(app.Router.Role(id)!=PointerRole.Move)throw new Exception("Probe input ownership");float since=Time.unscaledTime;
  while(true){var p=app.actor.transform.position;Vector2 d=target-new Vector2(p.x,p.z);if(d.magnitude<.12f)break;if(Time.unscaledTime-since>20)throw new Exception("Probe segment blocked");
   float yaw=Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg;app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,yaw)*Mathf.Min(1,Time.unscaledDeltaTime*3);
   var local=Quaternion.Euler(0,-app.Follow.ViewYaw,0)*new Vector3(d.x,0,d.y).normalized;float strength=Mathf.Clamp(d.magnitude/(4.8f*.15f),.18f,1),raw=app.Router.DeadZone+(1-app.Router.DeadZone)*strength;
   app.Router.Drag(id,origin+new Vector2(local.x,local.z)*app.Router.Radius*raw);app.Router.Flush();yield return null;
  }
  app.Router.End(id,origin,true);Event(F($"arrived {x:F4}/{site:F4}"));
 }
 static void Place(){app.Router.Cancel("local diagnostic placement");app.actor.enabled=false;app.actor.transform.position=new Vector3(-48,.185f,145.4f-148);app.actor.enabled=true;app.Motor.HardStop();Physics.SyncTransforms();app.Follow.Yaw=0;app.Follow.Pitch=13;}
 static IEnumerator Study(){
  frames.Add("profiler_frame,phase,read_at_game_frame,read_at_seconds,frame_ms,sample_count,thread");samples.Add("profiler_frame,phase,thread,index,start_ms,inclusive_ms,self_ms,path");route.Add("game_frame,last_profiler_frame,seconds,phase,x,site,main_recorder_ns,gc_alloc_bytes,gc0,gc1,gc2,scene_count");events.Add("seconds,game_frame,profiler_frame,phase,event");started=Time.unscaledTime;
  app.TestMode=true;app.Prefs=new Preferences{locale="vi",movementSpeed=4.8f,hud=true};app.L.Locale="vi";app.Store=new SettingsStore(Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH")+".settings");app.OverrideViewport(1280,720,new Rect(0,0,1280,720));
  var j=app.GetComponent<MP1Journey>();j.SendMessage("OnApplicationFocus",true);rt=RenderTexture.GetTemporary(1280,720,24);app.view.targetTexture=rt;ShaderUtil.allowAsyncCompilation=false;
  SceneManager.sceneLoaded+=(s,m)=>Event("loaded "+s.name);SceneManager.sceneUnloaded+=s=>Event("unloaded "+s.name);
  oldEnabled=ProfilerDriver.enabled;oldEditor=ProfilerDriver.profileEditor;ProfilerDriver.ClearAllFrames();ProfilerDriver.profileEditor=true;ProfilerDriver.enabled=true;
  cpu=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1);
  Event("CPU+Editor profiler; no screenshots or disk flush inside measurement; renderer active; one initial placement per local pass");
  foreach(string pass in new[]{"cold","warm"}){
   phase="settle-"+pass;Place();var wait=Wait(5);while(wait.MoveNext())yield return null;
   phase=pass;dumps=0;Event("begin local path");var w=Walk(-48,157.9f);while(w.MoveNext())yield return null;
   for(int k=1;k<=24;k++){float t=k/24f,s=t*t*t*(10+t*(-15+6*t));w=Walk(-48+8*s,158+18*t);while(w.MoveNext())yield return null;}
   w=Walk(-40,180);while(w.MoveNext())yield return null;w=Walk(-40,190);while(w.MoveNext())yield return null;wait=Wait(1);while(wait.MoveNext())yield return null;Event("end local path");
  }
  phase="done";
 }
 static void Finish(){
  ProfilerDriver.enabled=false;cpu.Dispose();gc.Dispose();
  File.WriteAllLines(Root+"wj1-profiler-frames.csv",frames);File.WriteAllLines(Root+"wj1-profiler-samples.csv",samples);File.WriteAllLines(Root+"wj1-profiler-route.csv",route);File.WriteAllLines(Root+"wj1-profiler-events.csv",events);
  ProfilerDriver.profileEditor=oldEditor;ProfilerDriver.enabled=oldEnabled;if(app&&rt){app.view.targetTexture=null;RenderTexture.ReleaseTemporary(rt);}
 }
}
