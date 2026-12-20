using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class EastWorksFit {
 const string Key="east-works-fit";static IEnumerator task;static int frame;
 static EastWorksFit(){EditorApplication.update+=Tick;}
 public static void Study()=>Start(false);
 public static void Original()=>Start(true);
 static void Start(bool old){EditorSceneManager.OpenScene(old?WorksEditor.Main:EastWorksEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Run(app);}if(!task.MoveNext())Finish(0);}catch(Exception ex){Debug.LogException(ex);Finish(5);}
 }

 static IEnumerator Run(UXApp app){
  var pipeline=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=pipeline;
  bool old=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==WorksEditor.Main;
  string tag=old?"UT1":"v42";var actor=app.actor;var motor=app.Motor;
  float centre=old?202.60f:200f,toe=centre-9.2f;
  var checks=new List<string>{"phase,index,x,site_y,yaw,unsupported_samples,blocked,hit"};
  var walks=new List<string>{"route,station,x,site_y,foot,metres"};
  void Sample(string phase,int i,float x,float y,float yaw){
   var rotation=Quaternion.Euler(0,yaw,0);var centre3=new Vector3(x,.45f,y-148);
   var h=Physics.OverlapBox(centre3+Vector3.up*.61f,new(.45f,.58f,.8f),rotation,~0,QueryTriggerInteraction.Ignore)
     .Where(c=>!c.transform.IsChildOf(actor.transform)).ToArray();int unsupported=0;
   foreach(float dx in new[]{-.45f,0f,.45f})foreach(float dz in new[]{-.80f,0f,.80f}){
    var at=centre3+rotation*new Vector3(dx,.17f,dz);
    if(!Physics.Raycast(at,Vector3.down,out var hit,.21f,~0,QueryTriggerInteraction.Ignore)||Mathf.Abs(hit.point.y-.45f)>.005f)unsupported++;
   }
   checks.Add(FormattableString.Invariant($"{phase},{i},{x:F3},{y:F3},{yaw:F2},{unsupported},{h.Length},{string.Join(" / ",h.Select(c=>c.name))}"));
  }
  for(int i=0;i<=90;i+=2)Sample("turn",i,76.34f,centre,-i);
  for(int i=0;i<=34;i++)Sample("enter",i,76.34f-i*.09f,centre,-90);
  var reset=new Action<float,float>((x,y)=>{actor.enabled=false;actor.transform.position=new Vector3(x,.065f,y-148);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<30;j++)motor.Tick(1f/60f);});
  foreach(float yy in new[]{183f,217f}){
   reset(82,yy);float metres=0;string route=yy<200?"south":"north";
   var stops=new List<Vector2>{new(82,toe),new(76.37f,toe),new(76.37f,centre)};
   if(old){stops.Add(new(73.10f,centre));stops.Add(new(73.10f,200));}
   stops.Add(new(72.45f,200));
   for(int k=0;k<stops.Count;k++){
    Vector2 dest=stops[k];int n=0;while(n++<2100){
     var before=actor.transform.position;var d=dest-new Vector2(before.x,before.z+148);
     if(d.magnitude<.054f)break;
     motor.SetIntent(d.normalized,0);motor.Tick(1f/60f);var move=actor.transform.position-before;metres+=new Vector2(move.x,move.z).magnitude;
     if(n%20==0)yield return null;
    }if(n>=2100)throw new Exception("route "+k);motor.HardStop();var pt=actor.transform.position;
    walks.Add(FormattableString.Invariant($"{route},{k},{pt.x:F3},{pt.z+148:F3},{pt.y:F3},{metres:F3}"));
   }
   for(int i=0;i<120;i++){motor.SetIntent(Vector2.left,0);motor.Tick(1f/60f);}motor.HardStop();var at=actor.transform.position;
   if(at.x<72.1f||at.y<.44f)throw new Exception("door contact "+at);
   walks.Add(FormattableString.Invariant($"{route},push,{at.x:F3},{at.z+148:F3},{at.y:F3},{metres:F3}"));
  }
  File.WriteAllLines(Path.Combine(EastWorksEditor.Root,"Reports",tag+"-turn.csv"),checks);
  File.WriteAllLines(Path.Combine(EastWorksEditor.Root,"Reports",tag+"-routes.csv"),walks);
 }
}
