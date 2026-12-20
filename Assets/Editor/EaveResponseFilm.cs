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
[InitializeOnLoad] public static class EaveResponseFilm {
    const string Key="eave-response-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static EaveResponseFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    
    public static void Landscape()=>Start("landscape",EaveResponseEditor.Main);
    public static void Portrait()=>Start("portrait",EaveResponseEditor.Main);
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
  bool portrait=Tag=="portrait"; int w=portrait?324:576,h=portrait?576:324;float yaw=90;
  var root=GameObject.Find("R35 exterior");var bindings=File.ReadAllLines(EaveResponseEditor.Root+"/Reports/materials.csv").Skip(1).Select(x=>x.Split(',')).Select(x=>(mr:root.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name==x[0]&&r.enabled),slot:int.Parse(x[1]),old:AssetDatabase.LoadAssetAtPath<Material>(x[3]),fresh:AssetDatabase.LoadAssetAtPath<Material>(x[4]))).ToArray();
  void Swap(bool fresh){foreach(var b in bindings){var mats=b.mr.sharedMaterials;mats[b.slot]=fresh?b.fresh:b.old;b.mr.sharedMaterials=mats;}}
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);
  Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=7;
  cam.aspect=(float)w/h;var clearance=cam.GetComponent<SiteCameraClearance>();var solvers=cam.GetComponents<RestPavilionCamera>();
  
  for(int i=0;i<150;i++){app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);}
  var rt=new RenderTexture(w,h,24);rt.Create();var im=new Texture2D(w,h,TextureFormat.RGB24,false);
  string dir=Path.Combine(File.ReadAllText(Path.Combine(EaveResponseEditor.Root,"Reports/capture-location.txt")).Trim(),Tag);Directory.CreateDirectory(dir);
  // Walk from the saved G1 spawn before recording the porch.
  {
   var journey=new List<string>{"station,x,site_y,metres,pending_textures,editor_compiling"};
   var way=new List<Vector2>{new(0,164.9f),new(0,168.42f),new(-23.5f,168.42f)};
   float travelled=0;int rendered=0;
   foreach(var dest in way){
    int j=0;while(j++<3500){
     var p=actor.transform.position;var d=dest-new Vector2(p.x,p.z+148);if(d.magnitude<.052f)break;
     motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var off=actor.transform.position-p;travelled+=new Vector2(off.x,off.z).magnitude;
     app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg,2);app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);
     if(j%12==0){cam.targetTexture=rt;RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});rendered++;yield return null;}
    }
    if(j>=3500)throw new Exception("porch approach stopped "+dest+" "+actor.transform.position);
    var q=actor.transform.position;journey.Add(FormattableString.Invariant($"{dest.x:F2},{q.x:F3},{q.z+148:F3},{travelled:F2},{Texture.streamingTexturePendingLoadCount},{ShaderUtil.anythingCompiling}"));
   }
   motor.HardStop();
   for(int j=0;j<100;j++){app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,yaw,3);app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);if(j%4==0)yield return null;}
   File.WriteAllLines(Path.Combine(EaveResponseEditor.Root,"Reports/"+Tag+"-arrival.csv"),journey);
  }
  var goals=new[]{new Vector2(-14,168.42f),new(0,168.42f),new(14,168.42f),new(23.5f,168.42f)};
  app.Follow.Pinch(900,450);
  Directory.CreateDirectory(Path.Combine(dir,"old"));Directory.CreateDirectory(Path.Combine(dir,"fresh"));
  int leg=0,hold=0,frame=0;int[] pauses=new int[5];
  var rows=new List<string>{"frame,x,site_y,foot,boom,yaw,pitch,camera_x,camera_site_y,camera_h,avatar_hidden,leg,fov"};
  while(hold<30&&frame<1200){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;
    bool looking=leg>0 && leg<4 && pauses[leg]<105;
    if(looking){motor.HardStop();pauses[leg]++;}
    else if(leg<goals.Length){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.065f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*Mathf.Min(.73f,d.magnitude*7),0);}else motor.HardStop();
    motor.Tick(1f/60);
    float desired=looking?0:90;
    yaw=Mathf.MoveTowardsAngle(yaw,desired,1.6f);app.Follow.Yaw=yaw;app.Follow.Pitch=Mathf.MoveTowards(app.Follow.Pitch,looking?-48:-12,.9f);
    app.RefreshInteraction();app.Hud.RefreshDynamic();
    app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);
   }
   if(leg>=goals.Length)hold++;yield return null;
   Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
   Swap(false);Snap(cam,rt,im,Path.Combine(dir,"old",frame.ToString("000")+".jpg"),false);
   Swap(true);Snap(cam,rt,im,Path.Combine(dir,"fresh",frame.ToString("000")+".jpg"),false);
   var q=actor.transform.position;rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{app.Follow.ActualDistance:F4},{app.Follow.Yaw:F3},{app.Follow.Pitch:F3},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4},{app.Follow.AvatarHidden},{leg},{cam.fieldOfView:F3}"));frame++;
  }
  if(leg!=goals.Length||hold<30)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(EaveResponseEditor.Root,"Reports/"+Tag+"-film.csv"),rows);
 }
}


