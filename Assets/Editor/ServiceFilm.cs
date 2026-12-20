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
[InitializeOnLoad] public static class ServiceFilm {
    const string Key="mp1-visitor-service-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static ServiceFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    
    public static void Candidate()=>Start("guest",VisitorServiceEditor.Main);
    public static void Staff()=>Start("staff",VisitorServiceEditor.Main);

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
  bool guest=Tag=="guest";int w=guest?450:800,h=guest?800:450;float yaw=guest?18:-96;
  actor.enabled=false;actor.transform.SetPositionAndRotation(guest?new(30,.05f,24.8f-148):new(82,.05f,33-148),Quaternion.identity);actor.enabled=true;
  Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=7;
  cam.aspect=(float)w/h;var clearance=cam.GetComponent<SiteCameraClearance>();var solvers=cam.GetComponents<RestPavilionCamera>();
  var local=solvers.Single(q=>q.volumes.Any(b=>b.center.x>72&&b.center.z<-100));
  for(int i=0;i<150;i++){app.Follow.Tick(1f/60,guest,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);}
  var rt=new RenderTexture(w,h,24);rt.Create();var im=new Texture2D(w,h,TextureFormat.RGB24,false);
  string dir=Path.GetFullPath(Path.Combine(VisitorServiceEditor.Root,"../../../.utmp/VisitorService-film/"+Tag));Directory.CreateDirectory(dir);
  var goals=guest?new[]{new Vector2(30,28.7f),new(33,28.66f),new(42.9f,27.27f),new(52.4f,26.25f),new(57.65f,26.25f),new(57.65f,29.83f),new(59.75f,29.83f),new(60.24f,28.11f),new(59.75f,29.83f),new(57.65f,29.83f),new(57.65f,26.25f),new(54.75f,26.25f),new(54.75f,38.6f)}:new[]{new Vector2(82,31.6f),new(76.05f,31.6f),new(76.05f,23.65f),new(72.98f,23.65f)};
  float[] headings=guest?new[]{30f,85,94,95,86,10,85,150,0,-89,-175,-92,0,0}:new[]{-103f,-95,-175,-91,-91};
  int pause=0,leg=0,hold=0,frame=0;
  var rows=new List<string>{"frame,x,site_y,foot,boom,yaw,pitch,camera_x,camera_site_y,camera_h,cutaway,leg"};
  while(hold<30&&frame<680){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;
    if(guest&&leg==8&&pause<50){motor.HardStop();pause++;}
    else if(leg<goals.Length){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.065f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*.73f,0);}else motor.HardStop();
    motor.Tick(1f/60);float desired=guest&&leg==8&&pause<50?116:headings[leg];yaw=Mathf.MoveTowardsAngle(yaw,desired,1.8f);
    app.Follow.Yaw=yaw;app.Follow.Pitch=guest&&leg>=4&&leg<=11?2:7;app.RefreshInteraction();app.Hud.RefreshDynamic();
    app.Follow.Tick(1f/60,guest,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);
   }
   if(leg>=goals.Length)hold++;yield return null;
   Snap(cam,rt,im,Path.Combine(dir,frame.ToString("000")+".jpg"),false);var q=actor.transform.position;
   rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{local.Length:F4},{app.Follow.Yaw:F3},{app.Follow.Pitch:F3},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4},{local.Cutaway},{leg}"));frame++;
  }
  if(leg!=goals.Length||hold<30)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(VisitorServiceEditor.Root,"Reports/"+Tag+"-film.csv"),rows);
 }
}
