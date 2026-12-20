using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;using System.Security.Cryptography;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad]public static class ObserveCallbacks {
 const string Root="E:/VanTuEvidence/ObserveView",Key="observe.callbacks";static IEnumerator task;static int frame=-1;static double end;
 static ObserveCallbacks(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/ObserveView/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);end=EditorApplication.timeSinceStartup+240;}if(EditorApplication.timeSinceStartup>end)throw new Exception("Callback proof timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception ex){Debug.LogException(ex);File.WriteAllText(Root+"/callbacks-failure.txt",ex.ToString());SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static void Check(bool b,string why){if(!b)throw new Exception(why);}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<25;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  var cam=app.view;var actor=app.actor;var comp=app.GetComponent<ObservationAvatarView>();var avatar=actor.GetComponentsInChildren<Renderer>(true);var site=cam.GetComponent<SiteCameraClearance>();var rest=cam.GetComponents<RestPavilionCamera>();var welcome=UnityEngine.Object.FindAnyObjectByType<WelcomeMapView>();
  // Current MP1 serializes seven solvers (rest pavilions plus later structures), not the original two.
  Check(comp&&welcome&&rest.Length==7&&rest.All(s=>s.app==app),"Missing callback owners");
  var rows=new List<string>{"station,orientation,case,observe,enabled_in_draw,force_hidden_in_draw,rest_cutaway,restored,hash"};int enabledDraw=0,forceDraw=0;
  void Watch(ScriptableRenderContext c,Camera v){if(v==cam){enabledDraw=avatar.Count(r=>r.enabled);forceDraw=avatar.Count(r=>r.forceRenderingOff);}}
  void On(bool value){comp.enabled=value;RenderPipelineManager.beginCameraRendering-=Watch;RenderPipelineManager.beginCameraRendering+=Watch;}
  void Mode(bool value){if(app.Observe!=value)app.Hud.Buttons["observe"].onClick.Invoke();Canvas.ForceUpdateCanvases();}
  void Follow(bool portrait){app.Follow.Tick(1f/60,portrait,app.Observe,Vector3.zero);site.Resolve(1f/60);foreach(var s in rest)s.Resolve(1f/60);}
  string Draw(string station,string tag,bool port,bool save){
   var en=avatar.Select(r=>r.enabled).ToArray();var off=avatar.Select(r=>r.forceRenderingOff).ToArray();var at=actor.transform.position;var eye=cam.transform.position;var rot=cam.transform.rotation;
   int w=port?450:800,h=port?800:450;var rt=RenderTexture.GetTemporary(w,h,24);cam.targetTexture=rt;var prev=RenderTexture.active;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;
   var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();string hash;using(var digest=SHA256.Create())hash=BitConverter.ToString(digest.ComputeHash(im.GetRawTextureData<byte>().ToArray())).Replace("-","");
   bool ok=en.SequenceEqual(avatar.Select(r=>r.enabled))&&off.SequenceEqual(avatar.Select(r=>r.forceRenderingOff));Check(ok&&actor.enabled&&at==actor.transform.position&&eye==cam.transform.position&&rot==cam.transform.rotation,"Leaked callback state "+station);
   rows.Add($"{station},{(port?"P":"L")},{tag},{app.Observe},{enabledDraw},{forceDraw},{rest.Any(s=>s.Cutaway)},{ok},{hash}");
   if(save)File.WriteAllBytes(Root+"/Views/callback-"+station+"-"+tag+"-"+(port?"P":"L")+".png",im.EncodeToPNG());
   UnityEngine.Object.Destroy(im);RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);return hash;
  }
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  foreach(bool port in new[]{false,true})foreach(var(name,x,y,z) in new[]{("map",-54.18f,26.42f,.475f),("west-rest",-58.5f,147.9f,.475f),("east-rest",55.8f,145.4f,.475f)}){
   int w=port?450:800,h=port?800:450;app.OverrideViewport(w,h,new Rect(0,0,w,h));Mode(false);On(false);
   actor.enabled=false;actor.transform.position=new Vector3(x,z,y-148);actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();foreach(var rr in avatar)rr.forceRenderingOff=false;app.Follow=new FollowCamera(cam,actor.transform);
   // Diagnostic placement, not claimed as a motor route. Find an actual native hide condition.
   bool covered=false;
   if(name=="map"){
    app.Follow.Yaw=-90;app.Follow.Pitch=2;for(int i=0;i<120;i++){Follow(port);if(i%4==0)yield return null;}
    Draw(name,"native-search",port,false);covered=forceDraw>0&&!avatar.Any(r=>r.forceRenderingOff);
   }else{
    for(int angle=0;angle<360&&!covered;angle+=10){app.Follow.Yaw=angle;app.Follow.Pitch=10+40*Mathf.Sin(angle*Mathf.Deg2Rad);for(int j=0;j<45;j++)Follow(port);yield return null;covered=rest.Any(s=>s.Cutaway);}
   }
   // Landscape may not need the rest cutaway. Record actual coverage, require Portrait coverage below.
   if(port||name=="map")Check(covered,"Native hide was not exercised: "+name+" "+port);
   for(int i=0;i<20;i++)yield return null;
   foreach(bool observing in new[]{false,true}){
    Mode(observing);for(int i=0;i<4;i++)yield return null;On(false);var a=Draw(name,observing?"observe-base":"walk-base",port,true);
    On(true);var b=Draw(name,observing?"observe-candidate":"walk-candidate",port,true);if(observing)Check(enabledDraw==0,"Observe not hidden");
    On(false);var c=Draw(name,"restored",port,false);Check(a==c,"Baseline changed between callback captures");if(!observing||covered)Check(a==b,"Existing cutaway or walk image changed");
   }
   File.WriteAllLines(Root+"/callbacks.csv",rows);
  }
  RenderPipelineManager.beginCameraRendering-=Watch;File.WriteAllText(Root+"/callbacks-complete.txt","Actual WelcomeMapView and east/west RestPavilionCamera exercised in full candidate scene. Diagnostic positions; no touch/device or route claim.\n");
 }
}
