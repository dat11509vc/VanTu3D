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
[InitializeOnLoad] public static class DepartureFilm {
    const string Key="exit-walk-v26-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static DepartureFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Before()=>Start("v25",RearHallEditor.Main);
    public static void After()=>Start("v26",DepartureEditor.Main);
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
  actor.enabled=false;actor.transform.SetPositionAndRotation(new(0,3.70f,33.5f),Quaternion.identity);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<35;j++)motor.Tick(1f/60);
  
  app.OverrideViewport(450,800,new Rect(0,0,450,800));app.Follow.Yaw=0;app.Follow.Pitch=13;var clearance=cam.GetComponent<HallCameraClearance>();
  cam.aspect=450f/800;for(int i=0;i<150;i++){app.Follow.Tick(1f/60,true,false,Vector3.zero);if(clearance)clearance.Resolve(1f/60);}
  var rt=new RenderTexture(450,800,24);rt.Create();var im=new Texture2D(450,800,TextureFormat.RGB24,false);string dir=Path.GetFullPath(Path.Combine(DepartureEditor.Root,"../../../.utmp/Departure-film-"+Tag));Directory.CreateDirectory(dir);
  var rows=new List<string>{"frame,x,site_y,foot,native_zoom,observed_boom,yaw"};
  for(int i=0;i<225;i++){
   for(int j=0;j<4;j++){
    float t=(i*4+j)/60f;app.Follow.Yaw=180*Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.5f)/2.2f));
    if(t>3.7f&&actor.transform.position.z>10)motor.SetIntent(Vector2.down*.82f,0);else motor.HardStop();
    motor.Tick(1f/60);app.Follow.Tick(1f/60,true,false,Vector3.zero);if(clearance)clearance.Resolve(1f/60);
   }
   yield return null;Snap(cam,rt,im,Path.Combine(dir,i.ToString("000")+".jpg"),false);
   var at=actor.transform.position;rows.Add(FormattableString.Invariant($"{i},{at.x:F4},{at.z+148:F4},{at.y:F4},{app.Follow.ActualDistance:F4},{(clearance?clearance.ObservedLength:app.Follow.ActualDistance):F4},{app.Follow.Yaw:F3}"));
  }
  cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);File.WriteAllLines(Path.Combine(DepartureEditor.Root,"Reports/film-"+Tag+".csv"),rows);
 }
}
