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

[InitializeOnLoad] public static class GardenGateNative {
 const string Key="v28-gate-native-check";static int last;static IEnumerator job;static double deadline;
 static GardenGateNative(){EditorApplication.update+=Tick;}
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
  var native=new List<string>{"side,format,frame,requested,observed,measured"};var probes=Surfaces(fix);bool oldBack=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;
  bool Hits(Vector3 p,Vector3 q){Vector3 d=q-p;return d.sqrMagnitude>.00001f&&probes.Any(c=>c.Raycast(new Ray(p,d.normalized),out _,d.magnitude));}
  void Place(float x,float siteY){actor.enabled=false;actor.transform.position=new(x,.025f,siteY-148);actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();}
  app.TestMode=true;
  foreach(int side in new[]{-1,1})foreach(bool port in new[]{false,true}){
   Place(side*29.5853f,25.516f);app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));follow.Yaw=side*(-30.548f);follow.Pitch=3;
   var target=RenderTexture.GetTemporary(port?270:480,port?480:270,24);cam.targetTexture=target;cam.aspect=target.width/(float)target.height;
   int count=0;bool mismatch=false;
   void AtRender(ScriptableRenderContext ctx,Camera shown){
    if(shown!=cam)return;count++;
    if(count<=15)return;
    // Native pose can be checked without reconstructing our custom bounds: actor, native orbit pivot and measured distance.
    var set=actor.GetComponent<R32ViewSettings>();Vector3 pivot=actor.transform.position+Vector3.up*set.orbitHeight;
    float len=Vector3.Distance(pivot,cam.transform.position);native.Add(FormattableString.Invariant($"{side},{port},{Time.frameCount},{follow.ActualDistance:F4},{fix.ObservedLength:F4},{len:F4}"));
    if(count>75&&(Mathf.Abs(len-fix.ObservedLength)>.015f||len>=follow.ActualDistance-.25f||Hits(pivot,cam.transform.position)))mismatch=true;
   }
   RenderPipelineManager.beginCameraRendering+=AtRender;
   for(int j=0;j<115;j++){yield return null;RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=target});}
   RenderPipelineManager.beginCameraRendering-=AtRender;cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);if(count<76||mismatch)throw new Exception("native pose "+port+" frames="+count);
  }
  File.WriteAllLines(Path.Combine(GardenCameraEditor.Root,"Reports/gate-native.csv"),native);
  Physics.queriesHitBackfaces=oldBack;
 }
}
