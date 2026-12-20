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
[InitializeOnLoad] public static class QuietCourtFilm {
    const string Key="mp1-quiet-court-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static QuietCourtFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    
    public static void Candidate()=>Start("guest",QuietCourtEditor.Main);
    public static void ColdEast()=>Start("east-cold",QuietCourtEditor.Main);
    public static void Staff()=>Start("staff",QuietCourtEditor.Main);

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
  bool guest=Tag=="guest";int w=guest?450:800,h=guest?800:450;float yaw=guest?58:-85;
  if(Tag!="staff"){
   actor.enabled=false;actor.transform.SetPositionAndRotation(guest?new(-27,.05f,210-148):new(28,.05f,210-148),Quaternion.identity);actor.enabled=true;
  }
  Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=7;
  cam.aspect=(float)w/h;var clearance=cam.GetComponent<SiteCameraClearance>();var solvers=cam.GetComponents<RestPavilionCamera>();
  var local=solvers.Single(q=>q.volumes.Any(b=>Mathf.Abs(b.center.x+22)<.01f&&b.center.z>55));
  for(int i=0;i<150;i++){app.Follow.Tick(1f/60,guest,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);}
  var rt=new RenderTexture(w,h,24);rt.Create();var im=new Texture2D(w,h,TextureFormat.RGB24,false);
  string dir=Path.GetFullPath(Path.Combine(QuietCourtEditor.Root,"../../../.utmp/QuietCourt-live/"+Tag));Directory.CreateDirectory(dir);
  // Reproduce a normal first visit from G1 before filming the east court.
  if(Tag=="staff"){
   var journey=new List<string>{"station,x,site_y,metres,pending_textures,editor_compiling"};
   var way=new List<Vector2>{new(0,38.9f),new(39.95f,40),new(40,190)};
   for(int j=1;j<=12;j++){float t=j/18f,u=1-t;way.Add(new(40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t,190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t));}
   way.Add(new(28,210));float travelled=0;int rendered=0;
   foreach(var dest in way){
    int j=0;while(j++<3500){
     var p=actor.transform.position;var d=dest-new Vector2(p.x,p.z+148);if(d.magnitude<.052f)break;
     motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var off=actor.transform.position-p;travelled+=new Vector2(off.x,off.z).magnitude;
     app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg,2);app.Follow.Tick(1f/60,false,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);
     if(j%8==0){cam.targetTexture=rt;RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});rendered++;yield return null;}
    }
    if(j>=3500)throw new Exception("east approach stopped "+dest+" "+actor.transform.position);
    var q=actor.transform.position;journey.Add(FormattableString.Invariant($"{dest.x:F2},{q.x:F3},{q.z+148:F3},{travelled:F2},{Texture.streamingTexturePendingLoadCount},{ShaderUtil.anythingCompiling}"));
   }
   motor.HardStop();
   for(int j=0;j<100;j++){app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,yaw,3);app.Follow.Tick(1f/60,false,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);if(j%4==0)yield return null;}
   File.WriteAllLines(Path.Combine(QuietCourtEditor.Root,"Reports/east-arrival.csv"),journey);
  }
  var goals=guest?new[]{new Vector2(-20,212),new(-14,212.8f),new(-10.89f,209.5f),new(-10.89f,208.72f),new(-10.89f,210.6f),new(0,213),new(0,225.36f)}:new[]{new Vector2(17,212.5f),new(10.89f,209.6f),new(10.89f,208.73f),new(10.89f,209.7f),new(0,209.7f),new(0,204.25f),new(0,212.9f)};
  float[] headings=guest?new[]{70f,85,139,173,25,28,0,0}:new[]{-79f,-135,-171,-100,-89,-157,0,0};
  int pause=0,leg=0,hold=0,frame=0;
  var rows=new List<string>{"frame,x,site_y,foot,boom,yaw,pitch,camera_x,camera_site_y,camera_h,cutaway,leg"};
  while(hold<30&&frame<680){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;
    if(guest&&leg==4&&pause<50){motor.HardStop();pause++;}
    else if(leg<goals.Length){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.065f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*.73f,0);}else motor.HardStop();
    motor.Tick(1f/60);float desired=guest&&leg==4&&pause<50?90:headings[leg];yaw=Mathf.MoveTowardsAngle(yaw,desired,1.8f);
    app.Follow.Yaw=yaw;app.Follow.Pitch=guest&&leg==3?2:7;app.RefreshInteraction();app.Hud.RefreshDynamic();
    app.Follow.Tick(1f/60,guest,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);
   }
   if(leg>=goals.Length)hold++;yield return null;
   Snap(cam,rt,im,Path.Combine(dir,frame.ToString("000")+".jpg"),false);var q=actor.transform.position;
   rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{local.Length:F4},{app.Follow.Yaw:F3},{app.Follow.Pitch:F3},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4},{local.Cutaway},{leg}"));frame++;
  }
  if(leg!=goals.Length||hold<30)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(QuietCourtEditor.Root,"Reports/"+Tag+"-film.csv"),rows);
 }
}
