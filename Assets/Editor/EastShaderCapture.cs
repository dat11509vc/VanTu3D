using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad] public static partial class EastShaderReview {
 const string Key="east.shader.review";static IEnumerator task;static int frame;static double deadline;
 static EastShaderReview(){EditorApplication.update+=Tick;}
 public static void Capture(){
  if(File.Exists(Root+"shader-render.csv"))throw new Exception("Preserve capture evidence");
  if(new DriveInfo("C").AvailableFreeSpace<6L*1024*1024*1024||new DriveInfo("E").AvailableFreeSpace<2L*1024*1024*1024)throw new Exception("Storage reserve");
  EditorBuildSettings.scenes=NorthPorchDelivery.Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
  EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{
   if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Run(app);deadline=EditorApplication.timeSinceStartup+300;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Capture timeout");
   if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}
  }catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}
 }
 static string Shot(Camera camera,string id,bool portrait,bool save){
  int w=portrait?540:960,h=portrait?960:540;camera.aspect=(float)w/h;camera.fieldOfView=portrait?58:55;
  var rt=RenderTexture.GetTemporary(w,h,24);var old=RenderTexture.active;camera.targetTexture=rt;Texture2D image=null;
  try{
   var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(camera,request);RenderPipeline.SubmitRenderRequest(camera,request);
   RenderTexture.active=rt;image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();
   string hash;using(var digest=System.Security.Cryptography.SHA256.Create())hash=BitConverter.ToString(digest.ComputeHash(image.GetRawTextureData<byte>().ToArray())).Replace("-","");
   if(save)File.WriteAllBytes(Root+"../Views/shader-"+id+(portrait?"-P":"-L")+".png",image.EncodeToPNG());return hash;
  }finally{RenderTexture.active=old;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);if(image)UnityEngine.Object.Destroy(image);}
 }
 static IEnumerator Run(UXApp app){
  for(int i=0;i<20;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var cam=new GameObject("East shader review camera").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
  var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=cam.transform;cam.transform.position=new Vector3(55,2,-33);
  var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  while(!stream.Bound)yield return null;
  var sourceShader=AssetDatabase.LoadAssetAtPath<Shader>(Path);var text=File.ReadAllText(Path);
  var control=ShaderUtil.CreateShaderAsset(text.Replace("VanTu/MP1/East veranda daylight","Hidden/VanTu/EastControl"),false);
  var candidate=ShaderUtil.CreateShaderAsset(Structured(text).Replace("VanTu/MP1/East veranda daylight","Hidden/VanTu/EastStructured"),false);
  var renderers=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>r.sharedMaterials.Any(m=>m&&m.shader==sourceShader)).ToArray();
  if(renderers.Length!=4)throw new Exception("Expected four D2 wood renderers, found "+renderers.Length);
  var originals=renderers.Select(r=>r.sharedMaterials).ToArray();var controls=originals.Select(set=>set.Select(m=>m&&m.shader==sourceShader?new Material(m){shader=control}:m).ToArray()).ToArray();var candidates=originals.Select(set=>set.Select(m=>m&&m.shader==sourceShader?new Material(m){shader=candidate}:m).ToArray()).ToArray();
  File.WriteAllLines(Root+"shader-render-bindings.csv",new[]{"renderer,mesh,materials"}.Concat(renderers.Select((r,i)=>r.name+","+AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh)+","+string.Join(";",originals[i].Select(AssetDatabase.GetAssetPath)))));
  var rows=new List<string>{"station,orientation,mode,raw_sha256,eye_x,eye_y,eye_z,lod"};bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  void Bind(Material[][] mats){for(int i=0;i<renderers.Length;i++)renderers[i].sharedMaterials=mats[i];}
  try{
   foreach(var (id,eye,aim,lod) in new (string,Vector3,Vector3,int)[]{
    ("walk",new(55,1.65f,-46),new(55,4.3f,-25),0),
    ("oblique",new(47.2f,1.65f,-35),new(54,3.25f,-27.75f),0),
    ("screen",new(55.25f,2.55f,-30.70f),new(55,2.84f,-27.5f),0),
    ("switch-far",new(54,1.65f,-43),new(55,4,-25),1),
    ("switch-near",new(54,1.65f,-43),new(55,4,-25),0)}){
    cam.transform.position=eye;cam.transform.LookAt(aim);stream.display.ForceLOD(lod);vis.Inspect(eye);for(int i=0;i<35;i++)yield return null;while(stone.Busy)yield return null;
    foreach(bool portrait in new[]{false,true}){
     Bind(originals);string baseline=Shot(cam,id,portrait,true);
     rows.Add(FormattableString.Invariant($"{id},{(portrait?"P":"L")},baseline,{baseline},{eye.x},{eye.y},{eye.z},{lod}"));
     foreach(var (mode,mats) in new[]{("control",controls),("structured",candidates),("restored",originals)}){
      Bind(mats);string hash=Shot(cam,id+"-"+mode,portrait,false);
      if(hash!=baseline)Shot(cam,id+"-"+mode,portrait,true);
      rows.Add(FormattableString.Invariant($"{id},{(portrait?"P":"L")},{mode},{hash},{eye.x},{eye.y},{eye.z},{lod}"));
     }
     File.WriteAllLines(Root+"shader-render.csv",rows);
    }
   }
   File.WriteAllText(Root+"shader-render-complete.txt","Current v55 scene; same camera/light/time, runtime material clones only. No scene or source material saved. No physical-device test.\n");
  }finally{Bind(originals);ShaderUtil.allowAsyncCompilation=async;foreach(var m in controls.Concat(candidates).SelectMany(x=>x).Where(m=>m&&(m.shader==control||m.shader==candidate)).Distinct())UnityEngine.Object.Destroy(m);UnityEngine.Object.Destroy(control);UnityEngine.Object.Destroy(candidate);UnityEngine.Object.Destroy(cam.gameObject);}
 }
}
