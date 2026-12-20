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

[InitializeOnLoad] public static class HorizonViews {
 const string Key="horizon.review";static IEnumerator task;static int frame;static double deadline;
 static HorizonViews(){EditorApplication.update+=Tick;}

 public static void Study()=>Start("study",TowerEditor.Main);
 

 static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseString(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(Environment.GetEnvironmentVariable("VT_POND_HORIZON"),sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=portrait?58:55;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("VT_POND_HORIZON"),"../../../.utmp/NorthCourt-film"));


 static IEnumerator Survey(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Porch eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var root=GameObject.Find(TowerEditor.Module).transform.GetChild(0).gameObject;
  var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;
  var w=GameObject.Find("Pond__Water").GetComponent<MeshRenderer>();var original=w.sharedMaterial;
  var mask=new Material(Shader.Find("Hidden/VTQA/KilnMask"));
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  foreach(var (id,eye,aim) in new[]{("south",S(-60,46),S(-57,96,4)),("west",S(-77,69),S(-32,70,4)),("SW",S(-72,52),S(-45,78,2)),("east",S(-42.3f,69),S(-69,85,2)),("north",S(-61,92),S(-58,51,2)),("lotus",S(-46,58),S(-63,71,.2f))}){
   cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);while(!pond.Bound)yield return null;
   double settle=EditorApplication.timeSinceStartup+1;while(EditorApplication.timeSinceStartup<settle)yield return null;
   foreach(string site in new[]{"v46","A","B"}){
    TowerEditor.SetSite(root,site);for(int j=0;j<5;j++)yield return null;
    foreach(var tex in site=="v46"?new[]{"old","legacy88","v46","white","black"}:new[]{"v46",site}){
     if(tex=="old")w.sharedMaterial=original;
     else if(tex=="white"||tex=="black"){mask.SetColor("_Tint",tex=="white"?Color.white:Color.black);w.sharedMaterial=mask;}
     else w.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(HorizonEditor.Dir+tex+".mat");
     Photo(cam,site+"-"+tex+"-"+id,false);Photo(cam,site+"-"+tex+"-"+id,true);
    }
   }
  }
  Shader.SetGlobalFloat("_VT_PondReviewClock",0);
 }
}
