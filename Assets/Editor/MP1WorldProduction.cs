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

[InitializeOnLoad] public static partial class MP1WorldProduction {
 const string Main="Assets/GableApproach/MP1Visit.unity",Root="D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/",Key="mp1.world.landscape",WorldName="MP1 | layered landscape";
 static IEnumerator task;static int frame;static double deadline;
 static MP1WorldProduction(){EditorApplication.update+=Tick;}
 public static void Before()=>Begin("before");
 public static void After()=>Begin("after");
 public static void FitReview()=>Begin("fit");
 static void Begin(string phase){string profile=Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");if(string.IsNullOrEmpty(profile)||File.Exists(profile))throw new Exception("Fresh owned fixture required");CharacterProfile.TryCreate("Khách tham quan",CharacterProfile.Female,"tied","linen",out var p);File.WriteAllText(profile,JsonUtility.ToJson(p));EditorSceneManager.OpenScene(Main);SessionState.SetString(Key,phase);EditorApplication.EnterPlaymode();}
 static void Tick(){if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready||a.EntryGate)return;task=Review(a);deadline=EditorApplication.timeSinceStartup+420;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("World review timeout");if(!task.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseString(Key);EditorApplication.Exit(8);}}
 static Vector3 S(float x,float site,float h=1.65f)=>new(x,h,site-148);
 static readonly (string id,Vector3 eye,Vector3 aim)[] Stations={
  ("welcome-west",S(-65.5f,40),S(-74,49,2)),("visitor-east",S(66,40),S(74,57,2)),
  ("pond-outer",S(-82,70),S(-86.5f,85,3)),("pond-return",S(-80,92),S(-71,63,1.2f)),
  ("east-rest",S(68,137),S(75,145,2)),("west-rest-north",S(-70,151),S(-74,165,2)),
  ("rear-west",S(-15,213),S(-33,218,2)),("rear-east",S(15,213),S(33,218,2)),
  ("axis-gate",S(0,40),S(0,180,9)),("axis-court",S(0,107),S(0,184,12)),("diagonal",S(30,120),S(0,184,12))};
 static void Capture(Camera c,string name,bool portrait=false){int w=portrait?810:1440,h=portrait?1440:810;var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;c.targetTexture=rt;c.aspect=(float)w/h;c.fieldOfView=portrait?67:58;
  var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,request);RenderPipeline.SubmitRenderRequest(c,request);RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Root+"Views/world-"+name+".png",tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);RenderTexture.active=prev;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
 static IEnumerator Review(UXApp app){for(int i=0;i<30;i++)yield return null;string phase=SessionState.GetString(Key,"");var pipeline=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=pipeline;app.GetComponent<MP1Journey>().enabled=false;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;var c=app.view;c.enabled=false;ShaderUtil.allowAsyncCompilation=false;Shader.SetGlobalFloat("_VT_GardenReview",1);Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var stats=new List<string>{"station,mode,sample,draw_calls,setpass,triangles,render_submit_ms,main_thread_ns,main_thread_valid"};var world=GameObject.Find(WorldName);
  if(phase=="before"){
   var trees=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g=>g.GetLODs().Length>0&&g.GetLODs()[0].renderers.Any(r=>r&&r.name.StartsWith("Grove_"))).Select(g=>g.name+" "+g.transform.position+" nearTriangles="+g.GetLODs()[0].renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));File.WriteAllLines(Root+"world-existing-trees.txt",trees);
  }
  foreach(var station in Stations){c.transform.position=station.eye;c.transform.LookAt(station.aim);for(int i=0;i<55;i++)yield return null;if(phase!="fit"||station.id=="welcome-west"||station.id=="pond-return")Capture(c,phase+"-"+station.id);if(phase!="fit"&&(station.id=="east-rest"||station.id=="rear-west"||station.id=="axis-court"))Capture(c,phase+"-"+station.id+"-P",true);
   if((phase=="after"||phase=="fit")&&new[]{"welcome-west","pond-outer","east-rest","rear-west","axis-court"}.Contains(station.id)){
    var rt=RenderTexture.GetTemporary(1280,720,24);c.targetTexture=rt;c.aspect=1280f/720;c.fieldOfView=58;using var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);
    c.enabled=true;foreach(bool active in new[]{false,true}){world.SetActive(active);for(int i=0;i<32;i++){yield return null;if(i>=16)stats.Add(FormattableString.Invariant($"{station.id},{(active?"added":"baseline")},{i-16},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles},-1,{(main.Valid?main.LastValue:-1)},{main.Valid}"));}}c.enabled=false;
    world.SetActive(true);c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);File.WriteAllLines(Root+"world-editor-frame-load.csv",stats);
   }
  }
  if(phase=="fit"){var check=ValidatePondFit(app);while(check.MoveNext())yield return check.Current;}
  if(phase=="after"){var check=Validate(app);while(check.MoveNext())yield return check.Current;}
  File.WriteAllText(Root+"world-"+phase+"-complete.txt","Player-eye gallery complete. Editor only; no APK build.\n");
 }

}
