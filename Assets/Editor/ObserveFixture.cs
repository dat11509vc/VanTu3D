using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;using System.Security.Cryptography;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad]public static class ObserveFixture {
 const string Root="E:/VanTuEvidence/ObserveView",Key="observe.fixture";static IEnumerator task;static int frame=-1;static double deadline;
 static ObserveFixture(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){task=Go();deadline=EditorApplication.timeSinceStartup+100;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Fixture timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception ex){Debug.LogException(ex);File.WriteAllText(Root+"/fixture-failure.txt",ex.ToString());SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static void Check(bool b,string message){if(!b)throw new Exception(message);}
 static IEnumerator Go(){
  // Inactive holder avoids app Awake, settings reads and unrelated full-scene logic.
  var holder=new GameObject("Inactive bindings only");holder.SetActive(false);var app=holder.AddComponent<UXApp>();
  var actor=new GameObject("Fixture actor");var cc=actor.AddComponent<CharacterController>();cc.center=Vector3.up;cc.height=2;app.actor=cc;
  var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);body.transform.SetParent(actor.transform,false);body.transform.localPosition=Vector3.up;UnityEngine.Object.Destroy(body.GetComponent<Collider>());
  var detail=GameObject.CreatePrimitive(PrimitiveType.Sphere);detail.transform.SetParent(actor.transform,false);detail.transform.localPosition=new Vector3(0,1.55f,-.4f);detail.transform.localScale=Vector3.one*.25f;UnityEngine.Object.Destroy(detail.GetComponent<Collider>());
  var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.SetColor("_BaseColor",new Color(.3f,.8f,.25f));body.GetComponent<Renderer>().sharedMaterial=mat;detail.GetComponent<Renderer>().sharedMaterial=mat;
  var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(0,2,2);wall.transform.localScale=new Vector3(6,4,.2f);var stone=new Material(mat);stone.SetColor("_BaseColor",new Color(.4f,.35f,.3f));wall.GetComponent<Renderer>().sharedMaterial=stone;
  var cam=new GameObject("Player").AddComponent<Camera>();cam.transform.position=new Vector3(0,1.65f,-6);cam.transform.LookAt(new Vector3(0,1.2f,0));cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.gray;cam.enabled=false;cam.GetUniversalAdditionalCameraData();app.view=cam;app.Ready=true;
  var other=new GameObject("Other").AddComponent<Camera>();other.CopyFrom(cam);other.transform.SetPositionAndRotation(cam.transform.position,cam.transform.rotation);other.GetUniversalAdditionalCameraData();other.enabled=false;
  var comp=new GameObject("Candidate").AddComponent<ObservationAvatarView>();comp.app=app;
  var refs=actor.GetComponentsInChildren<Renderer>();int drawable=-1;bool disableDuring=false;
  void Inspect(ScriptableRenderContext c,Camera v){drawable=refs.Count(r=>r.enabled&&!r.forceRenderingOff);if(disableDuring&&v==cam)comp.enabled=false;}
  RenderPipelineManager.beginCameraRendering+=Inspect;
  for(int i=0;i<25;i++)yield return null;
  var rows=new List<string>{"orientation,case,observe,component_enabled,drawable,restored,hash"};
  string Draw(Camera view,string name,bool port,bool save=false){int w=port?324:576,h=port?576:324;view.aspect=(float)w/h;var prior=refs.Select(r=>r.enabled).ToArray();var forced=refs.Select(r=>r.forceRenderingOff).ToArray();var p=cc.transform.position;var eye=view.transform.position;var rot=view.transform.rotation;var rt=RenderTexture.GetTemporary(w,h,24);var old=RenderTexture.active;view.targetTexture=rt;
   var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(view,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();string hash;using(var digest=SHA256.Create())hash=BitConverter.ToString(digest.ComputeHash(im.GetRawTextureData<byte>().ToArray())).Replace("-","");
   bool restored=prior.SequenceEqual(refs.Select(r=>r.enabled))&&forced.SequenceEqual(refs.Select(r=>r.forceRenderingOff));Check(restored&&cc.enabled&&p==cc.transform.position&&eye==view.transform.position&&rot==view.transform.rotation,"State leak "+name);
   rows.Add($"{(port?"P":"L")},{name},{app.Observe},{comp.enabled},{drawable},{restored},{hash}");if(save)File.WriteAllBytes(Root+"/Views/fixture-"+name+"-"+(port?"P":"L")+".png",im.EncodeToPNG());
   UnityEngine.Object.Destroy(im);RenderTexture.active=old;view.targetTexture=null;RenderTexture.ReleaseTemporary(rt);return hash;
  }
  void Enable(bool on){comp.enabled=on;RenderPipelineManager.beginCameraRendering-=Inspect;RenderPipelineManager.beginCameraRendering+=Inspect;}
  foreach(bool port in new[]{false,true}){
   app.Observe=false;Enable(false);var walk=Draw(cam,"walk-base",port);Enable(true);Check(walk==Draw(cam,"walk-candidate",port),"Walk image changed");Check(drawable==2,"Walk proxy missing");
   app.Observe=true;Enable(false);var baseline=Draw(cam,"observe-base",port,true);Enable(true);var candidate=Draw(cam,"observe-candidate",port,true);Check(drawable==0&&candidate!=baseline,"Observe avatar remained");
   Check(candidate==Draw(cam,"observe-repeat",port),"Repeat differed");Check(walk==Draw(other,"other-camera",port)&&drawable==2,"Other camera affected");
   app.Observe=false;Check(walk==Draw(cam,"returned-to-walk",port),"Return failed");
   refs[0].enabled=false;app.Observe=true;Draw(cam,"pre-disabled",port);Check(!refs[0].enabled&&refs[1].enabled,"Disabled renderer enabled");refs[0].enabled=true;
   foreach(var r in refs)r.forceRenderingOff=true;Enable(false);var near=Draw(cam,"near-base",port);Enable(true);Check(near==Draw(cam,"near-candidate",port)&&drawable==0,"Existing hide changed");foreach(var r in refs)r.forceRenderingOff=false;
   disableDuring=true;Draw(cam,"disable-in-callback",port);disableDuring=false;Check(refs.All(r=>r.enabled),"OnDisable leak");Enable(true);
   void Hide(ScriptableRenderContext c,Camera v){if(v==cam)foreach(var r in refs)r.forceRenderingOff=true;}
   void Restore(ScriptableRenderContext c,Camera v){if(v==cam)foreach(var r in refs)r.forceRenderingOff=false;}
   RenderPipelineManager.beginCameraRendering+=Hide;RenderPipelineManager.endCameraRendering+=Restore;
   Draw(cam,"composed-hide",port);RenderPipelineManager.beginCameraRendering-=Hide;RenderPipelineManager.endCameraRendering-=Restore;
   Check(refs.All(r=>r.enabled&&!r.forceRenderingOff),"Other owner state leak");
  }
  RenderPipelineManager.beginCameraRendering-=Inspect;File.WriteAllLines(Root+"/fixture.csv",rows);File.WriteAllText(Root+"/fixture-complete.txt","LOCAL_RENDER_COMPONENT_ONLY. Inactive app bindings; no native input or full scene tested. Composed hide is synthetic, not actual map/rest callback coverage.\n");
 }
}
