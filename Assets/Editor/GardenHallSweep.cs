using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Collections;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class GardenHallSweep {
 const string Key="v28-hall-camera-check";static int last;static IEnumerator job;static double deadline;
 static GardenHallSweep(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene(GardenCameraEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!Application.isPlaying||!SessionState.GetBool(Key,false)||last==Time.frameCount)return;last=Time.frameCount;
  try{if(job==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;job=Test(app);deadline=EditorApplication.timeSinceStartup+280;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!job.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 // Query original triangle colliders directly; the runtime limiter uses only conservative boxes.
 static List<MeshCollider> Surfaces(SiteCameraClearance fix){
  return fix.obstacles.Select(f=>{var c=f.GetComponent<MeshCollider>();if(!c||!c.enabled||c.sharedMesh!=f.sharedMesh)throw new Exception("readback mesh "+f.name);return c;}).ToList();
 }
 static IEnumerator Test(UXApp app){
  var actor=app.actor;var cam=app.view;var follow=app.Follow;var fix=cam.GetComponent<SiteCameraClearance>();var report=new List<string>{"station,format,pitch,fps,samples,raw_blocked,corrected_blocked,min_boom,max_contract_m,max_expand_m,goal_at_end"};
  var native=new List<string>{"format,frame,requested,observed,measured"};var probes=Surfaces(fix);bool oldBack=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;
  bool Hits(Vector3 p,Vector3 q){Vector3 d=q-p;return d.sqrMagnitude>.00001f&&probes.Any(c=>c.Raycast(new Ray(p,d.normalized),out _,d.magnitude));}
  void Place(float x,float siteY){actor.enabled=false;actor.transform.position=new(x,3.70f,siteY-148);actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();}
  app.TestMode=true;
  foreach(bool port in new[]{false,true}){
   Place(0,181.5f);app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));follow.Yaw=180;follow.Pitch=13;
   var target=RenderTexture.GetTemporary(port?270:480,port?480:270,24);cam.targetTexture=target;cam.aspect=target.width/(float)target.height;
   int count=0;bool mismatch=false;
   void AtRender(ScriptableRenderContext ctx,Camera shown){
    if(shown!=cam)return;count++;
    if(count<=15)return;
    // Native pose can be checked without reconstructing our custom bounds: actor, native orbit pivot and measured distance.
    var set=actor.GetComponent<R32ViewSettings>();Vector3 pivot=actor.transform.position+Vector3.up*set.orbitHeight;
    float len=Vector3.Distance(pivot,cam.transform.position);native.Add(FormattableString.Invariant($"{port},{Time.frameCount},{follow.ActualDistance:F4},{fix.ObservedLength:F4},{len:F4}"));
    if(count>75&&(Mathf.Abs(len-fix.ObservedLength)>.015f||len>=follow.ActualDistance-.25f||Hits(pivot,cam.transform.position)))mismatch=true;
   }
   RenderPipelineManager.beginCameraRendering+=AtRender;
   for(int j=0;j<115;j++){yield return null;RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=target});}
   RenderPipelineManager.beginCameraRendering-=AtRender;cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);if(count<76||mismatch)throw new Exception("native pose "+port+" frames="+count);
  }
  app.enabled=false;
  foreach(var st in new[]{("mid",0f,181.5f),("west",-2f,185.8f),("east",2.2f,186.6f),("porch",0f,170.4f)}){
   Place(st.Item2,st.Item3);
   for(int j=0;j<35;j++)app.Motor.Tick(1f/60);
   foreach(bool port in new[]{false,true})foreach(float pitch in new[]{-38f,13f,42f})foreach(int fps in new[]{30,60}){
    float dt=1f/fps;app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));cam.aspect=port?9f/16:16f/9;follow.Pitch=pitch;follow.Yaw=0;
    for(int i=0;i<100;i++){follow.Tick(dt,port,false,Vector3.zero);fix.Resolve(dt);}
    float prev=fix.ObservedLength,small=prev,down=0,up=0;int raw=0,blocked=0,steps=4*fps;
    for(int i=0;i<steps;i++){
     follow.Yaw=(i+1)*360f/steps;follow.Tick(dt,port,false,Vector3.zero);var orig=cam.transform.position;var pivot=orig+cam.transform.forward*follow.ActualDistance;
     if(Hits(pivot,orig))raw++;var rotation=cam.transform.rotation;float fov=cam.fieldOfView;fix.Resolve(dt);float len=fix.ObservedLength;
     bool hit=Hits(pivot,cam.transform.position);foreach(var corner in new[]{new Vector2(0,0),new(1,0),new(0,1),new(1,1)})hit|=Hits(pivot,cam.ViewportToWorldPoint(new(corner.x,corner.y,cam.nearClipPlane)));
     if(hit)blocked++;
     if(rotation!=cam.transform.rotation||fov!=cam.fieldOfView||len>follow.ActualDistance+.001f)throw new Exception("orbit controls");
     small=Mathf.Min(small,len);down=Mathf.Max(down,prev-len);up=Mathf.Max(up,len-prev);prev=len;
    }
    report.Add(FormattableString.Invariant($"{st.Item1},{port},{pitch},{fps},{steps},{raw},{blocked},{small:F4},{down:F4},{up:F4},{follow.ZoomGoal:F4}"));
    yield return null;
   }
  }
  var margins=new List<string>{"side,foot_x,foot_site_y,format,samples,blocked,near_box_clear"};
  foreach(var side in new[]{("west",-3f,186f,1f,0f),("east",3f,186f,-1f,0f),("south",0f,183f,0f,1f),("north",0f,189f,0f,-1f)}){
   Place(side.Item2,side.Item3);app.Motor.SetIntent(new Vector2(side.Item4,side.Item5),0);for(int j=0;j<110;j++)app.Motor.Tick(1f/60);app.Motor.HardStop();
   var at=actor.transform.position;if(Mathf.Abs(at.x)>1.9f||Mathf.Abs(at.z-38)>1.5f)throw new Exception("contact approach "+side.Item1+at);
   foreach(bool port in new[]{false,true}){
    cam.aspect=port?9f/16:16f/9;int hits=0,inside=0;
    for(int angle=0;angle<360;angle+=2){
     follow.Yaw=angle;follow.Pitch=13;follow.Tick(1f/60,port,false,Vector3.zero);var origin=cam.transform.position+cam.transform.forward*follow.ActualDistance;fix.Resolve(1f/60);
     if(Hits(origin,cam.transform.position))hits++;
     foreach(var corner in new[]{new Vector2(0,0),new(1,0),new(0,1),new(1,1)}){Vector3 q=cam.ViewportToWorldPoint(new(corner.x,corner.y,cam.nearClipPlane));if(probes.Any(c=>c.bounds.Contains(q)))inside++;}
    }
    margins.Add(FormattableString.Invariant($"{side.Item1},{at.x:F4},{at.z+148:F4},{port},180,{hits},{inside==0}"));
   }
  }
  File.WriteAllLines(Path.Combine(GardenCameraEditor.Root,"Reports","contact-sweep.csv"),margins);
  Place(0,181.5f);follow.Yaw=180;follow.Pitch=13;follow.Pinch(155,540);for(int i=0;i<100;i++){follow.Tick(1f/60,true,false,Vector3.zero);fix.Resolve(1f/60);}
  float zoom=follow.ZoomGoal;Place(0,145);for(int i=0;i<150;i++){follow.Tick(1f/60,true,false,Vector3.zero);fix.Resolve(1f/60);}
  if(Mathf.Abs(fix.ObservedLength-zoom)>.02f||zoom<0||zoom>6)throw new Exception("user zoom "+zoom);
  string root=Path.Combine(GardenCameraEditor.Root,"Reports");File.WriteAllLines(Path.Combine(root,"sweep.csv"),report);File.WriteAllLines(Path.Combine(root,"native.csv"),native);
  File.WriteAllText(Path.Combine(root,"pinch.txt"),FormattableString.Invariant($"User zoom {zoom:F4} m. Outside the volume {fix.ObservedLength:F4} m."));
  Physics.queriesHitBackfaces=oldBack;
 }
}
