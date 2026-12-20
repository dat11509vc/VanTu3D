using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad]public static class HallExperienceReview {
 const string Root="E:/VanTuEvidence/HallExperienceReview",Key="hall.experience.review";static IEnumerator task;static int frame=-1;static double deadline;
 static string Mode=>SessionState.GetString(Key,"");
 static HallExperienceReview(){EditorApplication.update+=Tick;}
 public static void Landscape()=>Start("L");public static void Portrait()=>Start("P");
 static void Start(string m){EditorSceneManager.OpenScene("Assets/InnerRoofStudy/MP1Visit.unity");SessionState.SetString(Key,m);EditorApplication.EnterPlaymode();}
 static void Tick(){if(Mode==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);deadline=EditorApplication.timeSinceStartup+250;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Review timeout");if(!task.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}}catch(Exception ex){File.WriteAllText(Root+"/"+Mode+"-failure.txt",ex.ToString());Debug.LogException(ex);SessionState.EraseString(Key);EditorApplication.Exit(5);}}
 static void Render(Camera cam,RenderTexture rt,Texture2D image,string name){cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);var prev=RenderTexture.active;RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();RenderTexture.active=prev;if(name!=null)File.WriteAllBytes(Root+"/Views/"+name+".png",image.EncodeToPNG());}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;bool portrait=Mode=="P";var cam=app.view;var actor=app.actor;var motor=app.Motor;
  int w=portrait?540:960,h=portrait?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));cam.aspect=(float)w/h;var rt=new RenderTexture(w,h,24);rt.Create();var image=new Texture2D(w,h,TextureFormat.RGB24,false);
  var clearance=cam.GetComponent<SiteCameraClearance>();var solvers=cam.GetComponents<RestPavilionCamera>();
  void Follow(){app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);foreach(var s in solvers)s.Resolve(1f/60);}
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  var journey=new List<string>{"target_x,target_site_y,x,site_y,root_y,travel_m"};float travel=0;
  var views=new List<string>{"station,zoom,orientation,x,site_y,root_y,eye_x,eye_site_y,eye_y,yaw,pitch,fov,boom,avatar_hidden,avatar_renderers_drawable,pending_textures,compiling"};
  IEnumerator Walk(Vector2 dest){int j=0;while(j++<5000){var p=actor.transform.position;var d=dest-new Vector2(p.x,p.z+148);if(d.magnitude<.052f)break;motor.SetIntent(d.normalized*Mathf.Min(1,d.magnitude*7),0);motor.Tick(1f/60);var off=actor.transform.position-p;travel+=new Vector2(off.x,off.z).magnitude;app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg,2);app.Follow.Pitch=7;Follow();if(j%12==0){Render(cam,rt,image,null);yield return null;}}if(j>=5000)throw new Exception("Route blocked "+dest+" actual "+actor.transform.position);motor.HardStop();var q=actor.transform.position;journey.Add(FormattableString.Invariant($"{dest.x},{dest.y},{q.x},{q.z+148},{q.y},{travel}"));File.WriteAllLines(Root+"/"+Mode+"-route.csv",journey);}
  // Preserve the production camera settings; a fresh FollowCamera resets only the local zoom test.
  foreach(var(station,dest,aim)in new[]{("court",new Vector2(0,108),new Vector3(0,14.1f,178-148)),("oblique",new Vector2(13,143),new Vector3(0,8.5f,170-148)),("porch",new Vector2(-2.1f,164.8f),new Vector3(.65f,8.85f,170.9f-148)),("door",new Vector2(-.9f,168.3f),new Vector3(.55f,6.34f,172.6f-148))}){
   if(station=="porch"){var mid=Walk(new Vector2(0,143));while(mid.MoveNext())yield return mid.Current;mid=Walk(new Vector2(0,163));while(mid.MoveNext())yield return mid.Current;}
   var walk=Walk(dest);while(walk.MoveNext())yield return walk.Current;
   // Recreating a wrapper for the same camera uses unchanged serialized R32ViewSettings.
   foreach(var rr in actor.GetComponentsInChildren<Renderer>())rr.forceRenderingOff=false;app.Follow=new FollowCamera(cam,actor.transform);var follow=app.Follow;var delta=aim-(actor.transform.position+Vector3.up*1.65f);float yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,pitch=-Mathf.Atan2(delta.y,new Vector2(delta.x,delta.z).magnitude)*Mathf.Rad2Deg;
   follow.Yaw=yaw;follow.Pitch=pitch;
   foreach(string zoom in new[]{"default","near"}){
    if(zoom=="near")follow.Pinch(900,450);
    for(int j=0;j<150;j++){follow.Tick(1f/60,portrait,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var s in solvers)s.Resolve(1f/60);if(j%3==0)yield return null;}
    Render(cam,rt,image,station+"-"+zoom+"-"+Mode);var q=actor.transform.position;var eye=cam.transform.position;
    views.Add(FormattableString.Invariant($"{station},{zoom},{Mode},{q.x:F5},{q.z+148:F5},{q.y:F5},{eye.x:F5},{eye.z+148:F5},{eye.y:F5},{follow.Yaw:F4},{follow.Pitch:F4},{cam.fieldOfView:F4},{follow.ActualDistance:F5},{follow.AvatarHidden},{actor.GetComponentsInChildren<Renderer>().Count(r=>r.enabled&&!r.forceRenderingOff)},{Texture.streamingTexturePendingLoadCount},{ShaderUtil.anythingCompiling}"));
   }
   File.WriteAllLines(Root+"/"+Mode+"-views.csv",views);
  }
  cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(image);File.WriteAllText(Root+"/"+Mode+"-complete.txt",FormattableString.Invariant($"Motor path {travel:F4} m. No actor teleport; observations use production FollowCamera with reset local zoom. No scene saved.\n"));
 }
}
