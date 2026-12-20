using System;using System.IO;using System.Linq;using System.Text;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using VanTu.UX00R02B;
public static partial class BranchVolumeReview {
 sealed class LodRig:IDisposable {
  bool disposed;
  public readonly LODGroup group;public readonly GameObject root;public readonly Mesh[] meshes;
  readonly MeshRenderer[] source;readonly bool[] sourceForce;readonly Texture2D texture;
  public readonly Material finish;public readonly MeshRenderer[] foliage;readonly GameObject twig;
  public LodRig(){
   var tree=GameObject.Find("MP1 | processional grove").transform.Find("Canopy 5");if(!tree||(tree.position-new Vector3(32,0,-102)).sqrMagnitude>1e-6f)throw new Exception("Wrong tree");
   var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/ApproachGrove/Sprigs.mat");source=tree.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.sharedMaterial==material).ToArray();if(source.Length!=2)throw new Exception("Leaf source count");
   foreach(var m in source.Select(r=>r.GetComponent<MeshFilter>().sharedMesh).Distinct())VerifyOriginal(m,"Grove_0_0_Sprigs");sourceForce=source.Select(r=>r.forceRenderingOff).ToArray();foreach(var r in source)r.forceRenderingOff=true;
   root=new GameObject("One-tree LOD proof only");root.transform.SetParent(tree,false);
   finish=new Material(material);texture=new Texture2D(2,2,TextureFormat.RGBA32,true,false);if(!texture.LoadImage(File.ReadAllBytes(Root+"Models/branch-volume-refined-leaf.png")))throw new Exception("Leaf texture");texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=2;texture.Apply(true,true);
   finish.SetTexture("_BaseMap",texture);finish.SetFloat("_AlphaClip",0);finish.DisableKeyword("_ALPHATEST_ON");finish.SetOverrideTag("RenderType","Opaque");finish.renderQueue=2000;
   meshes=new[]{LoadMesh("branch-volume-refined-leaf"),LoadMesh("branch-volume-lod1"),LoadMesh("branch-volume-lod2"),LoadMesh("branch-volume-refined-twigs")};foliage=new MeshRenderer[3];
   for(int k=0;k<3;k++){var o=new GameObject("Foliage LOD"+k);o.transform.SetParent(root.transform,false);o.AddComponent<MeshFilter>().sharedMesh=meshes[k];foliage[k]=o.AddComponent<MeshRenderer>();foliage[k].sharedMaterial=finish;}
   twig=new GameObject("Single HIGH twig renderer");twig.transform.SetParent(root.transform,false);twig.AddComponent<MeshFilter>().sharedMesh=meshes[3];var wood=twig.AddComponent<MeshRenderer>();wood.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/ApproachGrove/Bark.mat");
   group=root.AddComponent<LODGroup>();group.fadeMode=LODFadeMode.CrossFade;group.animateCrossFading=false;
   group.SetLODs(new[]{new LOD(.50f,new Renderer[]{foliage[0],wood}){fadeTransitionWidth=.12f},new LOD(.23f,new Renderer[]{foliage[1]}){fadeTransitionWidth=.12f},new LOD(.0001f,new Renderer[]{foliage[2]}){fadeTransitionWidth=0}});
   group.localReferencePoint=meshes[0].bounds.center;group.size=Mathf.Max(meshes[0].bounds.size.x,meshes[0].bounds.size.y,meshes[0].bounds.size.z);group.ForceLOD(-1);
   var pipeline=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;if(!pipeline.enableLODCrossFade)throw new Exception("Current pipeline disables crossfade; do not change asset to hide blocker");
   File.WriteAllText(Root+"Reports/"+Prefix+"-actual-runtime.txt",$"qualityCrossFade={QualitySettings.enableLODCrossFade}\nassetCrossFade={pipeline.enableLODCrossFade}\nfadeMode={group.fadeMode}\nanimate={group.animateCrossFading}\n"+string.Join("\n",group.GetLODs().Select(l=>$"threshold={l.screenRelativeTransitionHeight},width={l.fadeTransitionWidth}")));
   var rows=new List<string>{"mesh,vertices,triangles,index_format,vertex_stream_bytes,index_bytes,native_editor_object_bytes"};
   foreach(var m in meshes){long vb=Enumerable.Range(0,m.vertexBufferCount).Sum(s=>(long)m.vertexCount*m.GetVertexBufferStride(s));long ib=(long)m.GetIndexCount(0)*(m.indexFormat==IndexFormat.UInt16?2:4);rows.Add(FormattableString.Invariant($"{m.name},{m.vertexCount},{m.GetIndexCount(0)/3},{m.indexFormat},{vb},{ib},{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m)}"));}
   File.WriteAllLines(Root+"Reports/"+Prefix+"-mesh-memory.csv",rows);
   File.WriteAllText(Root+"Reports/"+Prefix+"-settings.json",FormattableString.Invariant($"{{\"lod_bias\":{QualitySettings.lodBias},\"maximum_lod\":{QualitySettings.maximumLODLevel},\"group_size_local\":{group.size},\"scale\":{root.transform.lossyScale.x},\"crossfade_enabled_pipeline\":true,\"animated_crossfade\":false,\"thresholds\":[0.50,0.23,0.0001],\"fade_widths\":[0.12,0.12,0],\"source_bark_lod_unchanged\":true,\"twig_renderers\":1}}"));
  }
  public void Dispose(){if(disposed)return;disposed=true;for(int k=0;k<source.Length;k++)source[k].forceRenderingOff=sourceForce[k];UnityEngine.Object.Destroy(root);foreach(var m in meshes)UnityEngine.Object.Destroy(m);UnityEngine.Object.Destroy(finish);UnityEngine.Object.Destroy(texture);}
 }
 static Mesh LoadMesh(string file){var d=PlinthContinuityEditor.Load(Root+"Models/"+file+".bin");var m=new Mesh{name=file,indexFormat=d.v.Length<=65535?IndexFormat.UInt16:IndexFormat.UInt32};m.vertices=d.v;m.normals=d.n;m.tangents=d.t;m.uv=d.uv;m.triangles=d.ix.Single();m.RecalculateBounds();m.UploadMeshData(true);var x=PlinthContinuityEditor.Read(m);if(!x.v.SequenceEqual(d.v)||!x.n.SequenceEqual(d.n)||!x.t.SequenceEqual(d.t)||!x.uv.SequenceEqual(d.uv)||!x.ix[0].SequenceEqual(d.ix[0]))throw new Exception("LOD readback changed");return m;}
 static IEnumerator LodGo(UXApp app){
  for(int k=0;k<20;k++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  using var rig=new LodRig();
  if(LODDither){try{var proof=DitherProof(app,rig);while(proof.MoveNext())yield return proof.Current;}finally{ShaderUtil.allowAsyncCompilation=async;rig.Dispose();}for(int k=0;k<8;k++)yield return null;yield break;}
  if(LODRenderPath){try{var probe=RenderPathProbe(app,rig);while(probe.MoveNext())yield return probe.Current;}finally{ShaderUtil.allowAsyncCompilation=async;rig.Dispose();}for(int k=0;k<8;k++)yield return null;yield break;}
  if(LODMotion){try{var walk=LodWalkRoutine(app,rig);while(walk.MoveNext())yield return walk.Current;}finally{ShaderUtil.allowAsyncCompilation=async;rig.Dispose();}for(int k=0;k<8;k++)yield return null;yield break;}
  var c=new GameObject("LOD distance review").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;var cd=c.GetUniversalAdditionalCameraData();var sd=app.view.GetUniversalAdditionalCameraData();cd.antialiasing=sd.antialiasing;cd.renderPostProcessing=sd.renderPostProcessing;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=c.transform;
  var rows=new List<string>{"horizontal_distance,aspect,mode,camera_x,camera_y,camera_z,fov,sha256"};
  try{foreach(float distance in new[]{8f,18f,32f,48f}){
   c.transform.position=LodEye(distance);c.transform.LookAt(new Vector3(32,3.5f,-102));courses.Inspect(c.transform.position);for(int k=0;k<40;k++)yield return null;while(stone.Busy)yield return null;
   foreach(bool p in new[]{false,true}){string high=null;foreach(var(mode,level)in new[]{("high",0),("automatic",-1),("restored",0)}){
    rig.group.ForceLOD(level);string hash=Shot(c,distance+"m-"+mode,p,mode!="restored");if(mode=="high")high=hash;if(mode=="restored"&&hash!=high)throw new Exception("HIGH restore mismatch "+distance);var eye=c.transform.position;rows.Add(FormattableString.Invariant($"{distance},{(p?"P":"L")},{mode},{eye.x},{eye.y},{eye.z},{c.fieldOfView},{hash}"));File.WriteAllLines(Root+"Reports/"+Prefix+"-proof.csv",rows);
   }}
  }
  var mask=CrossfadeMask(c,rig);while(mask.MoveNext())yield return mask.Current;
  }finally{rig.group.ForceLOD(-1);UnityEngine.Object.Destroy(c.gameObject);ShaderUtil.allowAsyncCompilation=async;rig.Dispose();}for(int k=0;k<8;k++)yield return null;
 }
 static Vector3 LodEye(float d)=>LODWest?new Vector3(32-d,1.65f,-102):LODNorth?new Vector3(27,1.65f,-102+Mathf.Sqrt(d*d-25)):new Vector3(32-d*.6f,1.65f,-102-d*.8f);
 static IEnumerator RenderPathProbe(UXApp app,LodRig rig){
  var priorCameras=Camera.allCameras;var priorStates=priorCameras.Select(c=>c.enabled).ToArray();foreach(var cam in priorCameras)cam.enabled=false;
  var c=new GameObject("Normal camera LOD diagnostic").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  c.GetUniversalAdditionalCameraData().renderPostProcessing=false;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;
  var mats=new Material[3];for(int k=0;k<3;k++){mats[k]=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mats[k].SetColor("_BaseColor",k==0?Color.red:k==1?Color.green:Color.blue);mats[k].SetFloat("_Cull",0);rig.foliage[k].sharedMaterial=mats[k];}
  int completed=0;Action<ScriptableRenderContext,Camera> rendered=(ctx,cam)=>{if(cam==c)completed++;};RenderPipelineManager.endCameraRendering+=rendered;
  var rows=new List<string>{"path,aspect,distance,completed_camera_renders,high_red,middle_green,far_blue,frame"};var saved=new HashSet<string>();
  try{foreach(bool p in new[]{false,true}){
   var rt=RenderTexture.GetTemporary(p?540:960,p?960:540,24,RenderTextureFormat.Default);var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);c.targetTexture=rt;c.aspect=(float)rt.width/rt.height;c.fieldOfView=p?58:55;
   try{foreach(string path in new[]{"request","normal"}){
    c.enabled=path=="normal";rig.group.ForceLOD(-1);
    foreach(float d in Enumerable.Range(0,21).Select(k=>12+k*.4f).Concat(Enumerable.Range(0,25).Select(k=>26+k*.5f))){
     c.transform.position=new Vector3(32-d,1.65f,-102);c.transform.LookAt(new Vector3(32,3.5f,-102));courses.Inspect(c.transform.position);
     int start=completed;
     if(path=="normal"){double end=EditorApplication.timeSinceStartup+12;while(completed-start<3){if(EditorApplication.timeSinceStartup>end)throw new Exception("Normal camera did not render");yield return null;}}
     else{for(int k=0;k<3;k++)yield return null;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);}
     var old=RenderTexture.active;RenderTexture.active=rt;try{tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();}finally{RenderTexture.active=old;}
     var px=tex.GetPixels32();int red=px.Count(x=>x.r>245&&x.g<10&&x.b<10),green=px.Count(x=>x.g>245&&x.r<10&&x.b<10),blue=px.Count(x=>x.b>245&&x.r<10&&x.g<10);
     rows.Add(FormattableString.Invariant($"{path},{(p?"P":"L")},{d},{completed-start},{red},{green},{blue},{Time.frameCount}"));File.WriteAllLines(Root+"Reports/branch-renderpath-probe.csv",rows);
     bool mixed=new[]{red,green,blue}.Count(n=>n>10)>1;string key=path+"-"+(p?"P":"L")+"-"+(red>10?"near":"far");
     if((mixed||d==16||d==32)&&saved.Add(key+(mixed?"-mixed":"-control")))File.WriteAllBytes(Root+"Views/branch-renderpath-"+key+(mixed?"-mixed":"-control")+".png",tex.EncodeToPNG());
    }
   }}finally{c.enabled=false;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);}
  }
  File.WriteAllText(Root+"Reports/branch-renderpath-complete.txt","Same transient tree, Unlit color IDs, camera/FOV. Normal camera captures awaited endCameraRendering at least three times per pose. Request captures use SubmitRenderRequest. No production save.\n");
  }finally{RenderPipelineManager.endCameraRendering-=rendered;c.enabled=false;UnityEngine.Object.Destroy(c.gameObject);for(int k=0;k<3;k++){rig.foliage[k].sharedMaterial=rig.finish;UnityEngine.Object.Destroy(mats[k]);}for(int k=0;k<priorCameras.Length;k++)if(priorCameras[k])priorCameras[k].enabled=priorStates[k];}
 }
 static IEnumerator DitherProof(UXApp app,LodRig rig){
  var priorCameras=Camera.allCameras;var priorStates=priorCameras.Select(c=>c.enabled).ToArray();foreach(var cam in priorCameras)cam.enabled=false;
  var c=new GameObject("LOD warm-up proof camera").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  var cd=c.GetUniversalAdditionalCameraData();cd.renderPostProcessing=false;
  var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;
  var mats=new Material[3];for(int k=0;k<3;k++){mats[k]=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mats[k].SetColor("_BaseColor",k==0?Color.red:k==1?Color.green:Color.blue);mats[k].SetFloat("_Cull",0);rig.foliage[k].sharedMaterial=mats[k];}
  int renders=0;Action<ScriptableRenderContext,Camera> callback=(ctx,cam)=>{if(cam==c)renders++;};RenderPipelineManager.endCameraRendering+=callback;
  var coldTexture=Shader.GetGlobalTexture("_DitheringTexture");float coldInv=Shader.GetGlobalFloat("_DitheringTextureInvSize");
  var rows=new List<string>{"state,texture_name,inverse_size,high_red,middle_green,far_blue,rgb_hash"};
  RenderTexture rt=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.Default);Texture2D image=new Texture2D(960,540,TextureFormat.RGB24,false);c.targetTexture=rt;c.aspect=960f/540;c.fieldOfView=55;c.transform.position=new Vector3(18,1.65f,-102);c.transform.LookAt(new Vector3(32,3.5f,-102));rig.group.ForceLOD(-1);
  byte[] Read(){var old=RenderTexture.active;RenderTexture.active=rt;try{image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();return image.GetRawTextureData<byte>().ToArray();}finally{RenderTexture.active=old;}}
  void Request(string state){var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);var bytes=Read();var px=image.GetPixels32();using var sha=System.Security.Cryptography.SHA256.Create();string hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");var tx=Shader.GetGlobalTexture("_DitheringTexture");rows.Add(FormattableString.Invariant($"{state},{(tx?tx.name:"NULL")},{Shader.GetGlobalFloat("_DitheringTextureInvSize")},{px.Count(x=>x.r>245&&x.g<10&&x.b<10)},{px.Count(x=>x.g>245&&x.r<10&&x.b<10)},{px.Count(x=>x.b>245&&x.r<10&&x.g<10)},{hash}"));File.WriteAllLines(Root+"Reports/branch-dither-causal.csv",rows);if(state=="cold"||state=="warm")File.WriteAllBytes(Root+"Views/branch-dither-"+state+".png",image.EncodeToPNG());}
  try{
   Request("cold");c.enabled=true;int first=renders;double end=EditorApplication.timeSinceStartup+12;while(renders-first<3){if(EditorApplication.timeSinceStartup>end)throw new Exception("Warm-up camera timeout");yield return null;}c.enabled=false;
   var warmTexture=Shader.GetGlobalTexture("_DitheringTexture");float warmInv=Shader.GetGlobalFloat("_DitheringTextureInvSize");Request("warm");
   Shader.SetGlobalTexture("_DitheringTexture",coldTexture);Shader.SetGlobalFloat("_DitheringTextureInvSize",coldInv);Request("reset_cold_globals");
   Shader.SetGlobalTexture("_DitheringTexture",warmTexture);Shader.SetGlobalFloat("_DitheringTextureInvSize",warmInv);Request("restore_warm_globals");
   for(int k=0;k<3;k++)rig.foliage[k].sharedMaterial=rig.finish;cd.renderPostProcessing=app.view.GetUniversalAdditionalCameraData().renderPostProcessing;
   c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(image);rt=null;image=null;
   var movement=new List<string>{"aspect,frame,distance,camera_y,completed_camera_renders"};
   foreach(bool portrait in new[]{false,true}){
    int w=portrait?360:640,h=portrait?640:360;string a=portrait?"P":"L";rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default);image=new Texture2D(w,h,TextureFormat.RGB24,false);c.targetTexture=rt;c.aspect=(float)w/h;c.fieldOfView=portrait?58:55;c.enabled=true;
    string output=Root+"Views/branch-dither-material-"+a+".mp4";if(File.Exists(output))throw new Exception("Preserve existing sweep");
    var err=new StringBuilder();var encoder=new System.Diagnostics.Process{StartInfo=new System.Diagnostics.ProcessStartInfo("C:/Users/Admin/AppData/Roaming/Python/Python314/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe",$"-nostdin -hide_banner -loglevel error -f rawvideo -pixel_format rgb24 -video_size {w}x{h} -framerate 20 -i pipe:0 -vf vflip -an -c:v libx264 -preset fast -crf 19 -pix_fmt yuv420p -movflags +faststart -n \"{output}\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true}};encoder.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(err)err.AppendLine(e.Data);};encoder.Start();encoder.BeginErrorReadLine();
    try{for(int frame=0;frame<161;frame++){
     float d=38-frame*(28f/160);c.transform.position=new Vector3(32-d,1.65f,-102);c.transform.LookAt(new Vector3(32,3.5f,-102));courses.Inspect(c.transform.position);int start=renders;double timeout=EditorApplication.timeSinceStartup+12;while(renders-start<3){if(EditorApplication.timeSinceStartup>timeout)throw new Exception("Sweep render timeout");yield return null;}
     encoder.StandardInput.BaseStream.Write(Read());movement.Add(FormattableString.Invariant($"{a},{frame},{d},1.65,{renders-start}"));
     if(new[]{0,30,40,48,135,140,145,160}.Contains(frame))File.WriteAllBytes(Root+"Views/branch-dither-material-"+a+"-"+frame.ToString("000")+".png",image.EncodeToPNG());
    }}finally{encoder.StandardInput.Close();if(!encoder.WaitForExit(20000)){encoder.Kill();throw new Exception("Sweep encoder timeout");}encoder.WaitForExit();File.WriteAllText(Root+"Reports/branch-dither-encoder-"+a+".txt",$"exit={encoder.ExitCode}\n"+err);if(encoder.ExitCode!=0)throw new Exception("Sweep encoder failure");encoder.Dispose();c.enabled=false;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(image);rt=null;image=null;}
   }
   File.WriteAllLines(Root+"Reports/branch-dither-material.csv",movement);File.WriteAllText(Root+"Reports/branch-dither-complete.txt","Causal global-state reset and restore; normal enabled camera material sweep. Camera path only, not motor/touch. No production mutation.\n");
  }finally{RenderPipelineManager.endCameraRendering-=callback;c.enabled=false;c.targetTexture=null;if(rt)RenderTexture.ReleaseTemporary(rt);if(image)UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(c.gameObject);for(int k=0;k<3;k++){rig.foliage[k].sharedMaterial=rig.finish;UnityEngine.Object.Destroy(mats[k]);}for(int k=0;k<priorCameras.Length;k++)if(priorCameras[k])priorCameras[k].enabled=priorStates[k];}
 }
 static IEnumerator CrossfadeMask(Camera c,LodRig rig){
  var mats=new Material[3];for(int k=0;k<3;k++){mats[k]=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mats[k].SetColor("_BaseColor",k==0?Color.red:k==1?Color.green:Color.blue);mats[k].SetFloat("_Cull",0);rig.foliage[k].sharedMaterial=mats[k];}
  var data=c.GetUniversalAdditionalCameraData();bool post=data.renderPostProcessing;data.renderPostProcessing=false;var rows=new List<string>{"distance,aspect,high_red,middle_green,far_blue"};
  try{rig.group.ForceLOD(-1);foreach(bool portrait in new[]{false,true})foreach(float distance in (LODNorth?Enumerable.Range(0,25).Select(k=>12+k*.25f).Concat(Enumerable.Range(0,21).Select(k=>26+k*.5f)).Concat(new[]{48f}):new[]{12f,14f,16f,18f,20f,26f,30f,32f,34f,36f,38f,42f,48f})){
   c.transform.position=LodEye(distance);c.transform.LookAt(new Vector3(32,3.5f,-102));c.aspect=portrait?540f/960:960f/540;c.fieldOfView=portrait?58:55;for(int k=0;k<3;k++)yield return null;
   var rt=RenderTexture.GetTemporary(portrait?540:960,portrait?960:540,24,RenderTextureFormat.Default);var previous=RenderTexture.active;Texture2D tex=null;
   try{var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();var pixels=tex.GetPixels32();int red=pixels.Count(x=>x.r>245&&x.g<10&&x.b<10),green=pixels.Count(x=>x.g>245&&x.r<10&&x.b<10),blue=pixels.Count(x=>x.b>245&&x.r<10&&x.g<10);rows.Add(FormattableString.Invariant($"{distance},{(portrait?"P":"L")},{red},{green},{blue}"));File.WriteAllLines(Root+"Reports/"+Prefix+"-crossfade-mask.csv",rows);if(distance==18||distance==36)File.WriteAllBytes(Root+"Views/"+Prefix+"-mask-"+distance+(portrait?"-P":"-L")+".png",tex.EncodeToPNG());
   }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);if(tex)UnityEngine.Object.Destroy(tex);}
  }}finally{for(int k=0;k<3;k++){rig.foliage[k].sharedMaterial=rig.finish;UnityEngine.Object.Destroy(mats[k]);}data.renderPostProcessing=post;}
 }
 static IEnumerator LodWalkRoutine(UXApp app,LodRig rig){
  const string encoderPath="C:/Users/Admin/AppData/Roaming/Python/Python314/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe";
  var actor=app.actor;var motor=app.Motor;var cam=app.view;string prefs=JsonUtility.ToJson(app.Prefs);bool cameraEnabled=cam.enabled;cam.enabled=false;
  var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  var upper=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(upper)upper.eye=cam.transform;
  var clearance=cam.GetComponent<SiteCameraClearance>();var north=cam.GetComponent<NorthPorchCameraClearance>();var rests=cam.GetComponents<RestPavilionCamera>();
  var summary=new List<string>{"aspect,frames,metres,min_foot,max_foot,completed,high_encoder_exit,lod_encoder_exit,pipeline_msaa"};
  try{foreach(bool portrait in new[]{false,true}){
   string aspect=portrait?"P":"L";int w=portrait?324:576,h=portrait?576:324;
   actor.enabled=false;actor.transform.position=new Vector3(27,.1f,-56);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int k=0;k<40;k++)motor.Tick(1f/60);
   app.OverrideViewport(w,h,new Rect(0,0,w,h));cam.aspect=(float)w/h;app.Follow=new FollowCamera(cam,actor.transform);app.Follow.Pinch(900,324);
   void Follow(){var d=new Vector3(32,3.5f,-102)-(actor.transform.position+Vector3.up*1.65f);app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg);app.Follow.Pitch=Mathf.Clamp(-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,-65,65);app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);if(north&&north.enabled)north.Resolve(1f/60);foreach(var r in rests)if(r.enabled)r.Resolve(1f/60);courses.Inspect(cam.transform.position);}
   for(int k=0;k<100;k++)Follow();for(int k=0;k<30;k++)yield return null;while(stone.Busy)yield return null;
   var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var image=new Texture2D(w,h,TextureFormat.RGB24,false);
   var encoders=new List<System.Diagnostics.Process>();var errors=new[]{new StringBuilder(),new StringBuilder()};
   for(int mode=0;mode<2;mode++){
    string tag=mode==0?"high":"automatic",output=Root+"Views/branch-lod-walk-"+aspect+"-"+tag+".mp4";if(File.Exists(output))throw new Exception("Preserve motion proof");
    var info=new System.Diagnostics.ProcessStartInfo(encoderPath,$"-nostdin -hide_banner -loglevel error -f rawvideo -pixel_format rgb24 -video_size {w}x{h} -framerate 15 -i pipe:0 -vf vflip -an -c:v libx264 -preset fast -crf 19 -pix_fmt yuv420p -movflags +faststart -n \"{output}\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
    var encoder=new System.Diagnostics.Process{StartInfo=info};int k=mode;encoder.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(errors[k])errors[k].AppendLine(e.Data);};encoder.Start();encoder.BeginErrorReadLine();encoders.Add(encoder);
   }
   var rows=new List<string>{"frame,leg,actor_x,foot_y,actor_z,camera_x,camera_y,camera_z,yaw,pitch,boom,fov,metres,relative_height_estimate,estimated_primary_lod,high_rgb_sha256,auto_rgb_sha256"};
   var goals=new[]{new Vector2(27,-107),new Vector2(27,-56)};int frame=0,leg=0,hold=0,stall=0,lastLevel=-1;float travel=0,minY=actor.transform.position.y,maxY=minY;bool completed=false;
   try{while(frame<1400&&hold<18){
    var previous=actor.transform.position;int priorLeg=leg;
    for(int tick=0;tick<4;tick++){var a=actor.transform.position;if(leg<goals.Length){var d=goals[leg]-new Vector2(a.x,a.z);if(d.magnitude<.06f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*Mathf.Min(.7f,d.magnitude*7),0);}else motor.HardStop();motor.Tick(1f/60);var b=actor.transform.position;travel+=Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));minY=Mathf.Min(minY,b.y);maxY=Mathf.Max(maxY,b.y);Follow();}
    if(leg==goals.Length)hold++;else if(Vector3.Distance(previous,actor.transform.position)<.0001f)stall++;else stall=0;
    if(stall>45)throw new Exception("LOD walk stalled at "+actor.transform.position);
    float distance=Vector3.Distance(cam.transform.position,rig.root.transform.TransformPoint(rig.group.localReferencePoint));float relative=rig.group.size*rig.root.transform.lossyScale.x*QualitySettings.lodBias/(2*distance*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f));int level=relative>.5f?0:relative>.23f?1:2;
    yield return null;var hashes=new string[2];
    for(int mode=0;mode<2;mode++){
     rig.group.ForceLOD(mode==0?0:-1);var active=RenderTexture.active;try{cam.targetTexture=rt;var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,request);RenderPipeline.SubmitRenderRequest(cam,request);Graphics.Blit(rt,resolved);RenderTexture.active=resolved;image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();}finally{cam.targetTexture=null;RenderTexture.active=active;}
     var bytes=image.GetRawTextureData<byte>().ToArray();if(bytes.Count(v=>v>5)<w*h/10)throw new Exception("Black motion frame");encoders[mode].StandardInput.BaseStream.Write(bytes,0,bytes.Length);using var sha=System.Security.Cryptography.SHA256.Create();hashes[mode]=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
     if(frame==0||leg!=priorLeg||level!=lastLevel)File.WriteAllBytes(Root+"Views/branch-lod-walk-"+aspect+"-"+frame.ToString("0000")+(mode==0?"-high":"-automatic")+".png",image.EncodeToPNG());
    }
    lastLevel=level;var p=actor.transform.position;var c=cam.transform.position;rows.Add(FormattableString.Invariant($"{frame},{leg},{p.x},{p.y},{p.z},{c.x},{c.y},{c.z},{app.Follow.Yaw},{app.Follow.Pitch},{app.Follow.ActualDistance},{cam.fieldOfView},{travel},{relative},{level},{hashes[0]},{hashes[1]}"));frame++;
   }completed=leg==goals.Length&&hold==18;if(!completed)throw new Exception("LOD walk incomplete");
   }finally{
    motor.HardStop();for(int k=0;k<encoders.Count;k++){var encoder=encoders[k];encoder.StandardInput.Close();if(!encoder.WaitForExit(20000)){encoder.Kill();throw new Exception("Encoder timeout");}encoder.WaitForExit();File.WriteAllText(Root+"Reports/branch-lod-walk-"+aspect+"-"+k+"-encoder.txt",errors[k].ToString());}
    File.WriteAllLines(Root+"Reports/branch-lod-walk-"+aspect+".csv",rows);cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);RenderTexture.ReleaseTemporary(resolved);UnityEngine.Object.Destroy(image);
    summary.Add(FormattableString.Invariant($"{aspect},{frame},{travel},{minY},{maxY},{completed},{encoders[0].ExitCode},{encoders[1].ExitCode},{((UniversalRenderPipelineAsset)QualitySettings.renderPipeline).msaaSampleCount}"));File.WriteAllLines(Root+"Reports/branch-lod-walk-summary.csv",summary);
   }
   if(encoders.Any(e=>e.ExitCode!=0))throw new Exception("Encoder failed");foreach(var e in encoders)e.Dispose();
  }
  if(JsonUtility.ToJson(app.Prefs)!=prefs)throw new Exception("Preferences changed");File.WriteAllText(Root+"Reports/branch-lod-walk-complete.txt","Native motor/follow/clearance; same poses rendered HIGH and automatic. Manual intent/yaw, not physical touch. Relative-height level is an estimate, not draw-call measurement. Video 15 fps is playback rate, not performance. No Android test.\n");
  }finally{rig.group.ForceLOD(-1);motor.HardStop();cam.enabled=cameraEnabled;}
 }
}
