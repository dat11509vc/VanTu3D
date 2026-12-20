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
[InitializeOnLoad] public static class GardenWalkFilm {
    const string Key="east-shade-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static GardenWalkFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    
    public static void Portrait()=>Start("guest",EastShadeEditor.Main);

    public static void Landscape()=>Start("staff",EastShadeEditor.Main);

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
  bool guest=Tag=="guest";int w=guest?450:800,h=guest?800:450;float yaw=guest?195:48;
  Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=7;
  cam.aspect=(float)w/h;var clearance=cam.GetComponent<SiteCameraClearance>();var solvers=cam.GetComponents<RestPavilionCamera>();
  
  for(int i=0;i<150;i++){app.Follow.Tick(1f/60,guest,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);}
  var rt=new RenderTexture(w,h,24);rt.Create();var im=new Texture2D(w,h,TextureFormat.RGB24,false);
  string dir=Path.GetFullPath(Path.Combine(EastShadeEditor.Root,"../../../.utmp/EastShade-live/"+Tag));Directory.CreateDirectory(dir);
  // Walk from the saved G1 spawn before recording the porch.
  {
   var journey=new List<string>{"station,x,site_y,metres,pending_textures,editor_compiling"};
   var way=new List<Vector2>{new(0,40),new(40,40),new(40,94)};
   if(!guest)way.AddRange(new[]{new Vector2(40,99),new(51.5f,99)});
   if(guest)way.AddRange(new[]{new Vector2(40,109.8f),new(55,109.8f),new(55,117)});
   float travelled=0;int rendered=0;
   foreach(var dest in way){
    int j=0;while(j++<3500){
     var p=actor.transform.position;var d=dest-new Vector2(p.x,p.z+148);if(d.magnitude<.052f)break;
     motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var off=actor.transform.position-p;travelled+=new Vector2(off.x,off.z).magnitude;
     app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg,2);app.Follow.Tick(1f/60,false,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);
     if(j%12==0){cam.targetTexture=rt;RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});rendered++;yield return null;}
    }
    if(j>=3500)throw new Exception("porch approach stopped "+dest+" "+actor.transform.position);
    var q=actor.transform.position;journey.Add(FormattableString.Invariant($"{dest.x:F2},{q.x:F3},{q.z+148:F3},{travelled:F2},{Texture.streamingTexturePendingLoadCount},{ShaderUtil.anythingCompiling}"));
   }
   motor.HardStop();
   for(int j=0;j<100;j++){app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,yaw,3);app.Follow.Tick(1f/60,false,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);if(j%4==0)yield return null;}
   File.WriteAllLines(Path.Combine(EastShadeEditor.Root,"Reports/"+Tag+"-arrival.csv"),journey);
  }
  var goals=guest?new[]{new Vector2(55.0000f,109.8000f),new Vector2(48.2000f,108.6000f),new Vector2(48.3418f,107.5639f),new Vector2(48.7156f,106.6109f),new Vector2(49.2441f,105.7119f),new Vector2(49.8500f,104.8375f),new Vector2(50.4559f,103.9584f),new Vector2(50.9844f,103.0453f),new Vector2(51.3582f,102.0689f),new Vector2(51.5000f,101.0000f),new Vector2(51.5000f,99.0000f),new Vector2(40.0000f,99.0000f)}:new[]{new Vector2(51.5000f,101.0000f),new Vector2(51.3582f,102.0689f),new Vector2(50.9844f,103.0453f),new Vector2(50.4559f,103.9584f),new Vector2(49.8500f,104.8375f),new Vector2(49.2441f,105.7119f),new Vector2(48.7156f,106.6109f),new Vector2(48.3418f,107.5639f),new Vector2(48.2000f,108.6000f),new Vector2(55.0000f,109.8000f),new Vector2(55.0000f,117.0000f),new Vector2(55.0000f,109.8000f),new Vector2(40.0000f,109.8000f),new Vector2(40.0000f,136.0000f),new Vector2(48.0000f,136.0000f),new Vector2(48.0000f,140.6500f)};
  int pause=0,leg=0,hold=0,frame=0;
  var rows=new List<string>{"frame,x,site_y,foot,boom,yaw,pitch,camera_x,camera_site_y,camera_h,avatar_hidden,leg"};
  while(hold<30&&frame<1200){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;
    bool looking=leg==(guest?6:5) && pause<130;
    if(looking){motor.HardStop();pause++;if(guest&&pause==1)app.Follow.Pinch(450,450);}
    else if(leg<goals.Length){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.065f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*.68f,0);}else motor.HardStop();
    motor.Tick(1f/60);
    float desired=guest?(leg<2?203:leg<7?203:252):(leg<3?47:leg<9?20:leg<11?0:leg<13?-69:15);
    if(looking)desired=guest?-33:67;
    yaw=Mathf.MoveTowardsAngle(yaw,desired,1.9f);app.Follow.Yaw=yaw;app.Follow.Pitch=Mathf.MoveTowards(app.Follow.Pitch,looking?(guest?-5:12):6,.6f);
    app.RefreshInteraction();app.Hud.RefreshDynamic();
    app.Follow.Tick(1f/60,guest,false,Vector3.zero);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);
   }
   if(leg>=goals.Length)hold++;yield return null;
   Snap(cam,rt,im,Path.Combine(dir,frame.ToString("000")+".jpg"),false);var q=actor.transform.position;
   rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{app.Follow.ActualDistance:F4},{app.Follow.Yaw:F3},{app.Follow.Pitch:F3},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4},{app.Follow.AvatarHidden},{leg}"));frame++;
  }
  if(leg!=goals.Length||hold<30)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(EastShadeEditor.Root,"Reports/"+Tag+"-film.csv"),rows);
 }
}

