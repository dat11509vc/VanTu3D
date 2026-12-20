using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class QuietCourtOrbit {
 const string Key="quiet-court-orbit";static IEnumerator task;static int frame;
 static QuietCourtOrbit(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(QuietCourtEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Run(app);}if(!task.MoveNext())Finish(0);}catch(Exception ex){Debug.LogException(ex);Finish(5);}
 }
 static IEnumerator Run(UXApp app){
  app.TestMode=true;var samples=new List<string>{"orientation,station,index,x,site_y,pivot_z,camera_x,camera_site_y,camera_z,boom,cutaway"};
  var local=app.view.GetComponents<RestPavilionCamera>().Single(c=>c.volumes.Any(b=>Mathf.Abs(b.center.x+22)<.01f&&b.center.z>55));
  foreach(bool portrait in new[]{false,true}){
   int w=portrait?450:800,h=portrait?800:450;app.OverrideViewport(w,h,new Rect(0,0,w,h));
   foreach(var (name,x,y) in new[]{("west timber",-10.89f,208.77f),("east timber",10.89f,208.77f),("west trunk",-22.78f,205.3f),("east trunk",22.78f,205.3f)}){
    app.actor.enabled=false;app.actor.transform.position=new(x,.1f,y-148);app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
    app.Follow.Yaw=0;app.Follow.Pitch=5;for(int j=0;j<30;j++)yield return null;
    for(int i=0;i<160;i++){
     app.Follow.Yaw=i*2.25f;app.Follow.Pitch=10+40*Mathf.Sin(i*Mathf.PI/79.5f);yield return null;
     var actor=app.actor.transform.position;var cam=app.view.transform.position;
     samples.Add(FormattableString.Invariant($"{(portrait?"P":"L")},{name},{i},{actor.x:F5},{actor.z+148:F5},{actor.y+1.48f:F5},{cam.x:F5},{cam.z+148:F5},{cam.y:F5},{local.Length:F5},{local.Cutaway}"));
    }
   }
  }
  File.WriteAllLines(Path.Combine(QuietCourtEditor.Root,"Reports/orbit.csv"),samples);
  var rows=new List<string>{"feature,x,site_y,start_x,start_site_y,end_x,end_site_y,foot,hit"};
  foreach(var (kind,x,y,dx,dy) in new[]{("west seat",-10.89f,208.9f,0f,-1f),("east seat",10.89f,208.9f,0f,-1f),("west tree",-23.25f,205.3f,1f,0f),("east tree",23.25f,205.3f,-1f,0f)}){
   app.actor.enabled=false;app.actor.transform.position=new(x,.11f,y-148);app.actor.enabled=true;Physics.SyncTransforms();
   app.Motor.HardStop();for(int i=0;i<140;i++){app.Motor.SetIntent(new Vector2(dx,dy),0);app.Motor.Tick(1f/60);}app.Motor.HardStop();
   var pos=app.actor.transform.position;var dir=new Vector3(dx,0,dy);var origin=pos+Vector3.up*(kind.EndsWith("tree")?.86f:.40f);
   var actual=Physics.RaycastAll(origin,dir,1.2f,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(app.actor.transform)).OrderBy(h=>h.distance).First();
   if(!actual.collider.name.StartsWith("HC2 ")||pos.y>.2f)throw new Exception(kind+" did not stop before object "+pos+" "+actual.collider.name);
   rows.Add(FormattableString.Invariant($"{kind},{x:F3},{y:F3},{x:F3},{y:F3},{pos.x:F3},{pos.z+148:F3},{pos.y:F3},{actual.collider.name}"));
  }
  File.WriteAllLines(Path.Combine(QuietCourtEditor.Root,"Reports/contact.csv"),rows);
 }
}
