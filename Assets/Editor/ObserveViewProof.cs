using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;using System.Security.Cryptography;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad]public static class ObserveViewProof {
 const string Root="E:/VanTuEvidence/ObserveView",Key="vantu.observe.proof",Scene="Assets/ObserveView/MP1Visit.unity";
 static IEnumerator task;static int frame=-1;static double deadline;static string Mode=>SessionState.GetString(Key,"");
 static ObserveViewProof(){EditorApplication.update+=Tick;}
 public static void Landscape(){
  if(File.Exists(Scene))throw new Exception("Candidate already exists; preserve it");
  if(!AssetDatabase.CopyAsset("Assets/InnerRoofStudy/MP1Visit.unity",Scene))throw new Exception("Copy failed");
  Configure();
 }
 public static void ResumeLandscape(){
  // Only resume the exact plain copy left by an interrupted load. Never overwrite a built candidate.
  Check(File.ReadAllBytes(Scene).SequenceEqual(File.ReadAllBytes("Assets/InnerRoofStudy/MP1Visit.unity")),"Candidate differs from source; inspect instead of overwriting");
  Configure();
 }
 static void Configure(){
  var scene=EditorSceneManager.OpenScene(Scene);
  var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToArray();
  var before=all.ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));
  var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();var component=a.gameObject.AddComponent<ObservationAvatarView>();component.app=a;
  // Adding a behaviour changes its owner's component list; existing component data must stay exact.
  var changed=all.Where(c=>before[c]!=EditorJsonUtility.ToJson(c)).Select(c=>c.name+":"+c.GetType().Name).ToArray();
  if(changed.Length!=0)throw new Exception("Unexpected serialized changes "+string.Join(",",changed));
  EditorSceneManager.SaveScene(scene);
  File.WriteAllText(Root+"/scene-proof.txt",$"Copied v52 scene; added one ObservationAvatarView on {a.name}. {all.Length} existing Component serializations unchanged before save. Original scene hash checked separately.\n");
  Start("L");
 }
 public static void Portrait(){EditorSceneManager.OpenScene(Scene);Start("P");}
 static void Start(string mode){SessionState.SetString(Key,mode);EditorApplication.EnterPlaymode();}
 static void Tick(){if(Mode==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);deadline=EditorApplication.timeSinceStartup+300;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Proof timeout");if(!task.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}}catch(Exception ex){Debug.LogException(ex);File.WriteAllText(Root+"/"+Mode+"-failure.txt",ex.ToString());SessionState.EraseString(Key);EditorApplication.Exit(5);}}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<25;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  bool port=Mode=="P";int w=port?540:960,h=port?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));
  var cam=app.view;var actor=app.actor;var motor=app.Motor;var component=app.GetComponent<ObservationAvatarView>();Check(component&&component.app==app,"Missing candidate reference");
  var renderers=actor.GetComponentsInChildren<Renderer>(true);string prefs=JsonUtility.ToJson(app.Prefs);var layout=app.Prefs.layout;
  var clearance=cam.GetComponent<SiteCameraClearance>();var solvers=cam.GetComponents<RestPavilionCamera>();
  var rows=new List<string>{"station,zoom,orientation,state,observe,drawable_in_render,enabled_restored,force_off_restored,camera_unchanged,actor_unchanged,collider_enabled,sha256"};
  var checks=new List<string>();int inRender=-1;
  void ReadRender(ScriptableRenderContext ctx,Camera c){if(c==cam)inRender=renderers.Count(r=>r.enabled&&!r.forceRenderingOff);}
  RenderPipelineManager.beginCameraRendering+=ReadRender;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  void Follow(){app.Follow.Tick(1f/60,port,app.Observe,motor.Velocity);clearance.Resolve(1f/60);foreach(var s in solvers)s.Resolve(1f/60);}
  void Observe(bool value){if(app.Observe!=value)app.Hud.Buttons["observe"].onClick.Invoke();Check(app.Observe==value,"Observe button callback");Canvas.ForceUpdateCanvases();}
  string Photo(string station,string zoom,string state,bool save){
   var enabled=renderers.Select(r=>r.enabled).ToArray();var force=renderers.Select(r=>r.forceRenderingOff).ToArray();var pos=cam.transform.position;var rot=cam.transform.rotation;float fov=cam.fieldOfView;var at=actor.transform.position;
   var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
   RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();string hash;using(var digest=SHA256.Create())hash=BitConverter.ToString(digest.ComputeHash(im.GetRawTextureData<byte>().ToArray())).Replace("-","");
   if(save)File.WriteAllBytes(Root+"/Views/"+station+"-"+state+"-"+Mode+".png",im.EncodeToPNG());
   bool er=enabled.SequenceEqual(renderers.Select(r=>r.enabled)),fr=force.SequenceEqual(renderers.Select(r=>r.forceRenderingOff));bool cr=pos==cam.transform.position&&rot==cam.transform.rotation&&fov==cam.fieldOfView,ar=at==actor.transform.position;
   Check(er&&fr&&cr&&ar&&actor.enabled,"Render leaked state "+state);
   rows.Add($"{station},{zoom},{Mode},{state},{app.Observe},{inRender},{er},{fr},{cr},{ar},{actor.enabled},{hash}");
   UnityEngine.Object.Destroy(im);RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);return hash;
  }
  // Route input without moving actor: switching mode must cancel held movement.
  foreach(var hand in new[]{ControlLayout.Left,ControlLayout.Right}){
   app.Prefs.layout=hand;app.RefreshViewport(true);Observe(false);Vector2 p=Vector2.zero;bool found=false;
   for(float x=.2f;x<=.8f&&!found;x+=.2f)for(float y=.2f;y<=.8f&&!found;y+=.2f){var q=new Vector2(Mathf.Lerp(app.MoveRegion.xMin,app.MoveRegion.xMax,x),Mathf.Lerp(app.MoveRegion.yMin,app.MoveRegion.yMax,y));if(!app.Hud.HitTest(q)){p=q;found=true;}}
   Check(found,"Free joystick sample");app.Router.Begin(910,p);Check(app.Router.Role(910)==PointerRole.Move,"Move region");app.Router.Drag(910,p+Vector2.up*app.Router.Radius);app.Router.Flush();Check(app.Router.Value.magnitude>.8f,"Move intent");
   Observe(true);Check(app.Router.Value==Vector2.zero&&!app.Router.HasPointer(910),"Mode cancel");app.Router.Begin(910,p);Check(!app.Router.HasPointer(910),"Held finger leaked");app.Router.End(910,p);
   app.Router.Begin(911,p);Check(app.Router.Role(911)==PointerRole.Look,"Observe look");float yaw=app.Follow.Yaw;app.Router.Drag(911,p+Vector2.right*35*app.Scale);app.Router.Flush();Check(app.Follow.Yaw!=yaw&&app.Router.Value==Vector2.zero,"Orbit without motion");app.Router.End(911,p);
   app.OpenSettings();Check(app.Observe,"Settings changed observe");app.CloseSettings();Observe(false);
   app.Router.Begin(912,p);Check(app.Router.Role(912)==PointerRole.Move,"Move after observe");app.Router.End(912,p,true);
   checks.Add($"{Mode}/{hand}: button, held-pointer cancellation, look, settings, return-to-move verified through existing APIs; no touch device test");
  }
  app.Prefs.layout=layout;app.RefreshViewport(true);Check(prefs==JsonUtility.ToJson(app.Prefs),"Preference mutation");
  float travel=0;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<35;i++)motor.Tick(1f/60);
  IEnumerator Walk(Vector2 dest){int k=0;while(k++<5000){var p=actor.transform.position;var d=dest-new Vector2(p.x,p.z+148);if(d.magnitude<.052f)break;motor.SetIntent(d.normalized*Mathf.Min(1,d.magnitude*7),0);motor.Tick(1f/60);travel+=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(actor.transform.position.x,actor.transform.position.z));app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg,2);app.Follow.Pitch=7;Follow();if(k%12==0)yield return null;}Check(k<5000,"Blocked route "+dest);motor.HardStop();}
  foreach(var(station,dest,aim) in new[]{("court",new Vector2(0,108),new Vector3(0,14.1f,30)),("oblique",new Vector2(13,143),new Vector3(0,8.5f,22)),("porch",new Vector2(-2.1f,164.8f),new Vector3(.65f,8.85f,22.9f)),("door",new Vector2(-.9f,168.3f),new Vector3(.55f,6.34f,24.6f))}){
   Observe(false);if(station=="porch"){foreach(var middle in new[]{new Vector2(0,143),new Vector2(0,163)}){var a=Walk(middle);while(a.MoveNext())yield return a.Current;}}
   var walk=Walk(dest);while(walk.MoveNext())yield return walk.Current;
   foreach(var r in renderers)r.forceRenderingOff=false;app.Follow=new FollowCamera(cam,actor.transform);var d=aim-(actor.transform.position+Vector3.up*1.65f);app.Follow.Yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;app.Follow.Pitch=-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg;
   foreach(string zoom in new[]{"default","near"}){
    if(zoom=="near")app.Follow.Pinch(900,450);
    for(int j=0;j<150;j++){Follow();if(j%3==0)yield return null;}
    Observe(true);for(int j=0;j<8;j++)yield return null;
    // Register observer after component each time so counters see the actual visibility at draw.
    component.enabled=false;var old=Photo(station,zoom,"baseline",zoom=="default");component.enabled=true;
    RenderPipelineManager.beginCameraRendering-=ReadRender;RenderPipelineManager.beginCameraRendering+=ReadRender;
    var candidate=Photo(station,zoom,"candidate",zoom=="default");Check(inRender==0,"Observe avatar visible");
    component.enabled=false;var restored=Photo(station,zoom,"restored",false);Check(old==restored,"Baseline restoration mismatch");
    if(zoom=="near")Check(candidate==old,"Near mode changed image despite hidden avatar");
    Observe(false);component.enabled=false;var walkOld=Photo(station,zoom,"walk-before",false);component.enabled=true;
    RenderPipelineManager.beginCameraRendering-=ReadRender;RenderPipelineManager.beginCameraRendering+=ReadRender;
    var walkNew=Photo(station,zoom,"walk-after",false);Check(walkOld==walkNew,"Walk mode changed");
    File.WriteAllLines(Root+"/"+Mode+"-renders.csv",rows);
   }
  }
  // Orientation change while observing preserves mode and cancels input via existing layout logic.
  Observe(true);app.OverrideViewport(h,w,new Rect(0,0,h,w));Check(app.Observe&&app.Router.Value==Vector2.zero,"Rotation state");app.OverrideViewport(w,h,new Rect(0,0,w,h));Observe(false);
  Check(prefs==JsonUtility.ToJson(app.Prefs),"Final prefs changed");RenderPipelineManager.beginCameraRendering-=ReadRender;
  checks.Add(FormattableString.Invariant($"Route {travel:F4} m, no teleport; original actor/collider used. Near and walk controls pixel-identical. Orientation mode preserved. No settings saved."));
  File.WriteAllLines(Root+"/"+Mode+"-checks.txt",checks);File.WriteAllText(Root+"/"+Mode+"-complete.txt","COMPLETE");
 }
}
