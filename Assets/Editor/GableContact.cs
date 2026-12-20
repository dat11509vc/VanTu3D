using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class GableContact {
 const string Key="gable_approach.contacts";static IEnumerator task;static int frame;static double deadline;
 static GableContact(){EditorApplication.update+=Tick;}
 public static void Control()=>Start("v44",PorchBoardsEditor.Main);
 public static void Study()=>Start("study","Assets/GableApproach/Approach.unity");
 
 public static void Product()=>Start("v45",GableApproachEditor.Product);
 static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseString(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static IEnumerator Survey(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  var tag=SessionState.GetString(Key,"");var motor=app.Motor;var actor=app.actor;var rows=new List<string>{"side,site_y,start_x,stop_x,foot,nearest_hit,distance"};
  foreach(float sign in new[]{-1f,1f})foreach(float y in new[]{174.15f,175.8f,180f,182f,184.4f,187f,189.7f,192.5f,195.8f}){
   actor.enabled=false;actor.transform.position=S(26.35f*sign,y,3.69f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
   for(int j=0;j<190;j++){motor.SetIntent(Vector2.left*sign,0);motor.Tick(1f/60);}
   var q=actor.transform.position;var dir=Vector3.left*sign;
   var hits=Physics.RaycastAll(q+Vector3.up*1.12f,dir,2f,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(actor.transform)).OrderBy(h=>h.distance).ToArray();
   if(hits.Length==0||Mathf.Abs(q.x)<24.21f||q.y<3.55f)throw new Exception("missing return contact "+q);
   rows.Add(FormattableString.Invariant($"{sign},{y},{26.35f*sign:F3},{q.x:F4},{q.y:F4},{hits[0].collider.name},{hits[0].distance:F4}"));
  }
  File.WriteAllLines(Path.Combine(GableApproachEditor.Root,"Reports/"+tag+"-contacts.csv"),rows);
 }
}
