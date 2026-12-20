using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Collections;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class RestFilm {
    const string Key="mp1-east-rest-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static RestFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    
    public static void Candidate()=>Start("v37",EastRestEditor.Main);

    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<18;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var actor=app.actor;var motor=app.Motor;var cam=app.view;
  actor.enabled=false;actor.transform.SetPositionAndRotation(new(48,.19f,139.6f-148),Quaternion.identity);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  
  app.OverrideViewport(450,800,new Rect(0,0,450,800));app.Follow.Yaw=0;app.Follow.Pitch=9;
  cam.aspect=450f/800;var clearance=cam.GetComponent<SiteCameraClearance>();var local=cam.GetComponent<RestPavilionCamera>();for(int i=0;i<150;i++){app.Follow.Tick(1f/60,true,false,Vector3.zero);clearance.Resolve(1f/60);local.Resolve(1f/60);}
  var rt=new RenderTexture(450,800,24);rt.Create();var im=new Texture2D(450,800,TextureFormat.RGB24,false);string dir=Path.GetFullPath(Path.Combine(EastRestEditor.Root,"../../../.utmp/EastRest-film/"+Tag));Directory.CreateDirectory(dir);
  var goals=new List<Vector2>{new(48.5f,148),new(48.5f,145.4f),new(56.7f,145.4f),new(64.89f,146),new(58.5f,145.4f),new(58.5f,140.5f),new(58.5f,135.2f),new(48,135.2f),new(48,139.4f)};
  int bellHold=0,restHold=0;float yaw=12;
  bool struck=false;int leg=0,hold=0,frame=0;var rows=new List<string>{"frame,x,site_y,foot,boom,yaw,pitch,camera_x,camera_site_y,camera_h,near_bell,hits,cutaway"};
  var pcm=new List<short>();Time.captureFramerate=15;if(!AudioRenderer.Start()||AudioSettings.speakerMode!=AudioSpeakerMode.Stereo)throw new Exception("stereo capture");
  while(hold<48&&frame<800){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;if(leg==1&&bellHold<65){motor.HardStop();bellHold++;if(bellHold==25){app.Interact();struck=app.InteractionCount>0;}}else if(leg==4&&restHold<125){motor.HardStop();restHold++;}else if(leg<goals.Count){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.07f)leg++;else motor.SetIntent(d.normalized*.75f,0);}else motor.HardStop();
    motor.Tick(1f/60);var at=actor.transform.position;float y=at.z+148;float desired=leg switch{0=>Mathf.Lerp(12,72,Mathf.InverseLerp(140,148,y)),1=>82,2=>90,3=>87,4=>-67,5=>-174,6=>-178,7=>-90,_=>0};
    yaw=Mathf.MoveTowardsAngle(yaw,desired,1.7f);app.Follow.Yaw=yaw;app.Follow.Pitch=leg==4?3:7;app.RefreshInteraction();app.Hud.RefreshDynamic();app.Follow.Tick(1f/60,true,false,Vector3.zero);clearance.Resolve(1f/60);local.Resolve(1f/60);
   }
   if(leg>=goals.Count)hold++;
   yield return null;Snap(cam,rt,im,Path.Combine(dir,frame.ToString("000")+".jpg"),false);
   int count=AudioRenderer.GetSampleCountForCaptureFrame()*2;if(count>0){
    using var buffer=new NativeArray<float>(count,Allocator.Temp);if(!AudioRenderer.Render(buffer))throw new Exception("movie audio");
    for(int k=0;k<count;k++)pcm.Add((short)Mathf.RoundToInt(Mathf.Clamp(buffer[k],-1,1)*32767));
   }
   var q=actor.transform.position;rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{local.Length:F4},{app.Follow.Yaw:F3},{app.Follow.Pitch:F3},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4},{app.NearBell},{app.InteractionCount},{local.Cutaway}"));frame++;
  }
  AudioRenderer.Stop();Time.captureFramerate=0;
  using(var writer=new BinaryWriter(File.Create(Path.Combine(dir,"walk.s16le")))){foreach(var sample in pcm)writer.Write(sample);}
  File.WriteAllText(Path.Combine(EastRestEditor.Root,"Reports/film-audio.txt"),$"rate={AudioSettings.outputSampleRate} channels=2 stereo_frames={pcm.Count/2} pictures={frame}");
  if(!struck||leg!=goals.Count||hold<48)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(EastRestEditor.Root,"Reports/"+Tag+"-film.csv"),rows);
 }
}
