using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad]public static partial class PlinthReview {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/StoneCourt/",Key="plinth.review";
 static IEnumerator run;static int frame;static double deadline;
 static PlinthReview(){EditorApplication.update+=Tick;}
 public static void Probe(){
  if(File.Exists(Root+"Reports/"+(SessionState.GetBool(Key+".sampling",false)?(SamplingPrefix+".csv"):SessionState.GetBool(Key+".refine",false)?(SessionState.GetBool(Key+".portrait",false)?"plinth-refine-P.csv":"plinth-refine.csv"):"plinth-probe.csv")))throw new Exception("Preserve probe evidence");
  if(new DriveInfo("C").AvailableFreeSpace<6L*1024*1024*1024||new DriveInfo("E").AvailableFreeSpace<2L*1024*1024*1024)throw new Exception("Full scene reserve");
  EditorBuildSettings.scenes=NorthPorchDelivery.Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
  EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 public static void Refine(){SessionState.SetBool(Key+".refine",true);Probe();}
 public static void RefinePortrait(){SessionState.SetBool(Key+".portrait",true);Refine();}
 public static void SamplingResolved(){SessionState.SetBool(Key+".resolve",true);SamplingRuntime();}
 public static void SamplingRuntime(){SessionState.SetBool(Key+".runtime",true);Sampling();}
 public static void Sampling(){SessionState.SetBool(Key+".sampling",true);Probe();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(run==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;run=SessionState.GetBool(Key+".sampling",false)?SamplingGo(app):SessionState.GetBool(Key+".refine",false)?RefineGo(app):Go(app);deadline=EditorApplication.timeSinceStartup+300;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!run.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}
  catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}
 }
 static string Shot(Camera c,string name,bool portrait=false){
  int width=portrait?540:960,height=portrait?960:540;
  c.aspect=(float)width/height;c.fieldOfView=portrait?58:55;var rt=RenderTexture.GetTemporary(width,height,24);var old=RenderTexture.active;c.targetTexture=rt;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;
  var im=new Texture2D(width,height,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,width,height),0,0);im.Apply();string hash;using(var h=System.Security.Cryptography.SHA256.Create())hash=BitConverter.ToString(h.ComputeHash(im.GetRawTextureData<byte>().ToArray())).Replace("-","");
  File.WriteAllBytes(Root+"Views/plinth-"+name+".png",im.EncodeToPNG());UnityEngine.Object.Destroy(im);c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);return hash;
 }
 static Texture2D Constant(Color value,bool linear){var t=new Texture2D(2,2,TextureFormat.RGBA32,false,linear);t.SetPixels(Enumerable.Repeat(value,4).ToArray());t.Apply();return t;}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var c=new GameObject("Plinth material probe").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var targets=stone.surfaces.Where(s=>s.target.name.StartsWith("Stonework_")).Select(s=>s.target).ToArray();if(targets.Length!=2)throw new Exception("Stonework renderer count "+targets.Length);
  var gray=Constant(new Color(.5f,.5f,.5f,1),true);var plain=Constant(new Color(.54f,.55f,.548f,.25f),false);
  var rows=new List<string>{"camera,mode,sha256,detailed"};var bindings=new List<string>{"camera,renderer,mesh,material,base_map,normal_map"};bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  try{
   foreach(var (id,eye,aim)in new(string,Vector3,Vector3)[]{("court",new(0,1.65f,-40),new(0,14,34)),("southwest",new(-42,1.65f,-2),new(-8,11,34)),("close",new(-32,1.65f,35),new(-27.8f,1.78f,27))}){
    c.transform.position=eye;c.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
    var originals=targets.Select(r=>r.sharedMaterials).ToArray();
    for(int i=0;i<targets.Length;i++)foreach(var m in originals[i])bindings.Add(id+","+targets[i].name+","+AssetDatabase.GetAssetPath(targets[i].GetComponent<MeshFilter>().sharedMesh)+","+AssetDatabase.GetAssetPath(m)+","+AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap"))+","+AssetDatabase.GetAssetPath(m.GetTexture("_BumpMap")));
    foreach(string mode in new[]{"baseline","control","no-normal","plain-color","flat-lit","restored"}){
     Material[][] materials=null;
     try{
      if(mode!="baseline"&&mode!="restored"){
       materials=originals.Select(set=>set.Select(m=>new Material(m)).ToArray()).ToArray();
       for(int i=0;i<targets.Length;i++){
        foreach(var m in materials[i]){
         if(mode=="no-normal"||mode=="flat-lit"){m.SetFloat("_BumpScale",0);m.SetTexture("_Mineral",gray);}
         if(mode=="plain-color"||mode=="flat-lit"){m.SetTexture("_BaseMap",plain);m.SetTexture("_Mineral",gray);}
        }targets[i].sharedMaterials=materials[i];
       }
      }
      string hash=Shot(c,id+"-"+mode);rows.Add($"{id},{mode},{hash},{stone.Detailed}");File.WriteAllLines(Root+"Reports/plinth-probe.csv",rows);
     }finally{for(int i=0;i<targets.Length;i++)targets[i].sharedMaterials=originals[i];if(materials!=null)foreach(var m in materials.SelectMany(s=>s))UnityEngine.Object.Destroy(m);}
    }
   }
   File.WriteAllLines(Root+"Reports/plinth-probe-bindings.csv",bindings);
  }finally{ShaderUtil.allowAsyncCompilation=async;UnityEngine.Object.Destroy(gray);UnityEngine.Object.Destroy(plain);UnityEngine.Object.Destroy(c.gameObject);}
 }
}
