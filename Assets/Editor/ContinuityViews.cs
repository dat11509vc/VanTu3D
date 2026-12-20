using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class ContinuityViews {
 const string Key="porch.continuity.views";static IEnumerator task;static int frame;static double end;
 static ContinuityViews(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene(ContinuityEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Done(int rc){SessionState.EraseBool(Key);EditorApplication.Exit(rc);}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+150;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}catch(Exception e){Debug.LogException(e);Done(5);}}
 static Vector3 S(float x,float y,float z)=>new(x,z,y-148);
 static void Snap(Camera cam,string key,bool portrait){int w=portrait?540:960,h=portrait?960:540;cam.aspect=(float)w/h;cam.fieldOfView=portrait?58:55;var rt=RenderTexture.GetTemporary(w,h,24);var previous=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(ContinuityEditor.Root,"Views",key+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Continuity eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var fs=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshFilter>(true);var wood=fs.Single(f=>f.name=="Facade__Wood"&&f.GetComponent<MeshRenderer>().enabled);var honey=fs.Single(f=>f.name=="Facade__Honey"&&f.GetComponent<MeshRenderer>().enabled);
  var paths=File.ReadAllLines(Path.Combine(ContinuityEditor.Root,"Reports/swap-paths.txt"));var meshes=paths.Select(p=>AssetDatabase.LoadAssetAtPath<Mesh>(p)).ToArray();if(meshes.Any(m=>!m))throw new Exception("source meshes");
  var shots=new[]{("west-up",S(-21,168,5.265f),S(-21,171,11.65f)),("east-up",S(14,168,5.265f),S(14,171,11.65f)),("east-end",S(21,168,5.265f),S(21,171,11.65f)),("west-seam",S(-10.5f,168.7f,5.265f),S(-10.5f,170,11.65f)),("along-west",S(-24,168.5f,5.265f),S(1,169.5f,9.7f)),("along-east",S(24,168.5f,5.265f),S(-1,169.5f,9.7f)),("centre-up",S(0,168,5.265f),S(0,171,11.65f)),("door",S(0,168.4f,5.265f),S(0,190,6)),("court",S(0,107,1.65f),S(0,178,13.2f)),("diagonal",S(23,140,1.65f),S(0,178,12))};
  var rows=new List<string>{"station,x,site_y,eye_height,aim_x,aim_y,aim_height"};
  foreach(var(id,eye,aim) in shots){cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);for(int j=0;j<30;j++)yield return null;while(stone.Busy)yield return null;
   foreach(bool fresh in new[]{false,true}){wood.sharedMesh=meshes[fresh?2:0];honey.sharedMesh=meshes[fresh?3:1];Snap(cam,id+(fresh?"-new":"-old"),false);Snap(cam,id+(fresh?"-new":"-old"),true);}
   rows.Add(FormattableString.Invariant($"{id},{eye.x},{eye.z+148},{eye.y},{aim.x},{aim.z+148},{aim.y}"));
  }
  File.WriteAllLines(Path.Combine(ContinuityEditor.Root,"Reports/eyes.csv"),rows);
 }
}
