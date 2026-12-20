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
[InitializeOnLoad] public static class WestConnectionFilm {
    const string Key="walk-west-turn-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static WestConnectionFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){WestConnectionEditor.ConfigureScenes();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Visit()=>Start("W1",WestConnectionEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);WestConnectionEditor.ConfigureScenes();EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<18;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var west=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();var actor=app.actor;var motor=app.Motor;var cam=app.view;
  actor.enabled=false;actor.transform.SetPositionAndRotation(new(-48,.19f,4),Quaternion.identity);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  double deadline=EditorApplication.timeSinceStartup+18;while(!west.Bound&&EditorApplication.timeSinceStartup<deadline)yield return null;if(!west.Bound)throw new Exception("W1 not bound");
  app.OverrideViewport(800,450,new Rect(0,0,800,450));app.Follow.Yaw=3;app.Follow.Pitch=11;app.Follow.Pinch(500,450);app.Follow.Pinch(-63,450);
  for(int i=0;i<150;i++)app.Follow.Tick(1f/60,false,false,Vector3.zero);
  var rt=new RenderTexture(800,450,24);rt.Create();var im=new Texture2D(800,450,TextureFormat.RGB24,false);string dir=Path.GetFullPath(Path.Combine(WestConnectionEditor.Root,"../../../.utmp/WestConnection-film"));Directory.CreateDirectory(dir);
  var goals=new List<Vector2>();for(int i=0;i<=32;i++){float t=i/32f;goals.Add(new(-48+8*t*t*t*(10+t*(-15+6*t)),158+18*t));}goals.Add(new(-40,180));
  int leg=0,hold=0,frame=0;var rows=new List<string>{"frame,x,site_y,foot,boom,yaw"};
  while(hold<62&&frame<500){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;if(leg<goals.Count){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.07f)leg++;else motor.SetIntent(d.normalized*.75f,0);}else motor.HardStop();
    motor.Tick(1f/60);float t=Mathf.Clamp01((actor.transform.position.z+148-158)/18);float yaw=Mathf.Atan2(240*t*t*(1-t)*(1-t),18)*Mathf.Rad2Deg;
    app.Follow.Yaw=leg<goals.Count?yaw:Mathf.Lerp(0,-153,Mathf.SmoothStep(0,1,Mathf.Clamp01(hold/46f)));app.Follow.Pitch=leg<goals.Count?11:Mathf.Lerp(11,5,Mathf.Clamp01(hold/46f));app.Follow.Tick(1f/60,false,false,Vector3.zero);
   }
   if(leg>=goals.Count)hold++;
   yield return null;Snap(cam,rt,im,Path.Combine(dir,frame.ToString("000")+".jpg"),false);var q=actor.transform.position;rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{app.Follow.ActualDistance:F4},{app.Follow.Yaw:F3}"));frame++;
  }
  if(leg!=goals.Count||hold<62)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(WestConnectionEditor.Root,"Reports/film.csv"),rows);
 }
}
