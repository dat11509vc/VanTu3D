using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class ServiceOrbit {
 const string Key="visitor-service-orbit-test";static IEnumerator task;static int frame;
 static ServiceOrbit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(VisitorServiceEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Run(app);}if(!task.MoveNext())Finish(0);}catch(Exception ex){Debug.LogException(ex);Finish(5);}
 }
 static IEnumerator Run(UXApp app){
  app.TestMode=true;var samples=new List<string>{"orientation,station,index,x,site_y,pivot_z,camera_x,camera_site_y,camera_z,boom,cutaway"};
  var local=app.view.GetComponents<RestPavilionCamera>().Single(c=>c.volumes.Any(b=>b.center.x>72&&b.center.z< -100));
  foreach(bool portrait in new[]{false,true}){
   int w=portrait?450:800,h=portrait?800:450;app.OverrideViewport(w,h,new Rect(0,0,w,h));
   foreach(var (name,x,y) in new[]{("porch",54.75f,26.25f),("lobby",57.65f,26.25f),("turn",59.75f,29.83f),("staff",75.95f,23.60f)}){
    app.actor.enabled=false;app.actor.transform.position=new(x,.489f,y-148);app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
    app.Follow.Yaw=0;app.Follow.Pitch=5;for(int j=0;j<30;j++)yield return null;
    for(int i=0;i<160;i++){
     app.Follow.Yaw=i*2.25f;app.Follow.Pitch=10+40*Mathf.Sin(i*Mathf.PI/79.5f);yield return null;
     var actor=app.actor.transform.position;var cam=app.view.transform.position;
     samples.Add(FormattableString.Invariant($"{(portrait?"P":"L")},{name},{i},{actor.x:F5},{actor.z+148:F5},{actor.y+1.48f:F5},{cam.x:F5},{cam.z+148:F5},{cam.y:F5},{local.Length:F5},{local.Cutaway}"));
    }
   }
  }
  File.WriteAllLines(Path.Combine(VisitorServiceEditor.Root,"Reports/orbit.csv"),samples);
 }
}
