using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.MP1;
using VanTu.UX00R02B;

[InitializeOnLoad] public static partial class MP1NorthProduction {
 const string Main="Assets/GableApproach/MP1Visit.unity",Root="D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/",Key="mp1.north.map",WorldName="MP1 | north garden continuation";
 static IEnumerator task;static int frame;static double deadline;
 static MP1NorthProduction(){EditorApplication.update+=Tick;}
 public static void Before()=>Begin("before");
 public static void After()=>Begin("after");
 
 static void Begin(string phase){string profile=Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");if(string.IsNullOrEmpty(profile)||File.Exists(profile))throw new Exception("Fresh owned fixture required");CharacterProfile.TryCreate("Khách tham quan",CharacterProfile.Female,"tied","linen",out var p);File.WriteAllText(profile,JsonUtility.ToJson(p));EditorSceneManager.OpenScene(Main);SessionState.SetString(Key,phase);EditorApplication.EnterPlaymode();}
 static void Tick(){if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready||a.EntryGate)return;task=Review(a);deadline=EditorApplication.timeSinceStartup+420;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("World review timeout");if(!task.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseString(Key);EditorApplication.Exit(8);}}
 static Vector3 S(float x,float site,float h=1.65f)=>new(x,h,site-148);
 static readonly (string id,Vector3 eye,Vector3 aim)[] Stations={
 ("nw-lane",S(-82,208),S(-74,218,2)),("nw-garden",S(-44,207),S(-64,214,2)),
 ("ne-garden",S(44,208),S(64,214,2)),("ne-lane",S(82,208),S(75,218,2)),
 ("north-west",S(-55,233),S(-76,229,2)),("north-east",S(55,233),S(76,229,2)),
 ("hall-return",S(0,224,2.1f),S(0,180,9)),("map",S(-53.8f,26.4f,2.25f),S(-55.45f,26.4f,2.12f))};
 static void Capture(Camera c,string name,bool portrait=false){int w=portrait?810:1440,h=portrait?1440:810;var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;c.targetTexture=rt;c.aspect=(float)w/h;c.fieldOfView=portrait?67:58;
  var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,request);RenderPipeline.SubmitRenderRequest(c,request);RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Root+"Views/north-map-"+name+".png",tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);RenderTexture.active=prev;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
 static IEnumerator Review(UXApp app){for(int i=0;i<30;i++)yield return null;string phase=SessionState.GetString(Key,"");var pipeline=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=pipeline;app.GetComponent<MP1Journey>().enabled=false;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;var c=app.view;c.enabled=false;ShaderUtil.allowAsyncCompilation=false;Shader.SetGlobalFloat("_VT_GardenReview",1);Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var stats=new List<string>{"station,mode,sample,draw_calls,setpass,triangles,render_submit_ms,main_thread_ns,main_thread_valid,gpu_ns,gpu_valid"};var world=GameObject.Find(WorldName);
  foreach(var station in Stations){c.transform.position=station.eye;c.transform.LookAt(station.aim);for(int i=0;i<55;i++)yield return null;Capture(c,phase+"-"+station.id);if(station.id=="map"||station.id=="nw-garden"||station.id=="hall-return")Capture(c,phase+"-"+station.id+"-P",true);
   if(phase=="after"&&new[]{"nw-garden","ne-garden","hall-return","map"}.Contains(station.id)){
    var rt=RenderTexture.GetTemporary(1280,720,24);c.targetTexture=rt;c.aspect=1280f/720;c.fieldOfView=58;using var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);using var gpu=ProfilerRecorder.StartNew(ProfilerCategory.Render,"GPU Frame Time",1);
    c.enabled=true;foreach(bool active in new[]{false,true}){world.SetActive(active);for(int i=0;i<32;i++){yield return null;if(i>=16)stats.Add(FormattableString.Invariant($"{station.id},{(active?"added":"baseline")},{i-16},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles},-1,{(main.Valid?main.LastValue:-1)},{main.Valid},{(gpu.Valid?gpu.LastValue:-1)},{gpu.Valid}"));}}c.enabled=false;
    world.SetActive(true);c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);File.WriteAllLines(Root+"north-map-editor-frame-load.csv",stats);
   }
  }
  if(phase=="after"){var check=CheckNewWork(app);while(check.MoveNext())yield return check.Current;}
  File.WriteAllText(Root+"north-map-"+phase+"-complete.txt","Player-eye gallery complete. Editor only; no APK build.\n");
 }
}
