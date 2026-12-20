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
[InitializeOnLoad] public static class LakesideBellFilm {
    const string Key="visit-lakeside-bell";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static LakesideBellFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){LakesideBellEditor.ConfigureScenes();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Visit()=>Start("GChu1",LakesideBellEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);LakesideBellEditor.ConfigureScenes();EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<18;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var actor=app.actor;var motor=app.Motor;var cam=app.view;
  actor.enabled=false;actor.transform.SetPositionAndRotation(new(-59,.04f,-51),Quaternion.identity);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();
  app.OverrideViewport(450,800,new Rect(0,0,450,800));app.Follow.Yaw=0;app.Follow.Pitch=3;app.Follow.Pinch(500,800);app.Follow.Pinch(-75,800);
  for(int i=0;i<150;i++)app.Follow.Tick(1f/60,false,false,Vector3.zero);
  var rt=new RenderTexture(450,800,24);rt.Create();var im=new Texture2D(450,800,TextureFormat.RGB24,false);string dir=Path.GetFullPath(Path.Combine(LakesideBellEditor.Root,"../../../.utmp/LakesideBell-film"));Directory.CreateDirectory(dir);
  var goals=new List<Vector2>{new(-59,105.45f),new(-57.4f,105.6f),new(-57.4f,109.8f)};
  int leg=0,hold=0,frame=0;var rows=new List<string>{"frame,x,site_y,foot,boom,yaw"};
  while(hold<62&&frame<500){
   for(int j=0;j<4;j++){
    var p=actor.transform.position;if(leg<goals.Count){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.07f)leg++;else motor.SetIntent(d.normalized*.75f,0);}else motor.HardStop();
    motor.Tick(1f/60);var at=actor.transform.position;float yaw=Mathf.Atan2(-59-at.x,110-at.z-148)*Mathf.Rad2Deg;
    app.Follow.Yaw=Mathf.LerpAngle(app.Follow.Yaw,yaw,.07f);app.Follow.Pitch=Mathf.Lerp(3,-12,Mathf.SmoothStep(0,1,hold/45f));app.Follow.Tick(1f/60,false,false,Vector3.zero);
   }
   if(leg>=goals.Count)hold++;
   yield return null;Snap(cam,rt,im,Path.Combine(dir,frame.ToString("000")+".jpg"),false);var q=actor.transform.position;rows.Add(FormattableString.Invariant($"{frame},{q.x:F4},{q.z+148:F4},{q.y:F4},{app.Follow.ActualDistance:F4},{app.Follow.Yaw:F3}"));frame++;
  }
  if(leg!=goals.Count||hold<62)throw new Exception("walk incomplete");cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(LakesideBellEditor.Root,"Reports/film.csv"),rows);
  actor.enabled=false;actor.transform.position=new Vector3(-77.2f,.04f,-80);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
  foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  cam.transform.position=new Vector3(-77.2f,1.65f,-80);cam.transform.LookAt(new Vector3(-59,5.25f,-38));
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.Inspect(cam.transform.position);
  var water=GameObject.Find("Pond__Water").GetComponent<MeshRenderer>();var baseline=water.sharedMaterial;
  if(AssetDatabase.GetAssetPath(baseline)!="Assets/LakesideBell/Pond water.mat")throw new Exception("reflection material");
  var previous=AssetDatabase.LoadAssetAtPath<Texture>("Assets/BellStudy/Horizon.png");var oldAtlas=new Material(baseline);oldAtlas.SetTexture("_Horizon",previous);
  pond.observer=cam.transform;double deadline=EditorApplication.timeSinceStartup+25;while(!pond.Bound&&EditorApplication.timeSinceStartup<deadline)yield return null;if(!pond.Bound)throw new Exception("pond detail at water");for(int j=0;j<35;j++)yield return null;
  foreach(bool vertical in new[]{false,true}){
   var shot=new RenderTexture(vertical?540:960,vertical?960:540,24);shot.Create();var photo=new Texture2D(shot.width,shot.height,TextureFormat.RGB24,false);
   cam.aspect=shot.width/(float)shot.height;cam.fieldOfView=2*Mathf.Atan(18f/27/(vertical?1:cam.aspect))*Mathf.Rad2Deg;
   foreach(bool prior in new[]{true,false}){water.sharedMaterial=prior?oldAtlas:baseline;Snap(cam,shot,photo,Path.Combine(LakesideBellEditor.Root,"Views", (prior?"prior-reflection":"across-water")+(vertical?"-P.png":"-L.png")),true);}
   cam.targetTexture=null;shot.Release();UnityEngine.Object.Destroy(photo);
  }
  water.sharedMaterial=baseline;UnityEngine.Object.Destroy(oldAtlas);
 }
}
