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

[InitializeOnLoad] public static class TowerWalk {
 const string Key="tower.walk";static IEnumerator task;static int frame;static double deadline;
 static TowerWalk(){EditorApplication.update+=Tick;}

 public static void Study()=>Start("study",TowerEditor.Main);
 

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
  for(int j=0;j<24;j++)yield return null;app.enabled=false;
  var model=GameObject.Find(TowerEditor.Module).transform.GetChild(0).gameObject;var actor=app.actor;var m=app.Motor;
  var log=new List<string>{"site,station,x,site_y,foot,total_m"};var hits=new List<string>{"site,start,stop_x,stop_site_y,foot,collider"};
  foreach(var site in new[]{"A","B"}){
   TowerEditor.SetSite(model,site);var c=site=="A"?new Vector2(-34,68):new Vector2(-54,173);
   var start=new Vector2(0,107);actor.enabled=false;actor.transform.position=S(start.x,start.y,.04f);actor.enabled=true;Physics.SyncTransforms();m.HardStop();
   for(int j=0;j<45;j++)m.Tick(1f/60);float travel=0;
   var via=site=="A"?new List<Vector2>{new(-40,107),new(-40,68),c+new Vector2(-4,0)}:new List<Vector2>{new(-40,107),new(-40,180),new(-54,180),c+new Vector2(0,4)};
   var ring=site=="A"?new[]{new Vector2(-4,-4),new(4,-4),new(4,4),new(-4,4),new(-4,0)}:new[]{new Vector2(-4,4),new(-4,-4),new(4,-4),new(4,4),new(0,4)};
   foreach(var d in ring)via.Add(c+d);
   for(int index=0;index<via.Count;index++){
    var goal=via[index];int ticks=0;while(ticks++<2600){var p=actor.transform.position;var delta=goal-new Vector2(p.x,p.z+148);if(delta.magnitude<.032f)break;
     m.SetIntent(delta.normalized*Mathf.Min(.88f,7*delta.magnitude),0);m.Tick(1f/60);var off=actor.transform.position-p;travel+=new Vector2(off.x,off.z).magnitude;if(ticks%75==0)yield return null;
    }if(ticks>=2600)throw new Exception("route "+site+" waypoint "+index+" stopped "+actor.transform.position);
    m.HardStop();var q=actor.transform.position;log.Add(FormattableString.Invariant($"{site},{index},{q.x:F4},{q.z+148:F4},{q.y:F4},{travel:F4}"));
   }
   // Cast just above the lowest 0.19 m stone course. Test each cardinal approach with the native controller.
   foreach(var dir in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down}){
    var p=c-4*dir;actor.enabled=false;actor.transform.position=S(p.x,p.y,.04f);actor.enabled=true;Physics.SyncTransforms();m.HardStop();
    for(int j=0;j<160;j++){m.SetIntent(dir,0);m.Tick(1f/60);}
    var q=actor.transform.position;
    bool contact=model.GetComponent<MeshCollider>().Raycast(new Ray(q+Vector3.up*.085f,new Vector3(dir.x,0,dir.y)),out var hit,1.2f);
    if(Mathf.Max(Mathf.Abs(q.x-c.x),Mathf.Abs(q.z+148-c.y))<2.14f)throw new Exception("entered solid lower body "+site+" "+q);
    hits.Add(FormattableString.Invariant($"{site},{dir.x:F0}/{dir.y:F0},{q.x:F4},{q.z+148:F4},{q.y:F4},{(contact?hit.collider.name:"no horizontal hit")}"));
   }
  }
  File.WriteAllLines(Path.Combine(TowerEditor.Root,"Reports/route.csv"),log);File.WriteAllLines(Path.Combine(TowerEditor.Root,"Reports/contacts.csv"),hits);
 }
}

