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

[InitializeOnLoad] public static class AccessSurvey {
 const string Key="side.precinct.study";static IEnumerator task;static int frame;static double deadline;
 static AccessSurvey(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(SideAccessEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(SideAccessEditor.Root,sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(SideAccessEditor.Root,"../../../.utmp/NorthCourt-film"));

 static IEnumerator Survey(UXApp app){
  for(int i=0;i<18;i++)yield return null;
  var actor=app.actor;var motor=app.Motor;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  var cam=new GameObject("North garden eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  var north=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();north.visitor=cam.transform;
  UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>().eye=cam.transform;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var root=GameObject.Find(SideAccessEditor.Module);
  var probes=new (string,Vector3,Vector3)[]{
   ("visitor",S(76.05f,23.65f,2.1f),S(89.72f,40,1.3f)),("south-road",S(82,44),S(89.72f,40,1.20f)),
   ("workshop",S(76.37f,200,2.10f),S(89.72f,190.8f,1.3f)),("rear-road",S(82,185),S(89.72f,190.8f,1.2f)),
   ("east-garden",S(78,138),S(89.72f,146,1.45f)),("west-garden",S(-78,80),S(-89.72f,88,1.35f))};
  foreach(var (id,p,look) in probes){
    cam.transform.position=p;cam.transform.LookAt(look);course.Inspect(p);for(int j=0;j<36;j++)yield return null;
    foreach(string mode in new[]{"v44","South","Rear"}){
     SideAccessEditor.Mode(root.transform,mode);for(int j=0;j<5;j++)yield return null;
     Photo(cam,mode+"-"+id,false);Photo(cam,mode+"-"+id,true);
    }
  }
  var results=new List<string>{"entry,target,x,site_y,foot,travel_m"};
  foreach(string mode in new[]{"South","Rear"}){
   SideAccessEditor.Mode(root.transform,mode);float y=mode=="South"?40:190.8f;
   foreach(bool back in new[]{false,true}){
    actor.enabled=false;actor.transform.position=S(88.85f,y,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
    for(int j=0;j<45;j++)motor.Tick(1f/60);float travel=0;
    var dests=back?new[]{new Vector2(82,y),new(82,190.8f),new(76.37f,190.8f),new(76.37f,200),new(73.6f,200)}:
      new[]{new Vector2(82,y),new(82,31.6f),new(76.05f,31.6f),new(76.05f,23.65f),new(73.6f,23.65f)};
    foreach(var dest in dests){
     int steps=0;while(steps++<3500){
      var pos=actor.transform.position;var d=dest-new Vector2(pos.x,pos.z+148);if(d.magnitude<.06f)break;
      motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var delta=actor.transform.position-pos;travel+=new Vector2(delta.x,delta.z).magnitude;if(steps%120==0)yield return null;
     }if(steps>=3500)throw new Exception("stopped "+mode+" "+dest+" "+actor.transform.position);
    }
    motor.HardStop();var q=actor.transform.position;
    results.Add(FormattableString.Invariant($"{mode},{(back?"UT1":"WP1")},{q.x:F3},{q.z+148:F3},{q.y:F3},{travel:F3}"));
    File.WriteAllLines(Dest("Reports","approaches.csv"),results);
   }
  }
  var contact=new List<string>{"option,group,site_y,first_hit,study_surface,first_distance,surface_distance,stop_x,foot"};
  foreach(var mode in new[]{"Rear","South"}){
   SideAccessEditor.Mode(root.transform,mode);
   foreach(var point in new[]{(89.72f,40f),(89.72f,190.8f),(89.72f,40.4f),(89.72f,191.2f),(-89.72f,80f),(-89.72f,209.69f),(89.72f,209.69f)}){
    var (x,y)=point;float sign=Mathf.Sign(x);actor.enabled=false;actor.transform.position=S(x-sign*2,y,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
    for(int j=0;j<180;j++){motor.SetIntent(Vector2.right*sign,0);motor.Tick(1f/60);}
    var p=actor.transform.position;
    var hits=Physics.RaycastAll(p+Vector3.up*.78f,Vector3.right*sign,2,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(actor.transform)).OrderBy(h=>h.distance).ToArray();var hit=hits.First();var study=hits.FirstOrDefault(h=>h.transform.IsChildOf(root.transform));

    contact.Add(FormattableString.Invariant($"{mode},{(sign<0?"west":"east")},{y:F2},{hit.collider.name},{(study.collider?study.collider.name:"none on probe")},{hit.distance:F4},{(study.collider?study.distance:-1):F4},{p.x:F3},{p.y:F3}"));
   }
  }
  File.WriteAllLines(Dest("Reports","contacts.csv"),contact);
 }
}


