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

[InitializeOnLoad] public static class NorthCourtVisit {
 const string Key="nw1.integrated";static IEnumerator task;static int frame;static double deadline;
 static NorthCourtVisit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(NorthCourtEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(NorthCourtEditor.Root,sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(NorthCourtEditor.Root,"../../../.utmp/NorthCourt-film"));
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
  var root=GameObject.Find(NorthCourtEditor.Module);UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>().visitor=cam.transform;UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>().eye=cam.transform;UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;if(!root)throw new Exception("context");
  var sight=new List<string>{"state,station,target,clear,total,first_hit_example"};
  var shots=new (string,Vector3,Vector3)[]{
   ("lane-far-south",S(-82,175),S(-5,184,9)),("lane-far-north",S(-82,231),S(-5,184,9)),("garden-joinery",S(-49.3f,194.2f,1.65f),S(-52,197,3.1f)),("west-landing",S(-76,196.95f,2.1f),S(-73.6f,198.1f,1.95f)),("lane-south",S(-82,184),S(-5,184,9)),("lane-door",S(-82,198),S(-5,184,9)),("lane-north",S(-82,212),S(-5,184,9)),("lane-clear",S(-82,220),S(-5,184,9)),("from-porch",S(0,225.36f,2.138f),S(-55,198,2.8f)),("bend",S(-40,187),S(-57,200,2.5f)),("toward-NT1",S(-37,201),S(-5,225,4.1f)),("back",S(-12,220),S(-56,195,3.0f)),("public-face",S(-40,198),S(-53,198,2.4f)),("service",S(-81,186),S(-73,198,2.15f)),("axis",S(0,107),S(0,180,13))};
  foreach(bool enabled in new[]{false,true}){
   root.SetActive(enabled);Physics.SyncTransforms();var mode=enabled?"NW1":"context";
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
    Trace("closed west entrance",7,7,(a,b)=>S(-73.79f,197.10f+.30f*a,.83f+.30f*b));
    Trace("east screen passage",25,9,(a,b)=>S(-52.12f,193+.415f*a,1.17f+.21f*b));
    Trace("NT1 approach",9,5,(a,b)=>S(-2.4f+.6f*a,223.9f,1.1f+.47f*b));
   }
  }
  File.WriteAllLines(Dest("Reports","visibility.csv"),sight);
  var log=new List<string>{"route,station,x,site_y,foot,travel_m"};
  void Reset(Vector2 pos){actor.enabled=false;actor.transform.position=S(pos.x,pos.y,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();}
  Directory.CreateDirectory(FilmDir);
  var reveal=new List<string>{"frame,public_travel_m,x,site_y,eye_z,clear_rays,total,in_view_clear"};
  float nextSample=23;int filmFrame=0;
  void Track(Vector3 foot,float distance){
   var p=foot+Vector3.up*1.65f;float y=p.z+148;
   float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(189,205,y));
   Vector3 direction=Vector3.Slerp((S(-57,201,2.6f)-p).normalized,(S(0,226,3.5f)-p).normalized,blend);
   cam.transform.position=p;cam.transform.rotation=Quaternion.LookRotation(direction);course.Inspect(p);
   Photo(cam,filmFrame.ToString("D4"),false,true);
   int clear=0,inView=0;
   for(int a=0;a<9;a++)for(int b=0;b<5;b++){
    var v=S(-2.4f+.6f*a,223.9f,1.1f+.47f*b);var d=v-p;
    if(Physics.RaycastAll(p,d.normalized,d.magnitude-.025f,~0,QueryTriggerInteraction.Ignore).Any(h=>!h.collider.transform.IsChildOf(actor.transform)))continue;
    clear++;var vp=cam.WorldToViewportPoint(v);if(vp.z>0&&vp.x>=0&&vp.x<=1&&vp.y>=0&&vp.y<=1)inView++;
   }
   reveal.Add(FormattableString.Invariant($"{filmFrame},{distance:F3},{p.x:F3},{y:F3},{p.y:F3},{clear},45,{inView}"));filmFrame++;
  }
  IEnumerator Walk(string path,Vector2 start,List<Vector2> goals){
   Reset(start);float dist=0;
   for(int i=0;i<goals.Count;i++){
    bool ok=false;for(int j=0;j<1900;j++){var p=actor.transform.position;var d=goals[i]-new Vector2(p.x,p.z+148);if(d.magnitude<.095f){motor.HardStop();ok=true;break;}
     motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var step=actor.transform.position-p;dist+=new Vector2(step.x,step.z).magnitude;if(path=="public"&&dist>=nextSample&&dist<=85){Track(actor.transform.position,dist);nextSample+=.32f;yield return null;}if(j%32==0)yield return null;}
    var q=actor.transform.position;log.Add(FormattableString.Invariant($"{path},{i},{q.x:F3},{q.z+148:F3},{q.y:F3},{dist:F3}"));if(!ok)throw new Exception("stuck "+path+i+" "+q);
   }
  }
  var goals=new List<Vector2>{new(-40,190)};
  for(int k=1;k<=16;k++){float t=k/16f,u=1-t;goals.Add(new(-(40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t),190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t));}
  goals.AddRange(new Vector2[]{new(0,213),new(0,221.8f),new(0,225.4f)});
  var it=Walk("public",new(-40,158),goals);while(it.MoveNext())yield return it.Current;
  File.WriteAllLines(Dest("Reports","approach-reveal.csv"),reveal);
  if(actor.transform.position.y<.44f)throw new Exception("NT1 porch endpoint");
  it=Walk("service",new(-82,179),new(){new(-82,189.6f),new(-76,189.6f),new(-76,190.62f),new(-76,193.8f),new(-76,196.97f),new(-76,198),new(-74.23f,198)});while(it.MoveNext())yield return it.Current;
  if(actor.transform.position.y<.44f)throw new Exception("service rise");
  var contacts=new List<string>{"feature,x,site_y,foot,shin_ray,waist_ray"};
  void Push(string label,Vector2 dir){
   for(int j=0;j<180;j++){motor.SetIntent(dir,0);motor.Tick(1f/60);}motor.HardStop();var p=actor.transform.position;
   var hits=Physics.RaycastAll(p+Vector3.up*.95f,new Vector3(dir.x,0,dir.y),1.3f,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).ToArray();
   if(!hits.Any(h=>h.transform.IsChildOf(root.transform)))throw new Exception("missed "+label+" "+p);
   var shin=Physics.RaycastAll(p+Vector3.up*.18f,new Vector3(dir.x,0,dir.y),1.3f,~0,QueryTriggerInteraction.Ignore).Where(h=>h.transform.IsChildOf(root.transform)).OrderBy(h=>h.distance).First();
   contacts.Add(FormattableString.Invariant($"{label},{p.x:F3},{p.z+148:F3},{p.y:F3},{shin.collider.name},{hits.First(h=>h.transform.IsChildOf(root.transform)).collider.name}"));
  }
  Push("west closed leaf",Vector2.right);if(actor.transform.position.x> -73.7f)throw new Exception("door leak");
  Reset(new(-48.7f,198));Push("east breast wall",Vector2.left);if(actor.transform.position.x< -51.65f)throw new Exception("screen leak");
  File.WriteAllLines(Dest("Reports","walk.csv"),log);File.WriteAllLines(Dest("Reports","contact.csv"),contacts);
 }
}
