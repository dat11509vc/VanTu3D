using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad]public static class InnerRoofDiagnosis {
 const string Root="E:/VanTuEvidence/InnerRoofDiagnosis",Key="inner.roof.diagnosis";static IEnumerator task;static int frame;static double end;
 static InnerRoofDiagnosis(){EditorApplication.update+=Tick;}
 public static void Run(){if(new DriveInfo("E").AvailableFreeSpace<1024L*1024*1024)throw new Exception("Capture reserve");Directory.CreateDirectory(Root+"/Views");EditorSceneManager.OpenScene("Assets/FrameFinishStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(new DriveInfo("E").AvailableFreeSpace<256L*1024*1024)throw new Exception("Disk reserve");if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+240;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static Vector3 S(float x,float y,float h)=>new(x,h,y-148);
 static void Snap(Camera cam,string name,bool p){int w=p?540:960,h=p?960:540;cam.aspect=(float)w/h;cam.fieldOfView=p?58:55;var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Root+"/Views/"+name+(p?"-P":"-L")+".png",im.EncodeToPNG());UnityEngine.Object.Destroy(im);RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Inner roof diagnostic camera").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=cam.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var shader=Shader.Find("Hidden/VanTu/InnerRoofDiagnosis");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Diagnostic shader import failed");
  var targets=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.enabled&&(r.name=="RoofLow__Wood"||r.name=="RoofMid__Wood")).ToArray();
  if(targets.Length!=2)throw new Exception("Expected two exact source renderers");
  var old=targets.Select(r=>r.sharedMaterial).ToArray();if(old.Any(m=>m.shader.name!="VanTu/MP1/Eave reflected environment"))throw new Exception("Unexpected source shader");
  var clones=old.Select(m=>{var n=new Material(m);n.shader=shader;return n;}).ToArray();
  File.WriteAllLines(Root+"/targets.csv",new[]{"renderer,material,mesh,keywords"}.Concat(targets.Select((r,i)=>r.name+","+AssetDatabase.GetAssetPath(old[i])+","+AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh)+","+string.Join(";",old[i].shaderKeywords))));
  var eyes=new List<string>{"station,x,site_y,height,target_x,target_site_y,target_height"};
  foreach(var(id,eye,aim)in new[]{("north",S(0,218,1.65f),S(0,182,12)),("northeast",S(39,208,1.65f),S(0,182,12)),("interior",S(0,173,5.265f),S(0,187,10))}){
   cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
   foreach(string mode in new[]{"baseline","control","no-fallback","no-captured","no-normal","no-direct-spec","mask"}){
    Shader.SetGlobalFloat("_VT_InnerNoFallback",mode=="no-fallback"?1:0);Shader.SetGlobalFloat("_VT_InnerNoCaptured",mode=="no-captured"?1:0);Shader.SetGlobalFloat("_VT_InnerShowMask",mode=="mask"?1:0);
    for(int i=0;i<targets.Length;i++){clones[i].SetFloat("_BumpScale",mode=="no-normal"?0:old[i].GetFloat("_BumpScale"));if(mode=="no-direct-spec")clones[i].EnableKeyword("_SPECULARHIGHLIGHTS_OFF");else clones[i].DisableKeyword("_SPECULARHIGHLIGHTS_OFF");targets[i].sharedMaterial=mode=="baseline"?old[i]:clones[i];}
    // Detailed term diagnosis at the exact previously probed portrait camera only.
    if(id=="north"||mode=="baseline"||mode=="control"||mode=="no-fallback"){Snap(cam,id+"-"+mode,true);if(id!="north")Snap(cam,id+"-"+mode,false);}
   }
   for(int i=0;i<targets.Length;i++)targets[i].sharedMaterial=old[i];
   Shader.SetGlobalFloat("_VT_InnerNoFallback",0);Shader.SetGlobalFloat("_VT_InnerNoCaptured",0);Shader.SetGlobalFloat("_VT_InnerShowMask",0);
   eyes.Add(FormattableString.Invariant($"{id},{eye.x},{eye.z+148},{eye.y},{aim.x},{aim.z+148},{aim.y}"));
  }
  File.WriteAllLines(Root+"/eyes.csv",eyes);File.WriteAllText(Root+"/shader-check.txt","ShaderHasError="+ShaderUtil.ShaderHasError(shader)+"\nScene never saved; originals restored in memory.");
 }
}
