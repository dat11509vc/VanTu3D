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
[InitializeOnLoad] public static class TimberRiseFilm {
    const string Key="walk-into-v23-rise";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static TimberRiseFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){TimberRiseEditor.ConfigureScenes();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Visit()=>Start("CB1",TimberRiseEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);TimberRiseEditor.ConfigureScenes();EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<18;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var actor=app.actor;var motor=app.Motor;var cam=app.view;
  actor.enabled=false;actor.transform.SetPositionAndRotation(new(0,3.70f,17),Quaternion.identity);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  
  app.OverrideViewport(450,800,new Rect(0,0,450,800));app.Follow.Yaw=0;app.Follow.Pitch=13;
  for(int i=0;i<150;i++)app.Follow.Tick(1f/60,true,false,Vector3.zero);
  var rt=new RenderTexture(450,800,24);rt.Create();var im=new Texture2D(450,800,TextureFormat.RGB24,false);string dir=Path.GetFullPath(Path.Combine(TimberRiseEditor.Root,"../../../.utmp/TimberRise-film"));Directory.CreateDirectory(dir);
  var goals=new List<Vector2>{new(0,170.4f),new(0,174.6f),new(0,181.5f)};
  int leg=0,hold=0,frame=0;var rows=new List<string>{"frame,x,site_y,foot,boom,yaw,pitch"};
  while(hold<128&&frame<500){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;if(leg<goals.Count){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.07f)leg++;else motor.SetIntent(d.normalized*.75f,0);}else motor.HardStop();
    motor.Tick(1f/60);float rise=Mathf.SmoothStep(0,1,Mathf.Clamp01((hold-6)/46f)),fall=Mathf.SmoothStep(0,1,Mathf.Clamp01((hold-84)/38f));app.Follow.Yaw=10*rise*(1-fall);app.Follow.Pitch=13-72*rise*(1-fall);app.Follow.Tick(1f/60,true,false,Vector3.zero);
   }
   if(leg>=goals.Count)hold++;
   yield return null;Snap(cam,rt,im,Path.Combine(dir,frame.ToString("000")+".jpg"),false);var q=actor.transform.position;rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{app.Follow.ActualDistance:F4},{app.Follow.Yaw:F3},{app.Follow.Pitch:F3}"));frame++;
  }
  if(leg!=goals.Count||hold<128)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(TimberRiseEditor.Root,"Reports/film.csv"),rows);
 }
}
