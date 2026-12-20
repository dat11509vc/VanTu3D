using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad] public static class NorthPorchRecovery {
 const string Root="E:/VanTuEvidence/NorthPorchCamera",Key="nt1.camera.refined";static IEnumerator task;static int frame=-1;static double deadline;
 static NorthPorchRecovery(){EditorApplication.update+=Tick;}
 public static void Run(){EditorBuildSettings.scenes=new[]{"Assets/NorthPorchStudy/MP1Visit.unity","Assets/EastDaylight/D2Craft.unity","Assets/LotusMiddleStudy/LotusDetail.unity","Assets/NorthHall/NT1Close.unity","Assets/GalleryCompletion/W1Frame.unity"}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);deadline=EditorApplication.timeSinceStartup+600;}Check(EditorApplication.timeSinceStartup<deadline,"Timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);File.WriteAllText(Root+"/refined-failure.txt",e.ToString());SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;app.TestMode=true;Check(app.enabled,"Keep native Update");var prefs=JsonUtility.ToJson(app.Prefs);
  var root=GameObject.Find("MP1 | NT1 north hall and approaches");var contacts=root.GetComponentsInChildren<Collider>(true).Where(c=>c is BoxCollider||c is CapsuleCollider).ToArray();var roofs=root.GetComponentsInChildren<MeshCollider>(true).Where(c=>c.name=="Rear__Boards"||c.name=="Rear__Ceramic").ToArray();Check(contacts.Length==14&&roofs.Length==2,"Contact scope");
  var fix=app.view.gameObject.AddComponent<NorthPorchCameraClearance>();fix.app=app;fix.volumes=contacts.Select(c=>c.bounds).ToArray();fix.roofs=roofs;var settings=app.actor.GetComponent<R32ViewSettings>();
  var rows=new List<string>{"phase,mode,station,pitch,frame,yaw,x,y,z,step_m,dt,primitive_crossings,roof_crossings,nearplane_crossings,boom"};
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  void Place(float x,float z){app.actor.enabled=false;app.actor.transform.position=new Vector3(x,.485f,z);app.actor.enabled=true;app.Motor.HardStop();Physics.SyncTransforms();}
  void View(bool port){int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));}
  void Set(float yaw,float pitch){app.Follow=new FollowCamera(app.view,app.actor.transform){Yaw=yaw,Pitch=pitch};}
  void Snap(string name,bool port){NorthPorchProbe.Snap(app.view,Root+"/Motion/"+name+(port?"-P":"-L")+".png",port?540:960,port?960:540);}
  Vector3 Pivot()=>app.actor.transform.position+Vector3.up*Mathf.Lerp(settings.eyeHeight,settings.orbitHeight,Mathf.SmoothStep(0,1,Mathf.Clamp01(app.Follow.ZoomGoal/1.5f)));
  var corners=new Vector3[4];
  (int,int,int) Crossings(){var p=Pivot();var cam=app.view.transform.position;var d=cam-p;var ray=new Ray(p,d.normalized);int a=contacts.Count(c=>c.Raycast(ray,out var hit,d.magnitude-.002f)),b=roofs.Count(c=>c.Raycast(ray,out var hit,d.magnitude-.002f)),n=0;
   app.view.CalculateFrustumCorners(new Rect(0,0,1,1),app.view.nearClipPlane,Camera.MonoOrStereoscopicEye.Mono,corners);
   foreach(var corner in corners){var delta=app.view.transform.TransformVector(corner);foreach(var roof in roofs)if(roof.Raycast(new Ray(cam,delta.normalized),out var hit,delta.magnitude))n++;}return(a,b,n);}
  void Log(string phase,bool port,string station,float pitch,int i,Vector3 before,double time){var p=app.view.transform.position;var(a,b,n)=Crossings();rows.Add(FormattableString.Invariant($"{phase},{(port?"P":"L")},{station},{pitch},{i},{app.Follow.ViewYaw},{p.x},{p.y},{p.z},{Vector3.Distance(before,p)},{EditorApplication.timeSinceStartup-time},{a},{b},{n},{Vector3.Distance(Pivot(),p)}"));}
  Place(0,77.4f);if(!app.Observe)app.Hud.Buttons["observe"].onClick.Invoke();for(int j=0;j<150;j++)yield return null;
  foreach(bool port in new[]{false,true}){
   View(port);
   foreach(var(name,yaw,pitch)in new[]{("roof",90f,35f),("return",180f,-10.5937f),("outward",0f,5f)}){
    foreach(var(state,on)in new[]{("before",false),("after",true),("restored",false)}){fix.enabled=on;Set(yaw,pitch);for(int j=0;j<120;j++)yield return null;Snap("refined-"+name+"-"+state,port);Log(state,port,name,pitch,0,app.view.transform.position,EditorApplication.timeSinceStartup);}
   }
  }
  fix.enabled=true;
  foreach(bool port in new[]{false,true})foreach(var(station,x,z)in new[]{("centre",0f,77.4f),("west",-7f,77.4f),("ramp",6.3f,75.82f)})foreach(float pitch in new[]{-10.5937f,35f,55f}){
   View(port);Place(x,z);Set(0,pitch);for(int j=0;j<60;j++)yield return null;
   for(int i=0;i<=180;i++){var before=app.view.transform.position;double time=EditorApplication.timeSinceStartup;app.Follow.Yaw=i*2;for(int j=0;j<3;j++)yield return null;Log("sweep",port,station,pitch,i,before,time);}
   File.WriteAllLines(Root+"/refined.csv",rows);
  }
  // Native pinch target interpolation and orientation changes, without rebuilding the scene.
  Place(0,77.4f);Set(90,35);View(false);for(int i=0;i<100;i++)yield return null;
  for(int i=0;i<360;i++){
   var before=app.view.transform.position;double time=EditorApplication.timeSinceStartup;
   if(i==0||i==240)app.Follow.Pinch(-600,540);if(i==120)app.Follow.Pinch(600,540);bool port=i>=60&&i<180;View(port);yield return null;Log("pinch-rotate",port,"centre",35,i,before,time);
  }
  app.Hud.Buttons["observe"].onClick.Invoke();Check(!app.Observe,"Return walking");app.OpenSettings();app.CloseSettings();Check(!app.SettingsOpen,"Settings close");Check(prefs==JsonUtility.ToJson(app.Prefs),"Prefs changed");
  File.WriteAllLines(Root+"/refined.csv",rows);File.WriteAllText(Root+"/refined-complete.txt",$"Native camera cases complete; {rows.Count-1} measured records; sphere query overflow={fix.OverflowQueries}. Runtime-only component attachment; no scene saved, no Android or touch test. Evaluate numeric/visual results separately; completion is not PASS.");
 }
}
