using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using Unity.Collections;using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad]public static class LedgerRecovery {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current/",Scene="Assets/NorthPorchStudy/MP1Visit.unity",Asset="Assets/PorchContinuity/Frame single ledgers.asset",Original="Assets/PorchContinuity/Frame without outer stock.asset",Key="exterior.ledger";
 static IEnumerator task;static int frame;static double deadline;
 static LedgerRecovery(){EditorApplication.update+=Tick;}
 static MeshFilter Find()=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f=>f.name=="Facade__Wood"&&f.GetComponent<MeshRenderer>().enabled);
 static int[] Bits(PlinthContinuityEditor.Data d,int k)=>new[]{d.v[k].x,d.v[k].y,d.v[k].z,d.n[k].x,d.n[k].y,d.n[k].z,d.t[k].x,d.t[k].y,d.t[k].z,d.t[k].w,d.uv[k].x,d.uv[k].y}.Select(BitConverter.SingleToInt32Bits).ToArray();
 static void Equal(PlinthContinuityEditor.Data a,PlinthContinuityEditor.Data b){if(a.v.Length!=b.v.Length||a.ix.Length!=b.ix.Length)throw new Exception("Length");for(int k=0;k<a.v.Length;k++)if(!Bits(a,k).SequenceEqual(Bits(b,k)))throw new Exception("Attribute "+k);for(int s=0;s<a.ix.Length;s++)if(!a.ix[s].SequenceEqual(b.ix[s]))throw new Exception("Index");}
 public static void Proof(){
  if(File.Exists(Root+"ledger-proof.csv")||File.Exists(Asset))throw new Exception("Preserve evidence and candidate");EditorSceneManager.OpenScene(Scene);var f=Find();var src=f.sharedMesh;
  if(AssetDatabase.GetAssetPath(src)!=Original||f.transform.localToWorldMatrix!=Matrix4x4.identity)throw new Exception("Unexpected source or transform");
  Equal(PlinthContinuityEditor.Load(Root+"soffit-source-Facade__Wood.bin"),PlinthContinuityEditor.Read(src));var next=PlinthContinuityEditor.Load(Root+"ledger-candidate.bin");
  using var input=MeshUtility.AcquireReadOnlyMeshData(src);var writable=Mesh.AllocateWritableMeshData(1);var a=input[0];var b=writable[0];b.SetVertexBufferParams(a.vertexCount,src.GetVertexAttributes());for(int k=0;k<src.vertexBufferCount;k++)b.GetVertexData<byte>(k).CopyFrom(a.GetVertexData<byte>(k));
  if(next.ix.Length!=1||src.subMeshCount!=1)throw new Exception("Submeshes");var ids=next.ix[0];b.SetIndexBufferParams(ids.Length,src.indexFormat);if(src.indexFormat==IndexFormat.UInt16)b.GetIndexData<ushort>().CopyFrom(ids.Select(i=>checked((ushort)i)).ToArray());else b.GetIndexData<int>().CopyFrom(ids);
  b.subMeshCount=1;b.SetSubMesh(0,new SubMeshDescriptor(0,ids.Length),MeshUpdateFlags.DontRecalculateBounds);var mesh=new Mesh{name="Frame single ledgers"};Mesh.ApplyAndDisposeWritableMeshData(writable,mesh);mesh.bounds=src.bounds;
  using(var check=MeshUtility.AcquireReadOnlyMeshData(mesh))for(int k=0;k<src.vertexBufferCount;k++)if(!a.GetVertexData<byte>(k).SequenceEqual(check[0].GetVertexData<byte>(k)))throw new Exception("Native vertex buffer changed");Equal(next,PlinthContinuityEditor.Read(mesh));mesh.UploadMeshData(true);AssetDatabase.CreateAsset(mesh,Asset);AssetDatabase.SaveAssets();
  File.WriteAllText(Root+"ledger-native.json",$"{{\"source\":\"{Original}\",\"candidate\":\"{Asset}\",\"vertices\":{src.vertexCount},\"before_triangles\":{src.GetIndexCount(0)/3},\"after_triangles\":{mesh.GetIndexCount(0)/3},\"index_format\":\"{src.indexFormat}\",\"native_vertex_buffers_byte_exact\":true,\"source_matches_cached_float32\":true,\"index_bytes_saved\":{(src.GetIndexCount(0)-mesh.GetIndexCount(0))*(src.indexFormat==IndexFormat.UInt16?2u:4u)},\"source_editor_object_bytes\":{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(src)},\"candidate_editor_object_bytes\":{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh)}}}");
  SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);deadline=EditorApplication.timeSinceStartup+420;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Ledger proof timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static IEnumerator Go(UXApp app){
  for(int k=0;k<20;k++)yield return null;app.enabled=false;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var f=Find();var original=f.sharedMesh;var candidate=AssetDatabase.LoadAssetAtPath<Mesh>(Asset);Equal(PlinthContinuityEditor.Load(Root+"ledger-candidate.bin"),PlinthContinuityEditor.Read(candidate));
  var camera=new GameObject("Ledger comparison").AddComponent<Camera>();camera.CopyFrom(app.view);camera.enabled=false;camera.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;camera.GetUniversalAdditionalCameraData().renderPostProcessing=app.view.GetUniversalAdditionalCameraData().renderPostProcessing;
  var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=camera.transform;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=camera;var upper=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(upper)upper.eye=camera.transform;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  int done=0;Action<ScriptableRenderContext,Camera> callback=(ctx,c)=>{if(c==camera)done++;};RenderPipelineManager.endCameraRendering+=callback;bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  var rows=new List<string>{"station,aspect,mode,x,y,z,fov,width,height,sha256,matches_baseline"};
  var poses=new List<(string id,Vector3 eye,Vector3 aim)>{("court",new(0,1.65f,-40),new(0,14,34))};foreach(int bay in new[]{-21,-14,14,21})poses.Add(("bay"+bay,new(bay,5.265f,19),new(bay,11.3f,22.2f)));
  try{foreach(var(id,eye,aim)in poses){camera.transform.position=eye;camera.transform.LookAt(aim);courses.Inspect(eye);
   foreach(bool portrait in new[]{false,true}){
    int w=portrait?540:960,h=portrait?960:540;camera.aspect=(float)w/h;camera.fieldOfView=portrait?58:55;var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var image=new Texture2D(w,h,TextureFormat.RGB24,false);camera.targetTexture=rt;camera.enabled=true;string baseline=null;
    try{foreach(string mode in new[]{"baseline","candidate","restored"}){f.sharedMesh=mode=="candidate"?candidate:original;int start=done;while(done-start<12)yield return null;while(stone.Busy)yield return null;
     Graphics.Blit(rt,resolved);var previous=RenderTexture.active;RenderTexture.active=resolved;image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();RenderTexture.active=previous;var pixels=image.GetRawTextureData<byte>().ToArray();using var sha=System.Security.Cryptography.SHA256.Create();string hash=BitConverter.ToString(sha.ComputeHash(pixels)).Replace("-","");if(mode=="baseline")baseline=hash;
     if(mode=="baseline"||(mode=="candidate"&&hash!=baseline))File.WriteAllBytes(Root+"Views/ledger-"+id+(portrait?"-P":"-L")+"-"+mode+".png",image.EncodeToPNG());
     rows.Add(FormattableString.Invariant($"{id},{(portrait?"P":"L")},{mode},{eye.x},{eye.y},{eye.z},{camera.fieldOfView},{w},{h},{hash},{hash==baseline}"));File.WriteAllLines(Root+"ledger-proof.csv",rows);if(mode=="restored"&&hash!=baseline)throw new Exception("Restore differs "+id);
    }}finally{camera.enabled=false;camera.targetTexture=null;UnityEngine.Object.Destroy(image);RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
   }
  }}finally{f.sharedMesh=original;RenderPipelineManager.endCameraRendering-=callback;UnityEngine.Object.Destroy(camera.gameObject);ShaderUtil.allowAsyncCompilation=async;}
  for(int k=0;k<8;k++)yield return null;
 }
 public static void Integrate(){
  if(File.Exists(Root+"ledger-integrated.txt"))throw new Exception("Already integrated");var rows=File.ReadAllLines(Root+"ledger-proof.csv");if(rows.Length!=31||rows.Skip(1).Any(r=>!r.EndsWith(",True")))throw new Exception("Need exact candidate/restored frames");
  EditorSceneManager.OpenScene(Scene);var f=Find();if(AssetDatabase.GetAssetPath(f.sharedMesh)!=Original)throw new Exception("Changed production source");var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Asset);Equal(PlinthContinuityEditor.Load(Root+"ledger-candidate.bin"),PlinthContinuityEditor.Read(mesh));f.sharedMesh=mesh;if(!EditorSceneManager.SaveScene(f.gameObject.scene))throw new Exception("Scene save");
  EditorSceneManager.OpenScene(Scene);f=Find();if(AssetDatabase.GetAssetPath(f.sharedMesh)!=Asset)throw new Exception("Reopen binding");Equal(PlinthContinuityEditor.Load(Root+"ledger-candidate.bin"),PlinthContinuityEditor.Read(f.sharedMesh));File.WriteAllText(Root+"ledger-integrated.txt","Reopened production scene and candidate mesh. No APK build. Full assembly NOT_VERIFIED.");EditorApplication.Exit(0);
 }
}
