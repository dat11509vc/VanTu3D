using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class NorthElevationFilm {
    const string Key="north-elevation-play-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static NorthElevationFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){NorthElevationEditor.ConfigureScenes();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Visit()=>Start("NT1",NorthElevationEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);NorthElevationEditor.ConfigureScenes();EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<18;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;
  var nt=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();var actor=app.actor;actor.enabled=false;actor.transform.position=new(-15,.06f,65);actor.enabled=true;Physics.SyncTransforms();
  var motor=app.Motor;motor.HardStop();for(int i=0;i<30;i++)motor.Tick(1f/60);
  double wait=EditorApplication.timeSinceStartup+20;while(!nt.Bound&&EditorApplication.timeSinceStartup<wait)yield return null;if(!nt.Bound)throw new Exception("NT1");
  var cam=app.view;app.OverrideViewport(800,450,new Rect(0,0,800,450));app.Follow.Yaw=37;app.Follow.Pitch=-2;for(int i=0;i<160;i++)app.Follow.Tick(1f/60,false,false,Vector3.zero);
  var rt=new RenderTexture(800,450,24);rt.Create();var tex=new Texture2D(800,450,TextureFormat.RGB24,false);string dir=Path.GetFullPath(Path.Combine(NorthElevationEditor.Root,"../../../.utmp/NorthElevation-film"));Directory.CreateDirectory(dir);
  var rows=new List<string>{"frame,x,site_y,foot,yaw,boom"};int leg=0;var stops=new[]{new Vector2(0,213),new Vector2(0,225.38f)};
  for(int i=0;i<210;i++){
   for(int j=0;j<4;j++){var p=actor.transform.position;if(leg<stops.Length){var d=stops[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.075f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized,0);}motor.Tick(1f/60);
    var at=actor.transform.position;app.Follow.Yaw=Mathf.Lerp(37,0,Mathf.SmoothStep(0,1,(at.x+15)/15));app.Follow.Pitch=Mathf.Lerp(-2,-12,Mathf.SmoothStep(0,1,(at.z-65)/12));app.Follow.Tick(1f/60,false,false,Vector3.zero);}
   yield return null;Snap(cam,rt,tex,Path.Combine(dir,i.ToString("000")+".jpg"),false);var pos=actor.transform.position;rows.Add(FormattableString.Invariant($"{i},{pos.x:F3},{pos.z+148:F3},{pos.y:F3},{app.Follow.Yaw:F3},{app.Follow.ActualDistance:F3}"));
  }
  if(leg!=2||actor.transform.position.y<.44f)throw new Exception("film ended before porch "+actor.transform.position);
  // The return view is part of arriving on the north porch. Turn using the same orbit solver.
  for(int i=0;i<60;i++){for(int j=0;j<4;j++){
   float t=(i+(j+1)*.25f)/51f;app.Follow.Yaw=180*Mathf.SmoothStep(0,1,Mathf.Clamp01(t));app.Follow.Pitch=Mathf.Lerp(-12,-8,Mathf.Clamp01(t));app.Follow.Tick(1f/60,false,false,Vector3.zero);}
   yield return null;Snap(cam,rt,tex,Path.Combine(dir,(i+210).ToString("000")+".jpg"),false);var q=actor.transform.position;rows.Add(FormattableString.Invariant($"{i+210},{q.x:F3},{q.z+148:F3},{q.y:F3},{app.Follow.Yaw:F3},{app.Follow.ActualDistance:F3}"));}
  cam.targetTexture=null;var viewLog=new List<string>{"test,portrait,boom,eye_height,site_y"};
  IEnumerator Capture(string state){
   foreach(bool port in new[]{false,true}){int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));
    for(int i=0;i<180;i++)app.Follow.Tick(1f/60,port,false,Vector3.zero);yield return null;var shot=new RenderTexture(w,h,24);shot.Create();var rgb=new Texture2D(w,h,TextureFormat.RGB24,false);cam.aspect=(float)w/h;
    Snap(cam,shot,rgb,Path.Combine(NorthElevationEditor.Root,"Views/"+state+"-"+(port?"P":"L")+".png"),true);cam.targetTexture=null;shot.Release();UnityEngine.Object.Destroy(rgb);
    viewLog.Add(FormattableString.Invariant($"{state},{port},{app.Follow.ActualDistance:F4},{cam.transform.position.y:F4},{cam.transform.position.z+148:F4}"));
   }
  }
  var normal=Capture("return-default");while(normal.MoveNext())yield return normal.Current;
  app.OverrideViewport(800,450,new Rect(0,0,800,450));cam.aspect=800f/450;
  for(int i=0;i<60;i++){
   for(int j=0;j<4;j++){if(i<24)app.Follow.Pinch(2f,450);app.Follow.Tick(1f/60,false,false,Vector3.zero);}yield return null;
   Snap(cam,rt,tex,Path.Combine(dir,(270+i).ToString("000")+".jpg"),false);var q=actor.transform.position;rows.Add(FormattableString.Invariant($"{i+270},{q.x:F3},{q.z+148:F3},{q.y:F3},{app.Follow.Yaw:F3},{app.Follow.ActualDistance:F3}"));
  }
  if(app.Follow.ActualDistance>.05f)throw new Exception("zoom did not reach eye");var eye=Capture("return-hall");while(eye.MoveNext())yield return eye.Current;
  File.WriteAllLines(Path.Combine(NorthElevationEditor.Root,"Reports/return-camera.csv"),viewLog);
  File.WriteAllLines(Path.Combine(NorthElevationEditor.Root,"Reports/film.csv"),rows);cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(tex);
 }
}
