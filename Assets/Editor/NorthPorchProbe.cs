using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad] public static class NorthPorchProbe {
 public const string Root="E:/VanTuEvidence/NorthPorchCamera";const string Key="nt1.camera.probe";static IEnumerator task;static int frame=-1;static double deadline;
 static NorthPorchProbe(){EditorApplication.update+=Tick;}
 public static void Run(){
  EditorBuildSettings.scenes=new[]{"Assets/ObserveView/MP1Visit.unity","Assets/EastDaylight/D2Craft.unity","Assets/LotusMiddleStudy/LotusDetail.unity","Assets/NorthHall/NT1Close.unity","Assets/GalleryCompletion/W1Frame.unity"}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
  EditorSceneManager.OpenScene("Assets/ObserveView/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{
  if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);deadline=EditorApplication.timeSinceStartup+240;}
  if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Probe timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}
 }catch(Exception e){Debug.LogException(e);File.WriteAllText(Root+"/probe-failure.txt",e.ToString());SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 public static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
 public static void Snap(Camera cam,string path,int w,int h){var rt=RenderTexture.GetTemporary(w,h,24);var old=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());UnityEngine.Object.Destroy(im);cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<25;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  app.actor.enabled=false;app.actor.transform.position=new Vector3(0,.485f,77.4f);app.actor.enabled=true;app.Motor.HardStop();Physics.SyncTransforms();
  var nt=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();double until=EditorApplication.timeSinceStartup+40;while(!nt.Bound&&EditorApplication.timeSinceStartup<until)yield return null;if(!nt.Bound)throw new Exception("NT1 not resident");
  var root=GameObject.Find("MP1 | NT1 north hall and approaches");var lines=new List<string>();
  foreach(var c in root.GetComponentsInChildren<Collider>(true))lines.Add($"{PathOf(c.transform)} | {c.GetType().Name} | {JsonUtility.ToJson(c.bounds)}");File.WriteAllLines(Root+"/contacts.txt",lines);
  var cam=app.view;var site=cam.GetComponent<SiteCameraClearance>();var rests=cam.GetComponents<RestPavilionCamera>();var settings=app.actor.GetComponent<R32ViewSettings>();
  var rows=new List<string>{"orientation,actor,camera,pivot,forward,requested_distance,site_granted"};var hits=new List<string>();
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  foreach(bool port in new[]{false,true}){
   int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));if(!app.Observe)app.Hud.Buttons["observe"].onClick.Invoke();app.Follow=new FollowCamera(cam,app.actor.transform);
   var d=new Vector3(0,11,30)-(app.actor.transform.position+Vector3.up*1.65f);app.Follow.Yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;app.Follow.Pitch=-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg;
   for(int j=0;j<150;j++){app.Follow.Tick(1f/60,port,app.Observe,Vector3.zero);site.Resolve(1f/60);foreach(var r in rests)r.Resolve(1f/60);if(j%3==0)yield return null;}
   var pivot=app.actor.transform.position+Vector3.up*Mathf.Lerp(settings.eyeHeight,settings.orbitHeight,Mathf.SmoothStep(0,1,Mathf.Clamp01(app.Follow.ZoomGoal/1.5f)));var offset=cam.transform.position-pivot;
   string v(Vector3 p)=>p.x.ToString("R")+";"+p.y.ToString("R")+";"+p.z.ToString("R");rows.Add($"{(port?"P":"L")},{v(app.actor.transform.position)},{v(cam.transform.position)},{v(pivot)},{v(cam.transform.forward)},{app.Follow.ActualDistance},{site.ObservedLength}");
   foreach(var hit in Physics.RaycastAll(pivot,offset.normalized,offset.magnitude,~0,QueryTriggerInteraction.Ignore).OrderBy(x=>x.distance))hits.Add($"{(port?"P":"L")} pivot->camera {PathOf(hit.collider.transform)} at {hit.point} distance {hit.distance} triangle {hit.triangleIndex}");
   foreach(var hit in Physics.RaycastAll(cam.transform.position,cam.transform.forward,200,~0,QueryTriggerInteraction.Ignore).OrderBy(x=>x.distance).Take(8))hits.Add($"{(port?"P":"L")} view-forward {PathOf(hit.collider.transform)} at {hit.point} distance {hit.distance} triangle {hit.triangleIndex}");
   foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true).Concat(SceneManager.GetSceneByName("NT1Close").GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>(true))))if(r.bounds.Contains(cam.transform.position))hits.Add($"{(port?"P":"L")} CAMERA_IN_RENDERER_AABB {PathOf(r.transform)} enabled={r.enabled} bounds={JsonUtility.ToJson(r.bounds)}");
   Snap(cam,Root+"/Views/probe-"+(port?"P":"L")+".png",w,h);
  }
  File.WriteAllLines(Root+"/poses.csv",rows);File.WriteAllLines(Root+"/ray-hits.txt",hits);File.WriteAllText(Root+"/probe-complete.txt","Diagnostic placement at NT1 porch, native Follow/Site/seven Rest solvers; no scene saved or walking test.");
 }
}
