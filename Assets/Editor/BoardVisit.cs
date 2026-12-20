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

[InitializeOnLoad] public static class BoardVisit {
 const string Key="boards.visit";static IEnumerator task;static int frame;static double deadline;
 static BoardVisit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(BoardEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(Environment.GetEnvironmentVariable("VT_PORCH_READ"),sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("VT_PORCH_READ"),"../../../.utmp/NorthCourt-film"));


 static IEnumerator Survey(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Porch eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var src=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Facade__Wood"&&f.GetComponent<MeshRenderer>().enabled);
  var flat=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(i=>i.name=="Porch study | planed boards");flat.gameObject.SetActive(true);flat.enabled=false;
  var cut=src.sharedMesh;var renderer=GameObject.Find("Porch study | jointed ceiling boards").GetComponent<MeshRenderer>();var honey=renderer.sharedMaterial;
  var timber=src.GetComponent<MeshRenderer>().sharedMaterial;
  var index=Path.Combine(BoardEditor.Root,"Reports/original-path.txt");
  var original=AssetDatabase.LoadAssetAtPath<Mesh>(File.ReadAllText(index));if(!original)throw new Exception(index);
  var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.SetColor("_BaseColor",Color.magenta);
  var shots=new (string,Vector3,Vector3)[]{("front",S(0,107),S(0,178,13.2f)),("oblique",S(23,140),S(0,178,12)),
   ("atlas",S(-9.4f,168.4f,5.265f),S(0,172.4f,9)),("step-east",S(-7.4f,168.4f,5.265f),S(0,172.4f,9)),("step-west",S(-11.4f,168.4f,5.265f),S(0,172.4f,9)),
   ("axis-portal",S(0,168.4f,5.265f),S(0,172.4f,9)),("through-door",S(0,168.4f,5.265f),S(0,190,6)),
   ("look-up",S(0,165.5f,5.265f),S(0,171,13.2f)),("along-eave",S(-16,168.4f,5.265f),S(5,169.1f,9.7f))};
  foreach(var (id,eye,aim) in shots){
   cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);for(int j=0;j<40;j++)yield return null;
   foreach(string state in new[]{"original","board-wood","board-honey","flat-honey","flat-clean","board-mask"}){
    src.sharedMesh=state=="original"?original:state=="flat-clean"?AssetDatabase.LoadAssetAtPath<Mesh>(BoardEditor.Dir+"Facade verified ledger copy.asset"):cut;flat.enabled=state.StartsWith("flat-");renderer.enabled=state!="original"&&!flat.enabled;
    renderer.sharedMaterial=state=="board-mask"?mark:state=="board-wood"?timber:honey;
    for(int j=0;j<6;j++)yield return null;
    Photo(cam,state+"-"+id,false);Photo(cam,state+"-"+id,true);
   }

  }
 }
}
