using System;using System.IO;using System.Linq;using System.Text;using System.Collections;using System.Collections.Generic;using System.Security.Cryptography;
using UnityEngine;using UnityEngine.Profiling;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;

// Review-only clones. Never upload/discard a persistent asset or save the scene here.
[InitializeOnLoad]public static class MeshResidencyProof {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current/",Key="exterior.mesh-residency";
 static readonly string[] Names={"LowerRuns__Terra","MiddleRuns__Terra","UpperRuns__Terra"};
 static IEnumerator task;static int frame;static double deadline;
 static MeshResidencyProof(){EditorApplication.update+=Tick;}
 public static void Run(){if(File.Exists(Root+"residency-views.csv"))throw new Exception("Preserve evidence");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);deadline=EditorApplication.timeSinceStartup+300;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Residency proof timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static string Hash(Mesh m){
  using var sha=SHA256.Create();using var snap=MeshUtility.AcquireReadOnlyMeshData(m);var d=snap[0];
  for(int s=0;s<m.vertexBufferCount;s++){var b=d.GetVertexData<byte>(s).ToArray();sha.TransformBlock(b,0,b.Length,null,0);}
  var ix=d.GetIndexData<byte>().ToArray();sha.TransformFinalBlock(ix,0,ix.Length);return BitConverter.ToString(sha.Hash).Replace("-","");
 }
 static string Shot(Camera c,string name,bool portrait,bool save){
  int w=portrait?540:960,h=portrait?960:540;c.aspect=(float)w/h;c.fieldOfView=portrait?58:55;
  var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var previous=RenderTexture.active;Texture2D img=null;
  try{c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);Graphics.Blit(rt,resolved);RenderTexture.active=resolved;img=new Texture2D(w,h,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,w,h),0,0);img.Apply();var b=img.GetRawTextureData<byte>().ToArray();if(b.Count(x=>x>5)<w*h/10)throw new Exception("Black frame");if(save)File.WriteAllBytes(Root+"Views/residency-"+name+(portrait?"-P":"-L")+".png",img.EncodeToPNG());using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","");}
  finally{c.targetTexture=null;RenderTexture.active=previous;if(img)UnityEngine.Object.Destroy(img);RenderTexture.ReleaseTemporary(rt);RenderTexture.ReleaseTemporary(resolved);}
 }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<25;i++)yield return null;var pipeline=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=pipeline;
  foreach(var rend in app.actor.GetComponentsInChildren<Renderer>())rend.enabled=false;
  var all=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include);
  var fs=Names.Select(n=>all.Single(f=>f.name==n&&f.gameObject.scene==app.gameObject.scene)).ToArray();var original=fs.Select(f=>f.sharedMesh).ToArray();
  if(original.Any(m=>!m||!m.isReadable))throw new Exception("Unexpected source readability");
  var colliders=UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include);
  if(colliders.Any(c=>original.Contains(c.sharedMesh)))throw new Exception("Protected collider mesh");
  var skins=UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include);
  if(skins.Any(c=>original.Contains(c.sharedMesh)))throw new Exception("Skinned mesh target");
  var particles=UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include);
  foreach(var particle in particles){if(original.Contains(particle.shape.mesh)||original.Contains(particle.shape.meshRenderer?particle.shape.meshRenderer.GetComponent<MeshFilter>()?.sharedMesh:null))throw new Exception("Particle mesh target");}
  var copies=original.Select(m=>UnityEngine.Object.Instantiate(m)).ToArray();var metrics=new List<string>{"mesh,vertices,indices,source_hash,clone_hash,before_native_bytes,after_native_bytes,readable_after,bounds_equal"};var rows=new List<string>{"station,aspect,source,discarded,restored,equal,msaa"};
  var camera=new GameObject("Mesh residency review camera").AddComponent<Camera>();camera.CopyFrom(app.view);camera.enabled=false;camera.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;var cd=camera.GetUniversalAdditionalCameraData();var sd=app.view.GetUniversalAdditionalCameraData();cd.antialiasing=sd.antialiasing;cd.renderPostProcessing=sd.renderPostProcessing;
  var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=camera.transform;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=camera;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=camera.transform;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  try{
   for(int i=0;i<copies.Length;i++){
    var m=copies[i];string a=Hash(original[i]),b=Hash(m);if(a!=b)throw new Exception("Clone geometry differs");
    m.UploadMeshData(false);long before=Profiler.GetRuntimeMemorySizeLong(m);var bounds=m.bounds;long indices=0;for(int s=0;s<m.subMeshCount;s++)indices+=m.GetIndexCount(s);
    m.UploadMeshData(true);for(int j=0;j<10;j++)yield return null;long after=Profiler.GetRuntimeMemorySizeLong(m);if(m.isReadable||m.bounds!=bounds)throw new Exception("Discard or bounds changed");
    metrics.Add($"{Names[i]},{m.vertexCount},{indices},{a},{b},{before},{after},{m.isReadable},{m.bounds==bounds}");
   }
   File.WriteAllLines(Root+"residency-memory.csv",metrics);
   foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("court",new(0,1.65f,-40),new(0,14,34)),("west",new(-24,1.65f,0),new(0,15,34)),("porch",new(-24,5.265f,20.5f),new(-18,11.9f,18.2f)),("east",new(40,1.65f,25),new(0,18,35)),("rear",new(0,1.65f,77),new(0,17,37))}){
    camera.transform.position=eye;camera.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<35;i++)yield return null;while(stone.Busy)yield return null;
    foreach(bool portrait in new[]{false,true}){
     for(int i=0;i<fs.Length;i++)fs[i].sharedMesh=original[i];string a=Shot(camera,id+"-source",portrait,true);
     for(int i=0;i<fs.Length;i++)fs[i].sharedMesh=copies[i];string b=Shot(camera,id+"-discarded",portrait,false);
     for(int i=0;i<fs.Length;i++)fs[i].sharedMesh=original[i];string c=Shot(camera,id+"-restored",portrait,false);
     bool equal=a==b&&a==c;rows.Add($"{id},{(portrait?"P":"L")},{a},{b},{c},{equal},{((UniversalRenderPipelineAsset)pipeline).msaaSampleCount}");File.WriteAllLines(Root+"residency-views.csv",rows);if(!equal)throw new Exception("Image changed "+id);
    }
   }
   File.WriteAllText(Root+"residency-complete.txt","Review-only clones of three static R36 tile-run meshes. CPU discard via UploadMeshData(true). Source assets/scene untouched. No collider/skinned/particle-shape users among loaded scene objects. Mesh attributes/indices match before discard; bounds stable. Ten same-pose source/discard/restore captures matched. Native object memory is Editor D3D12 data, not Android RAM or FPS. No motion/stream/reload test yet.\n");
  }finally{for(int i=0;i<fs.Length;i++)fs[i].sharedMesh=original[i];foreach(var m in copies)UnityEngine.Object.Destroy(m);UnityEngine.Object.Destroy(camera.gameObject);ShaderUtil.allowAsyncCompilation=async;}
 }
}
