using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad]public static class ShadowReview {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current/",Key="exterior.shadow.review";
 static bool Matched=>SessionState.GetBool(Key+".matched",false);
 public static void MatchedRun(){SessionState.SetBool(Key+".matched",true);Run();}
 static bool Calibrated=>SessionState.GetBool(Key+".calibrated",false);
 static string Prefix=>Matched?"shadow-matched":Calibrated?"shadow-calibrated":"shadow";
 public static void CalibratedRun(){SessionState.SetBool(Key+".calibrated",true);Run();}
 static IEnumerator task;static int frame;static double deadline;
 static ShadowReview(){EditorApplication.update+=Tick;}
 public static void Run(){
  if(File.Exists(Root+Prefix+"-review.csv"))throw new Exception("Preserve shadow evidence");
  if(new DriveInfo("C").AvailableFreeSpace<6L*1024*1024*1024||new DriveInfo("E").AvailableFreeSpace<2L*1024*1024*1024)throw new Exception("Full scene reserve");
  EditorBuildSettings.scenes=NorthPorchDelivery.Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);deadline=EditorApplication.timeSinceStartup+360;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Shadow review timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}
  catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}
 }
 static string Shot(Camera c,string id,bool portrait,UniversalRenderPipelineAsset rp,List<string> rows,bool save){
  int w=portrait?540:960,h=portrait?960:540;c.aspect=(float)w/h;c.fieldOfView=portrait?58:55;
  var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var prior=RenderTexture.active;Texture2D image=null;c.targetTexture=rt;
  try{
   var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);Graphics.Blit(rt,resolved);RenderTexture.active=resolved;
   image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();var bytes=image.GetRawTextureData<byte>().ToArray();if(bytes.Count(v=>v>5)<w*h/10)throw new Exception("Invalid black capture");
   string hash;using(var sha=System.Security.Cryptography.SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
   if(save)File.WriteAllBytes(Root+"Views/"+Prefix+"-"+id+(portrait?"-P":"-L")+".png",image.EncodeToPNG());
   var serialized=new SerializedObject(rp);int quality=serialized.FindProperty("m_SoftShadowQuality").intValue;
   rows.Add(FormattableString.Invariant($"{id},{(portrait?"P":"L")},{rp.supportsSoftShadows},{quality},{rp.shadowCascadeCount},{rp.shadowDistance},{rp.cascade2Split},{rp.mainLightShadowmapResolution},{rt.antiAliasing},{rp.shadowDepthBias},{rp.shadowNormalBias},{Shader.IsKeywordEnabled("_SHADOWS_SOFT")},{Shader.IsKeywordEnabled("_SHADOWS_SOFT_LOW")},{Shader.IsKeywordEnabled("_SHADOWS_SOFT_MEDIUM")},{hash}"));
   File.WriteAllLines(Root+Prefix+"-review.csv",rows);return hash;
  }finally{c.targetTexture=null;RenderTexture.active=prior;if(image)UnityEngine.Object.Destroy(image);RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
 }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var live=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var c=new GameObject("Exterior shadow review").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  var sourceData=app.view.GetUniversalAdditionalCameraData();var data=c.GetUniversalAdditionalCameraData();data.antialiasing=sourceData.antialiasing;data.renderPostProcessing=sourceData.renderPostProcessing;
  var arrival=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();arrival.enabled=false;
  var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=c.transform;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var soft=UnityEngine.Object.Instantiate(live);soft.name="Transient low soft shadow review";var settings=new SerializedObject(soft);settings.FindProperty("m_SoftShadowsSupported").boolValue=true;settings.FindProperty("m_SoftShadowQuality").intValue=1;if(Matched){settings.FindProperty("m_ShadowDepthBias").floatValue=live.shadowDepthBias/2.5f;settings.FindProperty("m_ShadowNormalBias").floatValue=live.shadowNormalBias/2.5f;}settings.ApplyModifiedPropertiesWithoutUndo();
  var lights=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(l=>l.enabled&&l.type==LightType.Directional).ToArray();var modes=lights.Select(l=>l.shadows).ToArray();var depth=lights.Select(l=>l.shadowBias).ToArray();var normal=lights.Select(l=>l.shadowNormalBias).ToArray();var added=new List<UniversalAdditionalLightData>();
  if(Calibrated)foreach(var light in lights){if(light.TryGetComponent<UniversalAdditionalLightData>(out _))throw new Exception("Calibration expects no existing light metadata");var d=light.gameObject.AddComponent<UniversalAdditionalLightData>();d.usePipelineSettings=false;d.softShadowQuality=SoftShadowQuality.Low;added.Add(d);}
  File.WriteAllLines(Root+Prefix+"-settings.txt",new[]{"API="+SystemInfo.graphicsDeviceType,"Runtime="+live.name,"MSAA="+live.msaaSampleCount,"Baseline pipeline bias="+live.shadowDepthBias+" / "+live.shadowNormalBias,"Candidate pipeline bias="+soft.shadowDepthBias+" / "+soft.shadowNormalBias,"Camera.allowMSAA="+c.allowMSAA,"PostAA="+data.antialiasing,"Postprocessing="+data.renderPostProcessing}.Concat(lights.Select(l=>l.name+" shadows="+l.shadows+" override="+(l.TryGetComponent<UniversalAdditionalLightData>(out var ld)?ld.softShadowQuality.ToString():"none")+" bias="+l.shadowBias+" normalBias="+l.shadowNormalBias)));
  if(live.supportsSoftShadows||!soft.supportsSoftShadows||live.msaaSampleCount!=2||lights.Any(l=>l.shadows!=LightShadows.Soft))throw new Exception("Unexpected baseline");
  bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;var rows=new List<string>{"id,orientation,soft_supported,soft_quality,cascades,shadow_distance,split,atlas_resolution,samples,pipeline_depth_bias,pipeline_normal_bias,soft_keyword,soft_low_keyword,soft_medium_keyword,raw_sha256"};
  try{
   foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("court",new(0,1.65f,-40),new(0,14,34)),("southwest",new(-42,1.65f,-2),new(-8,11,34)),("porch",new(0,5.265f,16.8f),new(0,9,23)),("door",new(0,5.265f,20.3f),new(0,7.5f,42))}){
    c.transform.position=eye;c.transform.LookAt(aim);courses.Inspect(eye);ArrivalShadow.Apply(live,eye.z);ArrivalShadow.Apply(soft,eye.z);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
    foreach(bool portrait in new[]{false,true}){
     QualitySettings.renderPipeline=live;for(int i=0;i<3;i++)yield return null;var baseline=Shot(c,id+"-baseline",portrait,live,rows,true);
     QualitySettings.renderPipeline=soft;if(Calibrated)for(int k=0;k<lights.Length;k++){lights[k].shadowBias=depth[k]/1.5f;lights[k].shadowNormalBias=normal[k]/1.5f;}for(int i=0;i<3;i++)yield return null;Shot(c,id+"-soft-low",portrait,soft,rows,true);
     QualitySettings.renderPipeline=live;for(int k=0;k<lights.Length;k++){lights[k].shadowBias=depth[k];lights[k].shadowNormalBias=normal[k];}for(int i=0;i<3;i++)yield return null;
     if((id=="southwest"||id=="porch")&&portrait){foreach(var l in lights)l.shadows=LightShadows.None;Shot(c,id+"-no-shadow",portrait,live,rows,true);for(int i=0;i<lights.Length;i++)lights[i].shadows=modes[i];}
     var restored=Shot(c,id+"-restored",portrait,live,rows,false);if(baseline!=restored)throw new Exception("Shadow review restore mismatch: "+id);
    }
   }
  }finally{QualitySettings.renderPipeline=live;for(int i=0;i<lights.Length;i++){lights[i].shadows=modes[i];lights[i].shadowBias=depth[i];lights[i].shadowNormalBias=normal[i];}foreach(var d in added)UnityEngine.Object.Destroy(d);ShaderUtil.allowAsyncCompilation=async;UnityEngine.Object.Destroy(soft);UnityEngine.Object.Destroy(c.gameObject);}
 }
}
