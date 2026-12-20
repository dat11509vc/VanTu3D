using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using Unity.Collections;using VanTu.UX00R02B;
public static partial class PlinthReview {
 static string SamplingPrefix=>SessionState.GetBool(Key+".resolve",false)?"plinth-resolved":SessionState.GetBool(Key+".runtime",false)?"plinth-runtime":"plinth-sampling";
 static string SamplingShot(Camera c,string id,bool portrait,int samples,List<string> targets,bool save=true){
  int w=portrait?540:960,h=portrait?960:540;c.aspect=(float)w/h;c.fieldOfView=portrait?58:55;
  var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,samples);var resolved=samples>1?RenderTexture.GetTemporary(w,h,0,rt.format):rt;
  var old=RenderTexture.active;Texture2D im=null;c.targetTexture=rt;
  try{
   var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
   if(samples>1)Graphics.Blit(rt,resolved);RenderTexture.active=resolved;
   im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();string hash;using(var digest=System.Security.Cryptography.SHA256.Create())hash=BitConverter.ToString(digest.ComputeHash(im.GetRawTextureData<byte>().ToArray())).Replace("-","");
   if(im.GetRawTextureData<byte>().Count(v=>v>5)<w*h/10)throw new Exception("Invalid near-black capture: "+id);
   if(save)File.WriteAllBytes(Root+"Views/"+SamplingPrefix+"-"+id+(portrait?"-P":"-L")+".png",im.EncodeToPNG());
   var rp=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;var data=c.GetUniversalAdditionalCameraData();
   targets.Add($"{id},{(portrait?"P":"L")},{samples},{rt.antiAliasing},{SystemInfo.GetRenderTextureSupportedMSAASampleCount(rt.descriptor)},{c.allowMSAA},{rp.msaaSampleCount},{data.scriptableRenderer.supportedRenderingFeatures.msaa},{data.antialiasing},{data.renderPostProcessing},{hash}");
   if(rt.antiAliasing!=samples||!c.allowMSAA||rp.msaaSampleCount!=2||!data.scriptableRenderer.supportedRenderingFeatures.msaa)throw new Exception("Sampling assumptions not met");return hash;
  }finally{c.targetTexture=null;RenderTexture.active=old;if(im)UnityEngine.Object.Destroy(im);if(samples>1)RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
 }
 static bool SectionHit(Ray ray,Vector3 a,Vector3 b,Vector3 c,out float d){
  d=0;var ab=b-a;var ac=c-a;var p=Vector3.Cross(ray.direction,ac);float det=Vector3.Dot(ab,p);if(Mathf.Abs(det)<1e-9f)return false;var q=ray.origin-a;float u=Vector3.Dot(q,p)/det;if(u<0||u>1)return false;var v=Vector3.Cross(q,ab);float w=Vector3.Dot(ray.direction,v)/det;if(w<0||u+w>1)return false;d=Vector3.Dot(ac,v)/det;return d>0;
 }
 static void Sections(StoneFinishStream stone){
  float[] heights={1.16f,1.17f,1.179f,1.185f,1.19f,1.195f,1.201f,1.21f,1.225f,1.24f};var rays=heights.Select(y=>new Ray(new Vector3(-29,y,29.9f),Vector3.right)).ToArray();var best=Enumerable.Repeat(float.PositiveInfinity,rays.Length).ToArray();var lines=new string[rays.Length];
  foreach(var s in stone.surfaces){var renderer=s.target;if(!renderer.enabled||!rays.Any(r=>renderer.bounds.IntersectRay(r)))continue;var f=renderer.GetComponent<MeshFilter>();var mesh=f.sharedMesh;using var data=MeshUtility.AcquireReadOnlyMeshData(mesh);using var vertices=new NativeArray<Vector3>(data[0].vertexCount,Allocator.Temp);data[0].GetVertices(vertices);
   for(int sub=0;sub<mesh.subMeshCount;sub++){using var ix=new NativeArray<int>(data[0].GetSubMesh(sub).indexCount,Allocator.Temp);data[0].GetIndices(ix,sub,true);
    for(int t=0;t<ix.Length;t+=3){var a=f.transform.TransformPoint(vertices[ix[t]]);var b=f.transform.TransformPoint(vertices[ix[t+1]]);var c=f.transform.TransformPoint(vertices[ix[t+2]]);
     for(int i=0;i<rays.Length;i++){if(!SectionHit(rays[i],a,b,c,out float d)||d>=best[i])continue;best[i]=d;var p=rays[i].GetPoint(d);lines[i]=FormattableString.Invariant($"{heights[i]},29.9,{renderer.name},{sub},{t/3},{p.x},{p.y},{p.z},{(-28-p.x)*1000},{AssetDatabase.GetAssetPath(mesh)}");}
    }
   }
  }File.WriteAllLines(Root+"Reports/"+SamplingPrefix+"-sections.csv",new[]{"sample_y,sample_z,renderer,submesh,triangle,hit_x,hit_y,hit_z,projection_from_nominal_mm,mesh"}.Concat(lines.Select(x=>x??"MISS")));
 }
 static IEnumerator SamplingGo(UXApp app){
  for(int i=0;i<20;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;var fallback=GraphicsSettings.currentRenderPipeline;QualitySettings.renderPipeline=live;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var c=new GameObject("Plinth sampling review").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  var originalData=app.view.GetUniversalAdditionalCameraData();var cameraData=c.GetUniversalAdditionalCameraData();cameraData.antialiasing=originalData.antialiasing;cameraData.antialiasingQuality=originalData.antialiasingQuality;cameraData.renderPostProcessing=originalData.renderPostProcessing;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var targets=stone.surfaces.Where(s=>s.target.name.StartsWith("Stonework_")).Select(s=>s.target.GetComponent<MeshFilter>()).ToArray();var originals=targets.Select(t=>t.sharedMesh).ToArray();
  var audit=new List<string>();var components=new List<string>();var refined=targets.Select(t=>Refined(t,audit,components)).ToArray();
  var lights=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(l=>l.enabled&&l.type==LightType.Directional).ToArray();var shadowModes=lights.Select(l=>l.shadows).ToArray();
  var rows=new List<string>{"id,orientation,requested_samples,target_samples,supported_samples,allow_msaa,pipeline_samples,renderer_msaa,post_aa,post_processing,raw_sha256"};
  File.WriteAllLines(Root+"Reports/"+SamplingPrefix+"-settings.txt",new[]{"API="+SystemInfo.graphicsDeviceType,"Preserved runtime pipeline="+(live?live.name:"null"),"Fallback on disable="+(fallback?fallback.name:"null"),"Runtime shader distance="+((UniversalRenderPipelineAsset)live).shadowDistance,"Main camera allowMSAA="+app.view.allowMSAA,"Main camera post AA="+originalData.antialiasing,"Main camera postprocessing="+originalData.renderPostProcessing}.Concat(lights.Select(l=>l.name+" shadows="+l.shadows+" strength="+l.shadowStrength+" bias="+l.shadowBias+" normalBias="+l.shadowNormalBias)));
  bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  try{
   foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("close",new(-32,1.65f,35),new(-27.8f,1.78f,27)),("southwest",new(-42,1.65f,-2),new(-8,11,34)),("court",new(0,1.65f,-40),new(0,14,34))}){
    c.transform.position=eye;c.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
    if(id=="close")Sections(stone);
    foreach(bool portrait in new[]{false,true}){
     foreach(bool candidate in new[]{false,true}){
      for(int i=0;i<targets.Length;i++)targets[i].sharedMesh=candidate?refined[i]:originals[i];string name=id+"-"+(candidate?"edge8":"baseline");
      if(id=="close")SamplingShot(c,name+"-single",portrait,1,rows);
      string hash=SamplingShot(c,name+"-msaa2",portrait,2,rows);
      if(id=="close"){
       foreach(var light in lights)light.shadows=LightShadows.None;SamplingShot(c,name+"-no-shadow",portrait,2,rows);
       for(int i=0;i<lights.Length;i++)lights[i].shadows=shadowModes[i];string restored=SamplingShot(c,name+"-shadow-restored",portrait,2,rows,true);File.WriteAllLines(Root+"Reports/"+SamplingPrefix+".csv",rows);if(hash!=restored)throw new Exception("Shadow restore image mismatch");
      }
      File.WriteAllLines(Root+"Reports/"+SamplingPrefix+".csv",rows);
     }
     for(int i=0;i<targets.Length;i++)targets[i].sharedMesh=originals[i];SamplingShot(c,id+"-geometry-restored",portrait,2,rows,false);
     File.WriteAllLines(Root+"Reports/"+SamplingPrefix+".csv",rows);
    }
   }
  }finally{for(int i=0;i<targets.Length;i++){targets[i].sharedMesh=originals[i];UnityEngine.Object.Destroy(refined[i]);}for(int i=0;i<lights.Length;i++)lights[i].shadows=shadowModes[i];ShaderUtil.allowAsyncCompilation=async;UnityEngine.Object.Destroy(c.gameObject);}
 }
}
