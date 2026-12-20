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

[InitializeOnLoad] public static class ShadeRoute {
 const string Key="eastshade.route";static IEnumerator task;static int frame;static double deadline;
 static ShadeRoute(){EditorApplication.update+=Tick;}
 public static void Control()=>Start("v44",PorchBoardsEditor.Main);
 public static void Study()=>Start("study","Assets/EastShadeStudy/MP1Visit.unity");
 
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
    for(int i=0;i<18;i++)yield return null;app.enabled=false;
    var actor=app.actor;var motor=app.Motor;var root=GameObject.Find(EastShadeEditor.Module);
    var start=new Vector2(51.5f,100.5f);var end=new Vector2(48.2f,109.2f);
    var rows=new List<string>{"route,reverse,station,x,site_y,foot,total_m"};
    foreach(var mode in new[]{"existing-paving","garden","open-grass"})foreach(bool rev in new[]{false,true}){
      var path=new List<Vector2>{start};
      if(mode=="garden")path.AddRange(new[]{new Vector2(51.5000f,101.0000f),new Vector2(51.4076f,101.8635f),new Vector2(51.1568f,102.6640f),new Vector2(50.7872f,103.4165f),new Vector2(50.3384f,104.1360f),new Vector2(49.8500f,104.8375f),new Vector2(49.3616f,105.5360f),new Vector2(48.9128f,106.2465f),new Vector2(48.5432f,106.9840f),new Vector2(48.2924f,107.7635f),new Vector2(48.2000f,108.6000f)});
      if(mode=="existing-paving")path.AddRange(new[]{new Vector2(54.1f,100.5f),new(54.1f,109.2f)});
      path.Add(end);if(rev)path.Reverse();root.SetActive(mode=="garden");
      var a=path[0];actor.enabled=false;actor.transform.position=S(a.x,a.y,.06f);actor.enabled=true;Physics.SyncTransforms();
      motor.HardStop();for(int j=0;j<30;j++)motor.Tick(1f/60);float travel=0f;
      for(int pos=1;pos<path.Count;pos++){
       var dest=path[pos];int steps=0;
       while(steps++<650){var p=actor.transform.position;var d=dest-new Vector2(p.x,p.z+148);if(d.magnitude<.028f)break;
        motor.SetIntent(d.normalized*Mathf.Min(.65f,d.magnitude*7),0);motor.Tick(1f/60);var off=actor.transform.position-p;travel+=new Vector2(off.x,off.z).magnitude;if(steps%60==0)yield return null;
       }
       if(steps>=650)throw new Exception(mode+" blocked "+dest);var q=actor.transform.position;motor.HardStop();
       rows.Add(FormattableString.Invariant($"{mode},{rev},{pos},{q.x:F4},{q.z+148:F4},{q.y:F4},{travel:F4}"));
      }
    }
    File.WriteAllLines(Path.Combine(EastShadeEditor.Root,"Reports/joined-routes.csv"),rows);
 }
}
