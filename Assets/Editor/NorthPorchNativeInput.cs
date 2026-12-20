using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
// Editor-only verification of the existing saved v54 scene. No component attachment or scene save.
[InitializeOnLoad] public static class NorthPorchNativeInput {
 const string Root="E:/VanTuEvidence/NorthPorchCamera/native-input",Key="nt1.native.input";
 static IEnumerator task;static int frame=-1,id=2000;static double deadline;
 static List<string> rows=new(){"phase,orientation,frame,actor_x,actor_y,actor_z,camera_x,camera_y,camera_z,yaw,pitch,speed,primitive_crossings,roof_crossings,near_crossings,dt"};
 static List<string> checks=new();static Collider[] contacts;static MeshCollider[] roofs;static R32ViewSettings settings;
 static NorthPorchNativeInput(){EditorApplication.update+=Tick;}
 public static void Run(){
  Directory.CreateDirectory(Root);Check(!File.Exists(Root+"/complete.txt"),"Do not overwrite completed proof");
  EditorBuildSettings.scenes=new[]{"Assets/NorthPorchStudy/MP1Visit.unity","Assets/EastDaylight/D2Craft.unity","Assets/LotusMiddleStudy/LotusDetail.unity","Assets/NorthHall/NT1Close.unity","Assets/GalleryCompletion/W1Frame.unity"}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
  EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 static void Save(){File.WriteAllLines(Root+"/samples.csv",rows);File.WriteAllLines(Root+"/checks.txt",checks);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);deadline=EditorApplication.timeSinceStartup+360;}
   Check(EditorApplication.timeSinceStartup<deadline,"Timeout");if(!task.MoveNext()){Save();SessionState.EraseBool(Key);EditorApplication.Exit(0);}
  }catch(Exception e){Save();File.WriteAllText(Root+"/failure.txt",e.ToString());Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}
 }
 static Vector2 TouchPoint(UXApp a,bool move){
  for(int iy=2;iy<9;iy++)for(int ix=2;ix<9;ix++){
   var r=move?a.MoveRegion:a.Usable;var p=new Vector2(Mathf.Lerp(r.xMin,r.xMax,ix/10f),Mathf.Lerp(r.yMin,r.yMax,iy/10f));
   if(a.Usable.Contains(p)&&a.MoveRegion.Contains(p)==move&&!a.Hud.HitTest(p))return p;
  }throw new Exception("No free input zone");
 }
 static void Log(UXApp a,string phase){
  var actor=a.actor.transform.position;var c=a.view.transform.position;
  var p=actor+Vector3.up*Mathf.Lerp(settings.eyeHeight,settings.orbitHeight,Mathf.SmoothStep(0,1,Mathf.Clamp01(a.Follow.ZoomGoal/1.5f)));
  var d=c-p;var ray=new Ray(p,d.normalized);int pc=contacts.Count(x=>x.Raycast(ray,out var h,d.magnitude-.002f)),rc=roofs.Count(x=>x.Raycast(ray,out var h,d.magnitude-.002f)),nc=0;
  var corners=new Vector3[4];a.view.CalculateFrustumCorners(new Rect(0,0,1,1),a.view.nearClipPlane,Camera.MonoOrStereoscopicEye.Mono,corners);
  foreach(var corner in corners){var delta=a.view.transform.TransformVector(corner);foreach(var roof in roofs)if(roof.Raycast(new Ray(c,delta.normalized),out var h,delta.magnitude))nc++;}
  rows.Add(FormattableString.Invariant($"{phase},{(a.IsPortrait?"P":"L")},{Time.frameCount},{actor.x},{actor.y},{actor.z},{c.x},{c.y},{c.z},{a.Follow.ViewYaw},{a.Follow.Pitch},{a.Motor.Velocity.magnitude},{pc},{rc},{nc},{Time.unscaledDeltaTime}"));
 }
 static void Snap(UXApp a,string label)=>NorthPorchProbe.Snap(a.view,Root+"/"+label+(a.IsPortrait?"-P":"-L")+".png",a.IsPortrait?540:960,a.IsPortrait?960:540);
 static IEnumerator Walk(UXApp a,Vector2 target,string label){
  int finger=++id;var start=TouchPoint(a,true);a.Router.Begin(finger,start);Check(a.Router.Role(finger)==PointerRole.Move,"Move role");
  double until=EditorApplication.timeSinceStartup+30;float initial=Vector2.Distance(target,new Vector2(a.actor.transform.position.x,a.actor.transform.position.z));
  while(true){var pos=a.actor.transform.position;var delta=target-new Vector2(pos.x,pos.z);if(delta.magnitude<.08f)break;Check(EditorApplication.timeSinceStartup<until,"Walk stalled "+label);
   var local=Quaternion.Euler(0,-a.Follow.ViewYaw,0)*new Vector3(delta.x,0,delta.y).normalized;
   float speed=Mathf.Clamp(delta.magnitude*1.5f,.16f,1),raw=a.Router.DeadZone+speed*(1-a.Router.DeadZone);
   a.Router.Drag(finger,start+new Vector2(local.x,local.z)*a.Router.Radius*raw);a.Router.Flush();yield return null;Log(a,label);
  }
  a.Router.End(finger,a.Router.Knob);for(int k=0;k<25;k++){yield return null;Log(a,label+"-release");}
  Check(a.Router.Value==Vector2.zero&&a.Router.MoveId==-999,"Release clears joystick");Check(a.Motor.Velocity.magnitude<.01f,"Release stopped motor");
  checks.Add(label+" "+(a.IsPortrait?"P":"L")+" reached; initial distance="+initial.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
 }
 static IEnumerator Go(UXApp a){
  a.TestMode=true;for(int j=0;j<20;j++)yield return null;Check(a.enabled,"Native Update enabled");string prefs=JsonUtility.ToJson(a.Prefs);
  Check(a.view.GetComponents<NorthPorchCameraClearance>().Length==1,"Existing serialized resolver exactly once");
  var root=GameObject.Find("MP1 | NT1 north hall and approaches");contacts=root.GetComponentsInChildren<Collider>(true).Where(x=>x is BoxCollider||x is CapsuleCollider).ToArray();roofs=root.GetComponentsInChildren<MeshCollider>(true).Where(x=>x.name=="Rear__Boards"||x.name=="Rear__Ceramic").ToArray();settings=a.actor.GetComponent<R32ViewSettings>();Check(contacts.Length==14&&roofs.Length==2,"Collider scope");
  foreach(bool port in new[]{false,true}){
   a.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));
   if(a.Observe)a.ToggleObserve();a.actor.enabled=false;a.actor.transform.position=new Vector3(0,.05f,73.8f);a.actor.enabled=true;a.Motor.HardStop();Physics.SyncTransforms();a.Follow=new FollowCamera(a.view,a.actor.transform){Yaw=0,Pitch=-10.5937f};
   for(int j=0;j<60;j++)yield return null;
   var walk=Walk(a,new Vector2(0,77.4f),"up");while(walk.MoveNext())yield return walk.Current;Check(a.actor.transform.position.y>.4f&&a.actor.transform.position.y<.6f,"Reached porch height");Snap(a,"porch");
   // Sequential single pointer: release movement, swipe observation, release, then walk back.
   int finger=++id;var p=TouchPoint(a,false);float yaw=a.Follow.Yaw;a.Router.Begin(finger,p);Check(a.Router.Role(finger)==PointerRole.Look,"Look role");
   for(int j=1;j<=60;j++){a.Router.Drag(finger,p+new Vector2(j*2*a.Scale,0));a.Router.Flush();yield return null;Log(a,"look");}a.Router.End(finger,p+new Vector2(120*a.Scale,0));
   for(int j=0;j<30;j++)yield return null;Check(Mathf.Abs(a.Follow.Yaw-yaw)>20,"Swipe changes heading");Snap(a,"look");
   walk=Walk(a,new Vector2(0,73.8f),"down");while(walk.MoveNext())yield return walk.Current;Check(a.actor.transform.position.y<.15f,"Returned apron height");Snap(a,"apron");
   // Settings and orientation must cancel a held move, not merely hide its joystick.
   finger=++id;p=TouchPoint(a,true);a.Router.Begin(finger,p);a.Router.Drag(finger,p+Vector2.up*a.Router.Radius);a.Router.Flush();for(int j=0;j<3;j++)yield return null;
   a.OpenSettings();var stopped=a.actor.transform.position;for(int j=0;j<20;j++){yield return null;Log(a,"settings");}
   Check(a.Router.Value==Vector2.zero&&Vector3.Distance(stopped,a.actor.transform.position)<.01f,"Settings cancellation");a.CloseSettings();a.Router.End(finger,p);
   finger=++id;p=TouchPoint(a,true);a.Router.Begin(finger,p);a.Router.Drag(finger,p+Vector2.up*a.Router.Radius);a.Router.Flush();for(int j=0;j<3;j++)yield return null;
   a.OverrideViewport(port?960:540,port?540:960,new Rect(0,0,port?960:540,port?540:960));stopped=a.actor.transform.position;
   for(int j=0;j<20;j++){yield return null;Log(a,"rotation");}Check(a.Router.Value==Vector2.zero&&Vector3.Distance(stopped,a.actor.transform.position)<.01f,"Rotation cancellation");a.Router.End(finger,p);
   checks.Add((port?"P":"L")+" sequential move/look, settings and orientation cancellation complete");Save();
  }
  Check(prefs==JsonUtility.ToJson(a.Prefs),"Preferences unchanged");
  File.WriteAllText(Root+"/complete.txt","Native UXApp.Update and LateUpdate, injected PointerRouter Begin/Drag/Flush/End. No manual motor Tick or camera Resolve, no scene save. Six screenshots; CSV crossings require separate review. Not hardware touch/Android validation.");
 }
}
