using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad] public static class NorthPorchMotion {
 const string Root="E:/VanTuEvidence/NorthPorchCamera",Key="nt1.camera.motion";static IEnumerator task;static int frame=-1;static double end;
 [Serializable] public class RoofHit {public string owner;public int triangle;public float distance;public Vector3 point;}
 [Serializable] public class RoofPose {public string orientation;public Vector3 actor,camera,pivot,forward;public float yaw,pitch,zoom,nearClip;public List<RoofHit> hits=new();}
 [Serializable] public class RoofCases {public List<RoofPose> samples=new();}
 static NorthPorchMotion(){EditorApplication.update+=Tick;}
 public static void Run(){Directory.CreateDirectory(Root+"/Motion");EditorBuildSettings.scenes=new[]{"Assets/NorthPorchStudy/MP1Visit.unity","Assets/EastDaylight/D2Craft.unity","Assets/LotusMiddleStudy/LotusDetail.unity","Assets/NorthHall/NT1Close.unity","Assets/GalleryCompletion/W1Frame.unity"}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);end=EditorApplication.timeSinceStartup+360;}Check(EditorApplication.timeSinceStartup<end,"Timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);File.WriteAllText(Root+"/motion-failure.txt",e.ToString());SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;app.TestMode=true;Check(app.enabled,"Native Update must remain enabled");string prefs=JsonUtility.ToJson(app.Prefs);
  var root=GameObject.Find("MP1 | NT1 north hall and approaches");var contacts=root.GetComponentsInChildren<Collider>(true).Where(c=>c is BoxCollider||c is CapsuleCollider).ToArray();var local=app.view.GetComponents<RestPavilionCamera>().Single(c=>c.volumes.Length==14&&c.volumes.Any(b=>b.center.z>79&&Mathf.Abs(b.center.x)<1));
  var settings=app.actor.GetComponent<R32ViewSettings>();var rows=new List<string>{"orientation,frame,target_yaw,view_yaw,x,y,z,boom,step_m,elapsed_s,nt1_crossings,observe,cutaway"};
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  // Confirm the separately diagnosed roof case using native Update/LateUpdate before the low-pitch sweep.
  var roofCases=new RoofCases();var roofs=root.GetComponentsInChildren<MeshCollider>(true).Where(c=>c.name=="Rear__Boards"||c.name=="Rear__Ceramic").ToArray();Check(roofs.Length==2,"Expected original two roof colliders");
  foreach(bool port in new[]{false,true}){
   app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));app.actor.enabled=false;app.actor.transform.position=new Vector3(0,.485f,77.4f);app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
   if(!app.Observe)app.Hud.Buttons["observe"].onClick.Invoke();app.Follow=new FollowCamera(app.view,app.actor.transform){Yaw=90,Pitch=35};
   for(int j=0;j<150;j++)yield return null;
   var p=app.actor.transform.position+Vector3.up*Mathf.Lerp(settings.eyeHeight,settings.orbitHeight,Mathf.SmoothStep(0,1,Mathf.Clamp01(app.Follow.ZoomGoal/1.5f)));var cam=app.view.transform.position;var d=cam-p;
   var sample=new RoofPose{orientation=port?"P":"L",actor=app.actor.transform.position,camera=cam,pivot=p,forward=app.view.transform.forward,yaw=app.Follow.Yaw,pitch=app.Follow.Pitch,zoom=app.Follow.ZoomGoal,nearClip=app.view.nearClipPlane};
   foreach(var roof in roofs)if(roof.Raycast(new Ray(p,d.normalized),out var hit,d.magnitude))sample.hits.Add(new RoofHit{owner=NorthPorchProbe.PathOf(roof.transform),triangle=hit.triangleIndex,distance=hit.distance,point=hit.point});
   roofCases.samples.Add(sample);File.WriteAllText(Root+"/native-roof-confirmation.json",JsonUtility.ToJson(roofCases,true));
   NorthPorchProbe.Snap(app.view,Root+"/Motion/roof-confirm-"+(port?"P":"L")+".png",port?540:960,port?960:540);
  }
  foreach(bool port in new[]{false,true}){
   app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));app.actor.enabled=false;app.actor.transform.position=new Vector3(0,.485f,77.4f);app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
   if(!app.Observe)app.Hud.Buttons["observe"].onClick.Invoke();app.Follow=new FollowCamera(app.view,app.actor.transform){Yaw=0,Pitch=-10.5937f};for(int j=0;j<100;j++)yield return null;
   var before=app.view.transform.position;double time=EditorApplication.timeSinceStartup;
   for(int i=0;i<=180;i++){
    app.Follow.Yaw=i*2;for(int j=0;j<3;j++)yield return null;
    var p=app.actor.transform.position+Vector3.up*Mathf.Lerp(settings.eyeHeight,settings.orbitHeight,Mathf.SmoothStep(0,1,Mathf.Clamp01(app.Follow.ZoomGoal/1.5f)));var cam=app.view.transform.position;var d=cam-p;
    int blocked=contacts.Count(c=>c.Raycast(new Ray(p,d.normalized),out var hit,d.magnitude-.001f));Check(blocked==0,"Native LateUpdate crosses NT1 "+i);
    double now=EditorApplication.timeSinceStartup;rows.Add(FormattableString.Invariant($"{(port?"P":"L")},{i},{app.Follow.Yaw},{app.Follow.ViewYaw},{cam.x},{cam.y},{cam.z},{local.Length},{Vector3.Distance(before,cam)},{now-time},{blocked},{app.Observe},{local.Cutaway}"));before=cam;time=now;
    if(i%15==0)NorthPorchProbe.Snap(app.view,Root+"/Motion/"+(port?"P":"L")+"-"+i.ToString("000")+".png",port?360:640,port?640:360);
   }
   // A real mode toggle returns to walking while the native resolver continues to run.
   app.Hud.Buttons["observe"].onClick.Invoke();Check(!app.Observe,"Return to walk");app.Follow.Yaw=180;for(int j=0;j<90;j++)yield return null;NorthPorchProbe.Snap(app.view,Root+"/Motion/walk-"+(port?"P":"L")+".png",port?540:960,port?960:540);
   app.OpenSettings();Check(app.SettingsOpen,"Settings open");app.CloseSettings();Check(!app.SettingsOpen,"Settings close");
  }
  Check(prefs==JsonUtility.ToJson(app.Prefs),"Prefs changed");File.WriteAllLines(Root+"/motion.csv",rows);File.WriteAllText(Root+"/motion-complete.txt","Native UXApp.Update and existing LateUpdate camera modules active, no manual Resolve/Tick. API target yaw sweep and mode/settings callbacks. Diagnostic actor placement; no physical touch test, no fixed-frame-time video or Android benchmark.");
 }
}
