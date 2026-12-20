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
[InitializeOnLoad] public static class BellTerraceFilm {
    const string Key="mp1-west-rest-bell-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static BellTerraceFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    
    public static void Candidate()=>Start("v38",WestRestEditor.Main);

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
  actor.enabled=false;actor.transform.SetPositionAndRotation(new(-48,.19f,143.8f-148),Quaternion.identity);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  
  app.OverrideViewport(450,800,new Rect(0,0,450,800));app.Follow.Yaw=-76;app.Follow.Pitch=6;
  cam.aspect=450f/800;var clearance=cam.GetComponent<SiteCameraClearance>();var solvers=cam.GetComponents<RestPavilionCamera>();var local=solvers.Single(k=>k.volumes.Any(b=>b.center.x< -55));for(int i=0;i<150;i++){app.Follow.Tick(1f/60,true,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);}
  var rt=new RenderTexture(450,800,24);rt.Create();var im=new Texture2D(450,800,TextureFormat.RGB24,false);string dir=Path.GetFullPath(Path.Combine(WestRestEditor.Root,"../../../.utmp/WestRest-film/"+Tag));Directory.CreateDirectory(dir);
  var goals=new List<Vector2>{new(-48,145.4f),new(-55.4f,145.4f),new(-58.5f,147.9f),new(-58.15f,144.4f),new(-58.15f,140.1f),new(-66.05f,140.1f),new(-66.05f,136f),new(-53.15f,136f),new(-53.15f,145.4f),new(-48,145.4f)};
  int seatHold=0,terraceHold=0,leg=0,hold=0,frame=0;float yaw=-76;
  var rows=new List<string>{"frame,x,site_y,foot,boom,yaw,pitch,camera_x,camera_site_y,camera_h,cutaway,observe"};
  var stream=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();for(int j=0;j<500&&!stream.Bound;j++)yield return null;if(!stream.Bound)throw new Exception("W1 load");
  while(hold<48&&frame<800){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;if(leg==3&&seatHold<140){motor.HardStop();seatHold++;if(seatHold==65)app.ToggleObserve();if(seatHold==137&&app.Observe)app.ToggleObserve();}else if(leg==5&&terraceHold<130){motor.HardStop();terraceHold++;if(terraceHold==24)app.ToggleObserve();if(terraceHold==120&&app.Observe)app.ToggleObserve();}else if(leg<goals.Count){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.07f)leg++;else motor.SetIntent(d.normalized*.75f,0);}else motor.HardStop();
    motor.Tick(1f/60);var at=actor.transform.position;float y=at.z+148;float desired=leg switch{0=>-76f,1=>-90f,2=>-52f,3=>-179f,4=>-177f,5=>terraceHold<120?-178f:-91f,6=>-178f,7=>89f,8=>0f,_=>90f};
    yaw=Mathf.MoveTowardsAngle(yaw,desired,1.7f);app.Follow.Yaw=yaw;app.Follow.Pitch=(leg==3||leg==5)?1f:7f;app.RefreshInteraction();app.Hud.RefreshDynamic();app.Follow.Tick(1f/60,true,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);
   }
   if(leg>=goals.Count)hold++;
   yield return null;Snap(cam,rt,im,Path.Combine(dir,frame.ToString("000")+".jpg"),false);
   var q=actor.transform.position;rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{local.Length:F4},{app.Follow.Yaw:F3},{app.Follow.Pitch:F3},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4},{local.Cutaway},{app.Observe}"));frame++;
  }
  if(leg!=goals.Count||hold<48)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(WestRestEditor.Root,"Reports/"+Tag+"-film.csv"),rows);
 }
}
