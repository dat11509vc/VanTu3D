using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;using System.Globalization;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad]public static class HallShadowProbe {
 const string Root="E:/VanTuEvidence/HallExperienceReview",Key="hall.shadow.probe";static IEnumerator task;static int frame=-1;static double end;
 static HallShadowProbe(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/InnerRoofStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);end=EditorApplication.timeSinceStartup+300;}if(EditorApplication.timeSinceStartup>end)throw new Exception("Shadow proof timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception ex){Debug.LogException(ex);File.WriteAllText(Root+"/ShadowProbe/failure.txt",ex.ToString());SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static void Photo(Camera cam,int w,int h,string name){var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Root+"/ShadowProbe/Views/"+name+".png",im.EncodeToPNG());UnityEngine.Object.Destroy(im);RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<25;i++)yield return null;var pipe=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;if(EditorUtility.IsPersistent(pipe))throw new Exception("Runtime pipeline required");
  var driver=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();driver.enabled=false;app.enabled=false;QualitySettings.renderPipeline=pipe;
  foreach(var mr in app.actor.GetComponentsInChildren<Renderer>())mr.forceRenderingOff=true;
  var sun=RenderSettings.sun;var savedSun=sun.shadows;var lightData=sun.GetUniversalAdditionalLightData();var savedLightQuality=lightData.softShadowQuality;
  var serial=new SerializedObject(pipe);bool savedSoft=serial.FindProperty("m_SoftShadowsSupported").boolValue;int savedQuality=serial.FindProperty("m_SoftShadowQuality").intValue;
  if(savedSoft)throw new Exception("Expected hard-shadow baseline");
  var cam=app.view;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var rows=new List<string>{"station,zoom,orientation,state,eye_x,eye_site_y,eye_y,fov,resolution,cascades,range,near_split,bias_depth,bias_normal,soft_support,quality,sun_shadow,light_quality,pending_textures,compiling"};
  foreach(string orientation in new[]{"L","P"}){var lines=File.ReadAllLines(Root+"/"+orientation+"-views.csv");var keys=lines[0].Split(',');foreach(var line in lines.Skip(1)){
   var vals=line.Split(',');var v=keys.Select((k,i)=>(k,i)).ToDictionary(t=>t.k,t=>vals[t.i]);if(v["zoom"]!=(v["station"]=="porch"?"default":"near"))continue;
   float F(string k)=>float.Parse(v[k],CultureInfo.InvariantCulture);bool portrait=orientation=="P";int w=portrait?540:960,h=portrait?960:540;
   app.OverrideViewport(w,h,new Rect(0,0,w,h));cam.aspect=(float)w/h;cam.fieldOfView=F("fov");cam.transform.SetPositionAndRotation(new Vector3(F("eye_x"),F("eye_y"),F("eye_site_y")-148),Quaternion.Euler(F("pitch"),F("yaw"),0));ArrivalShadow.Apply(pipe,cam.transform.position.z);courses.Inspect(cam.transform.position);
   for(int i=0;i<45;i++)yield return null;while(stone.Busy)yield return null;
   foreach(string state in new[]{"hard","soft-low","restored"}){
    bool soft=state=="soft-low";serial.Update();serial.FindProperty("m_SoftShadowsSupported").boolValue=soft?true:savedSoft;serial.FindProperty("m_SoftShadowQuality").intValue=soft?1:savedQuality;serial.ApplyModifiedPropertiesWithoutUndo();sun.shadows=soft?LightShadows.Soft:savedSun;lightData.softShadowQuality=soft?SoftShadowQuality.Low:savedLightQuality;
    for(int i=0;i<25;i++)yield return null;Photo(cam,w,h,v["station"]+"-"+state+"-"+orientation);
    rows.Add(FormattableString.Invariant($"{v["station"]},{v["zoom"]},{orientation},{state},{cam.transform.position.x},{cam.transform.position.z+148},{cam.transform.position.y},{cam.fieldOfView},{pipe.mainLightShadowmapResolution},{pipe.shadowCascadeCount},{pipe.shadowDistance},{pipe.cascade2Split*pipe.shadowDistance},{pipe.shadowDepthBias},{pipe.shadowNormalBias},{pipe.supportsSoftShadows},{serial.FindProperty("m_SoftShadowQuality").intValue},{sun.shadows},{lightData.softShadowQuality},{Texture.streamingTexturePendingLoadCount},{ShaderUtil.anythingCompiling}"));
   }
  }}
  File.WriteAllLines(Root+"/ShadowProbe/settings.csv",rows);File.WriteAllText(Root+"/ShadowProbe/complete.txt","Runtime-only filtering diagnostic. Atlas, cascades, split, biases, sun direction, geometry/materials unchanged. No scene save. Avatar excluded in all three states.\n");
 }
}
