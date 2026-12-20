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

[InitializeOnLoad] public static class BoardWalk {
 const string Key="boards.live.walk";static IEnumerator task;static int frame;static double deadline;
 static BoardWalk(){EditorApplication.update+=Tick;}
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
  app.actor.enabled=false;app.actor.transform.position=S(-12,168.42f,3.69f);app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();for(int j=0;j<24;j++)app.Motor.Tick(1f/60);
  string stage=Path.GetFullPath(Path.Combine(BoardEditor.Root,"../../../.utmp/board-walk-43"));Directory.CreateDirectory(stage);
  var rows=new List<string>{"frame,x,site_y,foot,metres,aim_z,leg"};
  var goals=new Vector2[]{new(-7,168.42f),new(0,168.42f),new(0,172.1f),new(0,176)};
  int leg=0,hold=0,frame=0;float distance=0;
  cam.aspect=16f/9;cam.fieldOfView=2*Mathf.Atan(18f/26/cam.aspect)*Mathf.Rad2Deg;
  var rt=new RenderTexture(704,396,24);rt.Create();var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);cam.targetTexture=rt;
  while(hold<12&&frame<300){
   for(int j=0;j<4;j++){
    var p=app.actor.transform.position;
    if(leg<goals.Length){var dir=goals[leg]-new Vector2(p.x,p.z+148);if(dir.magnitude<.055f){leg++;app.Motor.HardStop();}else app.Motor.SetIntent(dir.normalized*.72f,0);}else app.Motor.HardStop();
    app.Motor.Tick(1f/60);var delta=app.actor.transform.position-p;distance+=new Vector2(delta.x,delta.z).magnitude;
   }
   var foot=app.actor.transform.position;var eye=foot+Vector3.up*1.615f;
   float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-9,-2,foot.x)),down=Mathf.SmoothStep(0,1,Mathf.InverseLerp(168.42f,172.1f,foot.z+148));
   var target=Vector3.Lerp(S(0,172.4f,8.6f),S(0,171.0f,11.65f),lift);
   target=Vector3.Lerp(target,S(0,191,6.05f),down);cam.transform.position=eye;cam.transform.LookAt(target);course.Inspect(eye);yield return null;
   foreach(string tag in new[]{"original","boards"}){
    bool isNew=tag=="boards";src.sharedMesh=isNew?cut:original;renderer.enabled=false;flat.enabled=isNew;
    for(int j=0;j<2;j++)RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
    var prev=RenderTexture.active;RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();RenderTexture.active=prev;
    File.WriteAllBytes(Path.Combine(stage,tag+"-"+frame.ToString("D3")+".jpg"),image.EncodeToJPG(95));
   }
   rows.Add(FormattableString.Invariant($"{frame},{foot.x:F4},{foot.z+148:F4},{foot.y:F4},{distance:F3},{target.y:F4},{leg}"));if(leg==goals.Length)hold++;frame++;
  }
  if(hold<12)throw new Exception("did not reach inner threshold "+app.actor.transform.position);
  cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(image);File.WriteAllLines(Dest("Reports","walk.csv"),rows);
 }
}
