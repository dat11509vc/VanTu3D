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
[InitializeOnLoad] public static class LotusMiddleFilm {
    const string Key="lotus-middle-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static LotusMiddleFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){LotusMiddleEditor.ConfigureTest();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    
    public static void Landscape()=>Start("landscape",LotusMiddleEditor.Main);
    public static void Portrait()=>Start("portrait",LotusMiddleEditor.Main);
    static void Done(int rc){LotusMiddleEditor.RestoreTest();SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<18;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var actor=app.actor;var motor=app.Motor;var cam=app.view;
  bool portrait=Tag=="portrait"; int w=portrait?324:576,h=portrait?576:324;float yaw=-90;
  var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);
  Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=yaw;app.Follow.Pitch=7;
  cam.aspect=(float)w/h;var clearance=cam.GetComponent<SiteCameraClearance>();var solvers=cam.GetComponents<RestPavilionCamera>();
  
  for(int i=0;i<150;i++){app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);}
  var rt=new RenderTexture(w,h,24);rt.Create();var im=new Texture2D(w,h,TextureFormat.RGB24,false);
  string dir=Path.Combine(File.ReadAllText(Path.Combine(LotusMiddleEditor.Root,"Reports/capture-location.txt")).Trim(),Tag);Directory.CreateDirectory(dir);
  // Walk from the saved G1 spawn before recording the porch.
  {
   var journey=new List<string>{"station,x,site_y,metres,pending_textures,editor_compiling"};
   var way=new List<Vector2>{new(0,40),new(-35,40),new(-35,62)};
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
   File.WriteAllLines(Path.Combine(LotusMiddleEditor.Root,"Reports/"+Tag+"-arrival.csv"),journey);
  }
  var goals=new[]{new Vector2(-44,62),new(-35,62)};
  app.Follow.Pinch(900,450);while(!pond.Bound)yield return null;var band=UnityEngine.Object.FindAnyObjectByType<LotusMiddleBand>();if(!band)throw new Exception("missing middle band");
  // Keep the native default boom and avatar; use the accepted walking camera.
  Directory.CreateDirectory(Path.Combine(dir,"old"));Directory.CreateDirectory(Path.Combine(dir,"fresh"));
  int pause=0,leg=0,hold=0,frame=0;
  var rows=new List<string>{"frame,x,site_y,foot,boom,yaw,pitch,camera_x,camera_site_y,camera_h,avatar_hidden,leg,full_enabled_triangles,middle_enabled_triangles,reference_frustum_triangles,middle_frustum_triangles,reflection_enabled_triangles,high_clusters,middle_clusters,fov"};
  while(hold<30&&frame<1200){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;
    bool looking=leg==1 && pause<120;
    if(looking){motor.HardStop();pause++;}
    else if(leg<goals.Length){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.065f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*Mathf.Min(.45f,d.magnitude*7),0);}else motor.HardStop();
    motor.Tick(1f/60);
    float desired=-90;
    yaw=Mathf.MoveTowardsAngle(yaw,desired,1.6f);app.Follow.Yaw=yaw;app.Follow.Pitch=Mathf.MoveTowards(app.Follow.Pitch,7,.6f);
    app.RefreshInteraction();app.Hud.RefreshDynamic();
    app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);foreach(var solver in solvers)solver.Resolve(1f/60);
   }
   if(leg>=goals.Length)hold++;yield return null;
   Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f+frame/15f);pond.Evaluate(cam.transform.position);
   var planes=GeometryUtility.CalculateFrustumPlanes(cam);var renderers=pond.distant.Concat(band.targets.Select(x=>x.GetComponent<MeshRenderer>())).ToArray();
   int Count(bool frustum)=>renderers.Where(r=>r.enabled&&(!frustum||GeometryUtility.TestPlanesAABB(planes,r.bounds))).Sum(r=>(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3);
   band.referenceOnly=true;band.Evaluate(cam.transform.position);int high=Count(false),highVisible=Count(true);Snap(cam,rt,im,Path.Combine(dir,"old",frame.ToString("000")+".jpg"),false);
   band.referenceOnly=false;band.Evaluate(cam.transform.position);int middle=Count(false),middleVisible=Count(true);Snap(cam,rt,im,Path.Combine(dir,"fresh",frame.ToString("000")+".jpg"),false);
   int reflected=pond.reflected.Where(r=>r.enabled).Sum(r=>(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3);var q=actor.transform.position;
   rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{app.Follow.ActualDistance:F4},{app.Follow.Yaw:F3},{app.Follow.Pitch:F3},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4},{app.Follow.AvatarHidden},{leg},{high},{middle},{highVisible},{middleVisible},{reflected},{band.NearCount},{band.MiddleCount},{cam.fieldOfView:F3}"));frame++;
  }
  if(leg!=goals.Length||hold<30)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(LotusMiddleEditor.Root,"Reports/"+Tag+"-film.csv"),rows);
 }
}


