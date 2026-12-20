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

[InitializeOnLoad] public static class EastShadeViews {
 const string Key="eastshade.views";static IEnumerator task;static int frame;static double deadline;
 static EastShadeViews(){EditorApplication.update+=Tick;}
 public static void Control()=>Start("v44",PorchBoardsEditor.Main);
 public static void Study()=>Start("study","Assets/EastShadeStudy/MP1Visit.unity");
 
 public static void Product()=>Start("v45",GableApproachEditor.Product);
 static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseString(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(Environment.GetEnvironmentVariable("VT_EAST_SHADE"),sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("VT_EAST_SHADE"),"../../../.utmp/NorthCourt-film"));


 static IEnumerator Survey(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Porch eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var root=GameObject.Find(EastShadeEditor.Module);var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=cam.transform;
  var report=new List<string>{"station,stage,D2_loaded"};
  foreach(var (id,eye,aim) in new[]{
   ("lane",S(40,94),S(51,108,2)),("entry",S(51.4f,99.15f),S(48.7f,106,1.5f)),("seat",S(51.05f,105.8f),S(0,182,14)),
   ("seated",S(51.07708f,106.60558f,1.16f),S(0,182,13)),("to-D2",S(50.2f,104.1f),S(55,120,4.4f)),
   ("back",S(55,114.5f,2.60f),S(46,97,1.55f)),("E1",S(47,109.8f),S(50.4f,101.8f,1.4f)),
   ("court",S(30,120),S(0,182,15)),("axis",S(0,107),S(0,182,15)),("toward-walk",S(55,109.8f),S(48,147,3f))}){
   cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);
   for(int j=0;j<55;j++)yield return null; if(id=="lane")while(!stream.Bound)yield return null;
   foreach(var mode in new[]{"v45","garden"}){
    root.SetActive(mode=="garden");Physics.SyncTransforms();for(int j=0;j<12;j++)yield return null;Photo(cam,mode+"-"+id,false);Photo(cam,mode+"-"+id,true);
    report.Add($"{id},{mode},{stream.Bound}");
   }
  }
  File.WriteAllLines(Dest("Reports","station-stream.csv"),report);
  // Overhead local exposure in a controlled camera. Keep the entire seat and the lights identical.
  cam.orthographic=true;cam.orthographicSize=2.4f;cam.transform.position=S(51.07708f,106.60558f,3);cam.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
  var trees=root.GetComponentsInChildren<LODGroup>();var treeRenderers=trees.SelectMany(t=>t.GetLODs().SelectMany(l=>l.renderers)).Distinct().ToArray();
  foreach(var mode in new[]{"cast","off"}){
   foreach(var t in treeRenderers)t.shadowCastingMode=mode=="cast"?ShadowCastingMode.On:ShadowCastingMode.Off;
   for(int j=0;j<25;j++)yield return null;Photo(cam,"shade-"+mode,false);
  }
 }
}

