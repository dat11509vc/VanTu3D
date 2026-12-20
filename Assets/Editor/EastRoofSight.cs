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

[InitializeOnLoad] public static class EastRoofSight {
 const string Key="gable_approach.sight";static IEnumerator task;static int frame;static double deadline;
 static EastRoofSight(){EditorApplication.update+=Tick;}
 public static void Control()=>Start("v44",PorchBoardsEditor.Main);
 public static void Study()=>Start("study","Assets/GableApproach/Approach.unity");
 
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
 static string Dest(string sub,string name)=>Path.Combine(Environment.GetEnvironmentVariable("VT_GABLE_APPROACH"),sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=portrait?58:55;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("VT_GABLE_APPROACH"),"../../../.utmp/NorthCourt-film"));


 static IEnumerator Survey(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Porch eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var original=new Dictionary<MeshRenderer,Material[]>();var labels=new Dictionary<MeshRenderer,Material[]>();var colors=new Dictionary<Material,Color>();
  foreach(var (name,tier,col) in new[]{("Low","LOWER",Color.red),("Mid","MIDDLE",Color.green),("Top","UPPER",Color.blue)}){
   var shell=GameObject.Find("R35 exterior").transform.Find("Roof"+name+"__Tile").GetComponent<MeshRenderer>();
   foreach(var mr in course.patches.Where(o=>o.name.StartsWith(tier)).Append(shell)){
    original[mr]=mr.sharedMaterials;var arr=mr.sharedMaterials;var mark=new Material(Shader.Find("Hidden/VTQA/KilnMask"));
    colors.Add(mark,col);mark.SetFloat("_Raised",mr==shell?0:1);arr[0]=mark;labels[mr]=arr;
   }
  }
  var historic=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshRenderer>(true).Single(x=>x.name=="RoofLow__Burnt"&&x.enabled);
  var mk=new Material(Shader.Find("Hidden/VTQA/KilnMask"));colors[mk]=Color.red;original[historic]=historic.sharedMaterials;labels[historic]=new[]{mk};
  foreach(var (id,x,y,h) in new[]{("far-east",40f,108f,1.65f),("court-east",30f,120f,1.65f),("south-axis",0f,107f,1.65f),("bench",48f,140.65f,1.80f),("junction",40f,142f,1.65f),("slant",30f,142f,1.65f),("inner",20f,142f,1.65f),("axis",0f,142f,1.65f)}){
   var eye=S(x,y,h);cam.transform.position=eye;cam.transform.LookAt(S(0,182,15));course.Inspect(eye);
   for(int j=0;j<50;j++)yield return null;
   foreach(var state in new[]{"eye","tiers","zero"}){
    foreach(var pair in colors)pair.Key.SetColor("_Tint",state=="zero"?Color.black:pair.Value);
    foreach(var pair in original)pair.Key.sharedMaterials=state=="eye"?pair.Value:labels[pair.Key];
    Photo(cam,"sight-"+id+"-"+state,false);Photo(cam,"sight-"+id+"-"+state,true);
   }
   foreach(var pair in original)pair.Key.sharedMaterials=pair.Value;
  }
 }
}

