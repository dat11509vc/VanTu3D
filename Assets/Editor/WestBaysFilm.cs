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
[InitializeOnLoad] public static class WestBaysFilm {
    const string Key="west-bays-walk-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static WestBaysFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){WestBaysEditor.ConfigureScenes();EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Visit()=>Start("W1",WestBaysEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);WestBaysEditor.ConfigureScenes();EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
 static IEnumerator Go(UXApp app){
  for(int j=0;j<18;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var actor=app.actor;var motor=app.Motor;var w=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();var cam=app.view;
  var rows=new List<string>{"mode,frame,x,site_y,foot,yaw,boom"};app.OverrideViewport(720,405,new Rect(0,0,720,405));var rt=new RenderTexture(720,405,24);rt.Create();var tex=new Texture2D(720,405,TextureFormat.RGB24,false);
  foreach(int mode in new[]{1,0}){
   actor.enabled=false;actor.transform.SetPositionAndRotation(new Vector3(-48,.19f,-28.8f),Quaternion.identity);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<40;j++)motor.Tick(1f/60);
   var until=EditorApplication.timeSinceStartup+20;while(!w.Bound&&EditorApplication.timeSinceStartup<until)yield return null;if(!w.Bound)throw new Exception("close level");w.display.ForceLOD(mode);
   app.Follow.Pitch=-8;app.Follow.Yaw=4;app.Follow.Pinch(400,405);app.Follow.Pinch(-42,405);
   for(int j=0;j<180;j++)app.Follow.Tick(1f/60,false,false,Vector3.zero);string name=mode==1?"v18":"v19";
   string dir=Path.GetFullPath(Path.Combine(WestBaysEditor.Root,"../../../.utmp/WestBays-film",name));Directory.CreateDirectory(dir);
   var targets=new[]{new Vector2(-48,130.5f),new Vector2(-39,130.5f)};int leg=0;
   for(int i=0;i<210;i++){
    for(int j=0;j<4;j++){
     var p=actor.transform.position;if(leg<targets.Length){var d=targets[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.09f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*.79f,0);}
     motor.Tick(1f/60);float t=Mathf.InverseLerp(125,131.4f,actor.transform.position.z+148);
     app.Follow.Yaw=Mathf.Lerp(4,51,Mathf.SmoothStep(0,1,t));app.Follow.Pitch=Mathf.Lerp(-8,-9,t);app.Follow.Tick(1f/60,false,false,Vector3.zero);
    }
    yield return null;Snap(cam,rt,tex,Path.Combine(dir,i.ToString("000")+".jpg"),false);var at=actor.transform.position;rows.Add(FormattableString.Invariant($"{name},{i},{at.x:F4},{at.z+148:F4},{at.y:F4},{app.Follow.Yaw:F3},{app.Follow.ActualDistance:F3}"));
   }
   if(leg!=2)throw new Exception("did not exit gallery "+actor.transform.position);
  }
  w.display.ForceLOD(-1);cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(tex);File.WriteAllLines(Path.Combine(WestBaysEditor.Root,"Reports/film.csv"),rows);
 }
}
