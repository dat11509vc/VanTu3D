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

[InitializeOnLoad] public static class PorchRead {
 const string Key="porch.read.trial";static IEnumerator task;static int frame;static double deadline;
 static PorchRead(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(NorthCornersEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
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
  var sources=new Dictionary<MeshRenderer,Material[]>();
  var swaps=new Dictionary<MeshRenderer,Material[]>();var masksets=new Dictionary<MeshRenderer,Material[]>();
  Material Badge(Color c){var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.SetColor("_BaseColor",c);return m;}
  var raw=Badge(Color.magenta);var existing=Badge(Color.green);
  var log=new List<string>{"root,renderer,slot,source,role,treatment"};
  foreach(var parent in new[]{"R35 exterior","R36 exterior workshop"}){
   foreach(var mr in GameObject.Find(parent).GetComponentsInChildren<MeshRenderer>()){
    if(!mr.enabled)continue;var mats=mr.sharedMaterials;var trial=(Material[])mats.Clone();var diagnostic=(Material[])mats.Clone();bool relevant=false;
    for(int i=0;i<mats.Length;i++){
     var m=mats[i];if(!m)continue;var path=AssetDatabase.GetAssetPath(m);string role=null;
     if(m.shader.name=="VanTu/MP1/Timber in reflected daylight"){diagnostic[i]=existing;role="already in daylight";}
     else if(mr.name.StartsWith("Roof") && path.StartsWith("Assets/R36/") && new[]{"Core Wood","Core Honey","Honey","Deepwood","Timber","Redwood","Core Redwood"}.Contains(m.name)){
      var shared=AssetDatabase.LoadAssetAtPath<Material>("Assets/CourtyardSky/"+m.name+" in daylight.mat");
      if(!shared||shared.shader.name!="VanTu/MP1/Timber in reflected daylight")throw new Exception("matching daylight finish "+path);
      foreach(string map in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})if(m.GetTexture(map)!=shared.GetTexture(map))throw new Exception(map+" differs on "+m.name);
      trial[i]=shared;diagnostic[i]=raw;role="roof wood";
     }
     if(role!=null){
      relevant=true;log.Add(parent+","+mr.name+","+i+","+path+","+role+","+AssetDatabase.GetAssetPath(trial[i]));
     }
    }
    if(relevant){sources[mr]=mats;swaps[mr]=trial;masksets[mr]=diagnostic;}
   }
  }
  if(!swaps.Any(k=>!k.Value.SequenceEqual(sources[k.Key])))throw new Exception("no timber trial");
  File.WriteAllLines(Dest("Reports","receivers.csv"),log);
  var sun=RenderSettings.sun;File.WriteAllText(Dest("Reports","sun.txt"),sun.intensity+" / "+sun.color+" / "+RenderSettings.ambientMode);
  var shots=new (string,Vector3,Vector3)[]{("front",S(0,107),S(0,178,13.2f)),("oblique",S(23,140),S(0,178,12)),
   ("atlas",S(-9.4f,168.4f,5.265f),S(0,172.4f,9)),("step-east",S(-7.4f,168.4f,5.265f),S(0,172.4f,9)),("step-west",S(-11.4f,168.4f,5.265f),S(0,172.4f,9)),
   ("axis-portal",S(0,168.4f,5.265f),S(0,172.4f,9)),("through-door",S(0,168.4f,5.265f),S(0,190,6)),
   ("look-up",S(0,165.5f,5.265f),S(0,171,13.2f)),("along-eave",S(-16,168.4f,5.265f),S(5,169.1f,9.7f))};
  foreach(var (id,eye,aim) in shots){
   cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);for(int j=0;j<40;j++)yield return null;
   foreach(string state in new[]{"built","field","mask"}){
    foreach(var pair in sources)pair.Key.sharedMaterials=state=="built"?pair.Value:state=="field"?swaps[pair.Key]:masksets[pair.Key];
    for(int j=0;j<6;j++)yield return null;
    Photo(cam,state+"-"+id,false);Photo(cam,state+"-"+id,true);
   }
   foreach(var pair in sources)pair.Key.sharedMaterials=pair.Value;
  }
 }
}
