using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class WestBellEye {
 const string Key="west-rest-game-camera";static int frame;static IEnumerator task;
 static WestBellEye(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(WestRestEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void End(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Run(app);}if(!task.MoveNext())End(0);}
  catch(Exception e){Debug.LogException(e);End(5);}
 }
 static void Photo(Camera cam,string name,int w,int h){
  var rt=RenderTexture.GetTemporary(w,h,24);var active=RenderTexture.active;var previous=cam.targetTexture;cam.targetTexture=rt;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(WestRestEditor.Root,"Views",name+".png"),tex.EncodeToPNG());
  cam.targetTexture=previous;RenderTexture.active=active;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(rt);
 }
 static IEnumerator Run(UXApp app){
  var rows=new List<string>{"layout,name,boom,cutaway,actor_x,actor_site_y,camera_x,camera_y,camera_h"};
  app.TestMode=true;var actor=app.actor;var cam=app.view;var local=cam.GetComponents<RestPavilionCamera>().Single(q=>q.volumes.Any(b=>b.center.x< -55));
  var bronze=GameObject.Find("BellSkin__Cast").GetComponent<MeshRenderer>();bronze.shadowCastingMode=ShadowCastingMode.Off;
  var avatar=actor.GetComponentsInChildren<Renderer>(true);
  foreach(bool portrait in new[]{true,false}){
   int w=portrait?450:800,h=portrait?800:450;app.OverrideViewport(w,h,new Rect(0,0,w,h));
   foreach(var (name,x,y) in new[]{("open",-63.50f,147.91f),("screen",-58.5f,147.91f),("terrace",-58.15f,140.10f),("away",-58.5f,147.91f),("outside",-57.6f,144.0f)}){
    actor.enabled=false;actor.transform.position=new(x,.49f,y-148);actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
    app.Follow.Yaw=name=="away"?90f:Mathf.Atan2(-59-x,110-y)*Mathf.Rad2Deg;app.Follow.Pitch=1;
    for(int i=0;i<85;i++)yield return null;
    var pos=actor.transform.position;rows.Add(FormattableString.Invariant($"{(portrait?"P":"L")},{name},{local.Length:F4},{local.Cutaway},{pos.x:F4},{pos.z+148:F4},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4}"));
    var state=avatar.Select(a=>a.forceRenderingOff).ToArray();
    foreach(string mode in new[]{"normal","observe","clear"}){
     bool reference=mode=="clear";if(app.Observe!=(mode=="observe"))app.ToggleObserve();app.Hud.RefreshDynamic();
     for(int i=0;i<avatar.Length;i++)avatar[i].forceRenderingOff=reference||state[i];
     foreach(bool show in new[]{true,false}){
      bronze.forceRenderingOff=!show;Photo(cam,"play-"+name+"-"+(portrait?"P":"L")+"-"+mode+"-"+(show?"on":"off"),w,h);
      for(int i=0;i<avatar.Length;i++)if(avatar[i].forceRenderingOff!=(reference||state[i]))throw new Exception("avatar render state leaked");
     }
    }
    bronze.forceRenderingOff=false;for(int i=0;i<avatar.Length;i++)avatar[i].forceRenderingOff=state[i];
   }
  }
  File.WriteAllLines(Path.Combine(WestRestEditor.Root,"Reports/game-camera.csv"),rows);
 }
}
