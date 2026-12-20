using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;using System.Security.Cryptography;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad] public static class NorthPorchProof {
 const string Root="E:/VanTuEvidence/NorthPorchCamera",ScenePath="Assets/NorthPorchStudy/MP1Visit.unity",Key="nt1.camera.proof";static IEnumerator task;static int frame=-1;static double deadline;
 [Serializable] public class Volume {public string owner,type;public Vector3 center,size;}
 [Serializable] public class Volumes {public Volume[] volumes;}
 [Serializable] public class Pose {public string station,mode,state;public Vector3 actor,camera,forward;public float requested,granted;public bool cutaway;public string[] blocked;}
 [Serializable] public class Poses {public List<Pose> samples=new();}
 static NorthPorchProof(){EditorApplication.update+=Tick;}
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 public static void Run(){
  Check(!File.Exists(ScenePath),"Preserve candidate");AssetDatabase.CreateFolder("Assets","NorthPorchStudy");Check(AssetDatabase.CopyAsset("Assets/LoadRuntimeStudy/MP1Visit.unity",ScenePath),"Copy failed");var scene=EditorSceneManager.OpenScene(ScenePath);
  var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToArray();var before=all.ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var root=GameObject.Find("MP1 | NT1 north hall and approaches");Physics.SyncTransforms();
  var contacts=root.GetComponentsInChildren<Collider>(true).Where(c=>c is BoxCollider||c is CapsuleCollider).ToArray();Check(contacts.Length==14,"Expected NT1 primitive contacts");
  var module=app.view.gameObject.AddComponent<RestPavilionCamera>();module.app=app;module.volumes=contacts.Select(c=>c.bounds).ToArray();
  Check(all.All(c=>before[c]==EditorJsonUtility.ToJson(c)),"Existing component mutated");EditorSceneManager.SaveScene(scene);
  File.WriteAllText(Root+"/volumes.json",JsonUtility.ToJson(new Volumes{volumes=contacts.Select(c=>new Volume{owner=NorthPorchProbe.PathOf(c.transform),type=c.GetType().Name,center=c.bounds.center,size=c.bounds.size}).ToArray()},true));
  File.WriteAllText(Root+"/scene-proof.txt",$"Copied verified LoadRuntimeStudy; added one RestPavilionCamera with 14 exact existing primitive bounds. {all.Length} existing components unchanged before save. No collider or mesh edits.");
  EditorBuildSettings.scenes=new[]{ScenePath,"Assets/EastDaylight/D2Craft.unity","Assets/LotusMiddleStudy/LotusDetail.unity","Assets/NorthHall/NT1Close.unity","Assets/GalleryCompletion/W1Frame.unity"}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);deadline=EditorApplication.timeSinceStartup+360;}Check(EditorApplication.timeSinceStartup<deadline,"Timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);File.WriteAllText(Root+"/proof-failure.txt",e.ToString());SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<25;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;string prefs=JsonUtility.ToJson(app.Prefs);
  var root=GameObject.Find("MP1 | NT1 north hall and approaches");var contacts=root.GetComponentsInChildren<Collider>(true).Where(c=>c is BoxCollider||c is CapsuleCollider).ToArray();
  var cam=app.view;var site=cam.GetComponent<SiteCameraClearance>();var rests=cam.GetComponents<RestPavilionCamera>();Check(rests.Length==8,"Expected eighth scoped solver");var added=rests.Single(c=>c.volumes.Length==14&&c.volumes.Any(b=>b.center.z>79&&Mathf.Abs(b.center.x)<1));var nt=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();
  var actor=app.actor;var motor=app.Motor;var settings=actor.GetComponent<R32ViewSettings>();bool port=false;var poses=new Poses();var images=new List<string>{"station,orientation,baseline,candidate,restored"};var scans=new List<string>{"station,orientation,pitch,yaw,baseline_crossings,candidate_crossings,length,cutaway"};
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  void Place(float x,float z){actor.enabled=false;actor.transform.position=new Vector3(x,.485f,z);actor.enabled=true;motor.HardStop();Physics.SyncTransforms();}
  Vector3 Pivot()=>actor.transform.position+Vector3.up*Mathf.Lerp(settings.eyeHeight,settings.orbitHeight,Mathf.SmoothStep(0,1,Mathf.Clamp01(app.Follow.ZoomGoal/1.5f)));
  string[] Blocked(){var p=Pivot();var d=cam.transform.position-p;return contacts.Where(c=>c.Raycast(new Ray(p,d.normalized),out var h,d.magnitude-.001f)).Select(c=>NorthPorchProbe.PathOf(c.transform)).ToArray();}
  void Follow(){app.Follow.Tick(1f/60,port,app.Observe,motor.Velocity);site.Resolve(1f/60);foreach(var r in rests)if(r.enabled)r.Resolve(1f/60);}
  void Set(float yaw,float pitch,bool enable,bool near=false){added.enabled=enable;app.Follow=new FollowCamera(cam,actor.transform){Yaw=yaw,Pitch=pitch};if(near)app.Follow.Pinch(1000,540);for(int j=0;j<180;j++)Follow();}
  string Photo(string station,string state){string name=station+"-"+state+(port?"-P":"-L")+".png";var a=actor.transform.position;var p=cam.transform.position;var r=cam.transform.rotation;NorthPorchProbe.Snap(cam,Root+"/Views/"+name,port?540:960,port?960:540);Check(a==actor.transform.position&&p==cam.transform.position&&r==cam.transform.rotation,"Render changed pose");poses.samples.Add(new Pose{station=station,mode=port?"P":"L",state=state,actor=a,camera=p,forward=cam.transform.forward,requested=app.Follow.ActualDistance,granted=Vector3.Distance(Pivot(),p),cutaway=added.Cutaway,blocked=Blocked()});using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(Root+"/Views/"+name))).Replace("-","");}
  Place(0,77.4f);double until=EditorApplication.timeSinceStartup+40;while(!nt.Bound&&EditorApplication.timeSinceStartup<until)yield return null;Check(nt.Bound,"NT1 resident");
  foreach(bool portrait in new[]{false,true}){port=portrait;app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));if(!app.Observe)app.Hud.Buttons["observe"].onClick.Invoke();
   foreach(var(station,x,z,yaw,pitch) in new[]{("return",0f,77.4f,180f,-10.5937f),("side",-7f,77.4f,155f,-8f),("outward",0f,77.4f,0f,5f),("near-return",0f,77.4f,180f,-10.5937f)}){
    Place(x,z);Set(yaw,pitch,false,station=="near-return");for(int j=0;j<12;j++)yield return null;string a=Photo(station,"baseline");Set(yaw,pitch,true,station=="near-return");string b=Photo(station,"candidate");Check(Blocked().Length==0,"Candidate crosses NT1 primitive "+station);Set(yaw,pitch,false,station=="near-return");string c=Photo(station,"restored");Check(a==c,"Restored image mismatch "+station);if(station=="outward"||station=="near-return")Check(a==b,"Unaffected view changed "+station);else Check(a!=b,"Blocked view not improved");images.Add($"{station},{(port?"P":"L")},{a},{b},{c}");
   }
   foreach(var(station,x,z) in new[]{("centre",0f,77.4f),("west",-7f,77.4f),("east",7f,77.4f),("ramp",6.3f,75.82f)}){
    Place(x,z);foreach(float pitch in new[]{-12f,0f,25f})for(int i=0;i<36;i++){float yaw=i*10;Set(yaw,pitch,false);int old=Blocked().Length;Set(yaw,pitch,true);int current=Blocked().Length;Check(current==0,"Orbit crosses primitive "+station+" "+yaw+" "+pitch);scans.Add(FormattableString.Invariant($"{station},{(port?"P":"L")},{pitch},{yaw},{old},{current},{added.Length},{added.Cutaway}"));if(i%6==0)yield return null;}
   }
  }
  // Real motor traverse on existing NT1 apron/stairs: only start placement is diagnostic.
  Place(0,73.8f);added.enabled=true;port=false;app.OverrideViewport(960,540,new Rect(0,0,960,540));if(app.Observe)app.Hud.Buttons["observe"].onClick.Invoke();var walk=new List<string>{"leg,x,y,z,distance,nt1_crossings"};float travel=0;
  foreach(var(label,dest) in new[]{("up",new Vector2(0,77.4f)),("down",new Vector2(0,73.8f))}){
   int n=0;while(n++<1800){var p=actor.transform.position;var d=dest-new Vector2(p.x,p.z);if(d.magnitude<.05f)break;motor.SetIntent(d.normalized*Mathf.Min(1,d.magnitude*7),0);motor.Tick(1f/60);travel+=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(actor.transform.position.x,actor.transform.position.z));app.Follow.Yaw=180;app.Follow.Pitch=-10.5937f;Follow();Check(Blocked().Length==0,"Walk boom crosses NT1");if(n%6==0)yield return null;}Check(n<1800,"Blocked NT1 approach");motor.HardStop();var q=actor.transform.position;walk.Add(FormattableString.Invariant($"{label},{q.x},{q.y},{q.z},{travel},{Blocked().Length}"));if(label=="up")Check(q.y>.44f,"Failed to reach porch");else Check(q.y<.07f,"Failed to descend");
  }
  Check(prefs==JsonUtility.ToJson(app.Prefs),"Settings mutation");File.WriteAllText(Root+"/proof-poses.json",JsonUtility.ToJson(poses,true));File.WriteAllLines(Root+"/images.csv",images);File.WriteAllLines(Root+"/orbit.csv",scans);File.WriteAllLines(Root+"/walk.csv",walk);File.WriteAllText(Root+"/proof-complete.txt",$"14 existing primitive volumes, {scans.Count-1} settled orbit samples; 8 image triplets; return motor up/down. No device, roof-surface sweep or full-site regression claim.");
 }
}
