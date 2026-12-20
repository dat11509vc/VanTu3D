using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class NorthCourtOrbit {
 const string Key="north-court-orbit";static IEnumerator task;static int frame;
 static NorthCourtOrbit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(NorthCourtEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Run(app);}if(!task.MoveNext())Finish(0);}catch(Exception ex){Debug.LogException(ex);Finish(5);}
 }
 static IEnumerator Run(UXApp app){
  app.TestMode=true;var samples=new List<string>{"orientation,station,index,x,site_y,pivot_z,camera_x,camera_site_y,camera_z,boom,cutaway"};
  var local=app.view.GetComponents<RestPavilionCamera>().Single(c=>c.volumes.Any(b=>b.center.x< -72&&b.center.z>42));
  foreach(bool portrait in new[]{false,true}){
   int w=portrait?450:800,h=portrait?800:450;app.OverrideViewport(w,h,new Rect(0,0,w,h));
   foreach(var (name,x,y) in new[]{("screen",-50.55f,198f),("west-door",-74.24f,198f),("landing",-76.05f,198f),("ramp",-76f,194f)}){
    app.actor.enabled=false;app.actor.transform.position=new(x,name=="screen"?.032f:name=="ramp"?.28f:.489f,y-148);app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
    app.Follow.Yaw=0;app.Follow.Pitch=5;for(int j=0;j<30;j++)yield return null;
    for(int i=0;i<160;i++){
     app.Follow.Yaw=i*2.25f;app.Follow.Pitch=10+40*Mathf.Sin(i*Mathf.PI/79.5f);yield return null;
     var actor=app.actor.transform.position;var cam=app.view.transform.position;
     samples.Add(FormattableString.Invariant($"{(portrait?"P":"L")},{name},{i},{actor.x:F5},{actor.z+148:F5},{actor.y+1.48f:F5},{cam.x:F5},{cam.z+148:F5},{cam.y:F5},{local.Length:F5},{local.Cutaway}"));
    }
   }
  }
  File.WriteAllLines(Path.Combine(NorthCourtEditor.Root,"Reports/orbit.csv"),samples);
 }
}
