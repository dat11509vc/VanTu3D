using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class EastWorksOrbit {
 const string Key="east-works-orbit";static IEnumerator task;static int frame;
 static EastWorksOrbit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(EastWorksEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Run(app);}if(!task.MoveNext())Finish(0);}catch(Exception ex){Debug.LogException(ex);Finish(5);}
 }
 static IEnumerator Run(UXApp app){
  app.TestMode=true;var samples=new List<string>{"orientation,station,index,x,site_y,pivot_z,camera_x,camera_site_y,camera_z,boom,cutaway"};
  var local=app.view.GetComponents<RestPavilionCamera>().Single(c=>c.volumes.Any(b=>Mathf.Abs(b.center.x-65)<.01f&&Mathf.Abs(b.center.z-52)<.01f));
  foreach(bool portrait in new[]{false,true}){
   int w=portrait?450:800,h=portrait?800:450;app.OverrideViewport(w,h,new Rect(0,0,w,h));
   foreach(var (name,x,y) in new[]{("door",72.49f,200f),("inside",73.37f,201.86f),("turn",76.37f,200f),("ramp",76.37f,196f),("west",55.45f,197.5f)}){
    app.actor.enabled=false;app.actor.transform.position=new(x,.49f,y-148);app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
    app.Follow.Yaw=0;app.Follow.Pitch=5;for(int j=0;j<30;j++)yield return null;
    for(int i=0;i<160;i++){
     app.Follow.Yaw=i*2.25f;app.Follow.Pitch=10+40*Mathf.Sin(i*Mathf.PI/79.5f);yield return null;
     var actor=app.actor.transform.position;var cam=app.view.transform.position;
     samples.Add(FormattableString.Invariant($"{(portrait?"P":"L")},{name},{i},{actor.x:F5},{actor.z+148:F5},{actor.y+1.48f:F5},{cam.x:F5},{cam.z+148:F5},{cam.y:F5},{local.Length:F5},{local.Cutaway}"));
    }
   }
  }
  File.WriteAllLines(Path.Combine(EastWorksEditor.Root,"Reports/orbit.csv"),samples);
 }
}
