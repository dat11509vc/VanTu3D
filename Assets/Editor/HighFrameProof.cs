using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad]public static class HighFrameProof {
 const string Root="E:/VanTuEvidence/HighFrameResponse",Dir="Assets/HighFrameStudy/",Main=Dir+"MP1Visit.unity",Base="Assets/EaveResponseStudy/MP1Visit.unity",Key="high.frame.proof";static IEnumerator task;static int frame;static double end;
 static HighFrameProof(){EditorApplication.update+=Tick;}
 static MeshRenderer Target()=>GameObject.Find("R35 exterior").GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Facade__Wood"&&r.enabled);
 public static void Run(){if(!File.Exists(Main))Prepare();EditorSceneManager.OpenScene(SessionState.GetBool(Key+".integrated",false)?"Assets/FrameFinishStudy/MP1Visit.unity":Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 public static void IntegratedReview(){SessionState.SetBool(Key+".integrated",true);Run();}
 static void Prepare(){
  Directory.CreateDirectory(Dir);File.Copy("D:/SOURCE/VanTu3D/Docs/Programme/HighFrameResponse/Source/HighFrame.shader",Dir+"HighFrame.shader",false);AssetDatabase.Refresh();var shader=Shader.Find("VanTu/MP1/Timber with upper roof reflection");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("shader");
  var sc=EditorSceneManager.OpenScene(Base);var r=Target();var old=r.sharedMaterial;if(AssetDatabase.GetAssetPath(old)!="Assets/CourtyardSky/Core Wood in daylight.mat")throw new Exception("material baseline");
  var tex=AssetDatabase.LoadAssetAtPath<Texture2DArray>("Assets/EaveResponseStudy/Roof radiance.asset");if(!tex||tex.depth!=12)throw new Exception("radiance");var m=new Material(old){shader=shader,name="High frame roof response"};m.SetTexture("_RoofRadiance",tex);AssetDatabase.CreateAsset(m,Dir+"High frame.mat");r.sharedMaterial=m;EditorSceneManager.SaveScene(sc,Main,true);AssetDatabase.SaveAssets();
 }
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+240;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static Vector3 S(float x,float y,float h)=>new(x,h,y-148);
 static void Snap(Camera cam,string name,bool p){int w=p?540:960,h=p?960:540;cam.aspect=(float)w/h;cam.fieldOfView=p?58:55;var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Root+"/Views/"+name+(p?"-P":"-L")+".png",im.EncodeToPNG());UnityEngine.Object.Destroy(im);RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);}
 static IEnumerator Go(UXApp app){
  Directory.CreateDirectory(Root+"/Views");for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("High frame review").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=cam.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var target=Target();var candidate=target.sharedMaterial;var old=AssetDatabase.LoadAssetAtPath<Material>("Assets/CourtyardSky/Core Wood in daylight.mat");
  bool integrated=SessionState.GetBool(Key+".integrated",false);if(target.bounds.max.y>18.5f||!old.IsKeywordEnabled("_ENVIRONMENTREFLECTIONS_OFF"))throw new Exception("material domain changed");
  foreach(string property in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_Facing","_Away","_PorchRadiance"}){if(candidate.GetTexture(property)!=old.GetTexture(property)||candidate.GetTextureScale(property)!=old.GetTextureScale(property)||candidate.GetTextureOffset(property)!=old.GetTextureOffset(property))throw new Exception("texture "+property);}
  foreach(string property in new[]{"_BumpScale","_Smoothness","_Metallic","_OcclusionStrength","_Cull","_Surface","_ZWrite"})if(candidate.GetFloat(property)!=old.GetFloat(property))throw new Exception("scalar "+property);
  if(candidate.GetColor("_BaseColor")!=old.GetColor("_BaseColor")||!candidate.shaderKeywords.OrderBy(x=>x).SequenceEqual(old.shaderKeywords.OrderBy(x=>x)))throw new Exception("color or keywords");
  var eyes=new List<string>{"station,x,site_y,height,target_x,target_site_y,target_height"};
  foreach(var(id,eye,aim)in new[]{("close-west",S(-23,158,1.65f),S(0,178,13.2f)),("close-east",S(23,158,1.65f),S(0,178,13.2f)),("court",S(-23,140,1.65f),S(0,178,12)),("axis",S(0,107,1.65f),S(0,178,13.2f)),("along-porch",S(24,168.5f,5.265f),S(-1,169.5f,9.7f))}){
   if(integrated&&!id.StartsWith("close-"))continue;
   cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
   foreach(bool revised in (integrated?new[]{true}:new[]{false,true})){target.sharedMaterial=revised?candidate:old;Snap(cam,(integrated?"integrated-":"")+id+(revised?"-new":"-old"),false);Snap(cam,(integrated?"integrated-":"")+id+(revised?"-new":"-old"),true);}
   eyes.Add(FormattableString.Invariant($"{id},{eye.x},{eye.z+148},{eye.y},{aim.x},{aim.z+148},{aim.y}"));
  }
  File.WriteAllLines(Root+(integrated?"/integrated-eyes.csv":"/eyes.csv"),eyes);File.WriteAllText(Root+"/material-qa.json","{\"original_texture_references_and_transforms_equal\":true,\"original_scalars_color_keywords_equal\":true,\"new_texture_reuses_v50_roof_array\":true,\"new_shader_has_errors\":"+ShaderUtil.ShaderHasError(candidate.shader).ToString().ToLower()+"}");
 }
}
