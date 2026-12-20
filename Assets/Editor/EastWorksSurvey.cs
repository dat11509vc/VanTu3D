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

[InitializeOnLoad] public static class EastWorksSurvey {
 const string Key="eastworks.review";static IEnumerator task;static int frame;static double deadline;
 static EastWorksSurvey(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(EastWorksEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(EastWorksEditor.Root,sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(EastWorksEditor.Root,"../../../.utmp/NorthCourt-film"));
 // Colour only the actual visible hall mesh subsets. Reuse opaque depth from the complete camera scene.
 static void HallMask(Camera cam,string key){
  var all=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
  var restore=new Dictionary<MeshRenderer,Material[]>();
  var marked=new List<string>();
  var shader=Shader.Find("Universal Render Pipeline/Unlit");
  var baseMat=new Material(shader);baseMat.SetColor("_BaseColor",new Color(1,0,1));
  var roofMat=new Material(shader);roofMat.SetColor("_BaseColor",new Color(0,1,0));
  try{
   foreach(var mr in all){
    string n=mr.name;bool roof=n.StartsWith("RoofLow__")||n.StartsWith("RoofMid__")||n.StartsWith("RoofTop__")||n.StartsWith("Roofs_")||n=="Far__Ridge";
    bool stone=n=="Hall__Stone"||n=="Facade__Stone"||n=="Far__Stone"||n.StartsWith("Stonework_");
    if(!mr.enabled||(!stone&&!roof))continue;
    restore[mr]=mr.sharedMaterials;mr.sharedMaterials=Enumerable.Repeat(roof?roofMat:baseMat,mr.sharedMaterials.Length).ToArray();marked.Add(n);
   }
   Photo(cam,"mask-"+key,false);
   File.WriteAllLines(Dest("Reports","mask-"+key+".txt"),marked);
  }finally{foreach(var kv in restore)kv.Key.sharedMaterials=kv.Value;UnityEngine.Object.Destroy(baseMat);UnityEngine.Object.Destroy(roofMat);}
 }
 static IEnumerator Survey(UXApp app){
  for(int i=0;i<18;i++)yield return null;
  var actor=app.actor;var motor=app.Motor;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  var cam=new GameObject("NW1 visitor eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  var shadows=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();shadows.eye=cam;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=cam.transform;
  var root=GameObject.Find(EastWorksEditor.Module);UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>().visitor=cam.transform;UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>().eye=cam.transform;UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;if(!root)throw new Exception("context");
  var sight=new List<string>{"state,station,target,clear,total,first_hit_example"};
  var shots=new (string,Vector3,Vector3)[]{
   ("on-turn",S(76.37f,200,2.1f),S(71.9f,200,2.15f)),("side",S(62,212,1.65f),S(63,205.1f,2.12f)),("east-walk",S(40,188),S(63,198,2.5f)),("screen",S(49.1f,199),S(56.3f,200,2.25f)),
   ("from-NT1",S(3,225.36f,2.138f),S(65,200,2.9f)),("from-garden",S(22,208.5f),S(64,200,2.2f)),
   ("loading",S(76.4f,202.55f,2.1f),S(71.72f,200,1.92f)),("approach",S(82,193.4f),S(73,199.2f,2.08f)),
   ("lane-south",S(82,182),S(4,184,9)),("lane-door",S(82,200),S(4,184,9)),("lane-north",S(82,216),S(4,184,9)),("lane-end",S(82,230),S(4,184,9))};
  foreach(bool enabled in new[]{false,true}){
   root.SetActive(enabled);Physics.SyncTransforms();var mode=enabled?"v42":"v41";
   foreach(var (name,p,t) in shots){
    cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int j=0;j<8;j++)yield return null;
    Photo(cam,mode+"-"+name,false);Photo(cam,mode+"-"+name,true);
    if(name.StartsWith("lane-")) HallMask(cam,mode+"-"+name);
    void Trace(string label,int cols,int rows,Func<int,int,Vector3> target){
     int clear=0;string obstruction="";
     for(int x=0;x<cols;x++)for(int y=0;y<rows;y++){
      var d=target(x,y)-p;var hits=Physics.RaycastAll(p,d.normalized,d.magnitude-.025f,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(actor.transform)).OrderBy(h=>h.distance).ToArray();
      if(hits.Length==0)clear++;else if(obstruction=="")obstruction=hits[0].collider.name.Replace(","," ");
     }
     sight.Add($"{mode},{name},{label},{clear},{cols*rows},{obstruction}");
    }
    Trace("store door",9,7,(a,b)=>S(72.07f,198.71f+.32f*a,.71f+.31f*b));
   }
  }
  File.WriteAllLines(Dest("Reports","visibility.csv"),sight);
  app.actor.enabled=false;app.actor.transform.position=S(82,188,.045f);app.actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
  var rows=new List<string>{"station,x,site_y,foot,metres"};float walk=0;
  foreach(var (label,x,y) in new[]{("road",82f,190.8f),("lower landing",76.37f,190.8f),("top",76.37f,200f),("in front",73.1f,200f),("closed door",72.45f,200f),("porch return",73.1f,200f),("high",76.37f,200f),("low",76.37f,190.8f),("road again",82f,193.4f)}){
   int j=0;
   while(j++<1800){
    var p=actor.transform.position;var d=new Vector2(x-p.x,y-148-p.z);if(d.magnitude<.06f)break;
    motor.SetIntent(d.normalized,0);motor.Tick(1f/60f);var v=actor.transform.position-p;walk+=new Vector2(v.x,v.z).magnitude;if(j%16==0)yield return null;
   }
   if(j>=1800)throw new Exception("motor stopped at "+label+" "+actor.transform.position);
   motor.HardStop();var pos=actor.transform.position;rows.Add(FormattableString.Invariant($"{label},{pos.x:F3},{pos.z+148:F3},{pos.y:F3},{walk:F3}"));
   if(label=="closed door"&&pos.y<.44f)throw new Exception("landing height");
  }
  File.WriteAllLines(Dest("Reports","walk.csv"),rows);
 }
}
