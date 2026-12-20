using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad]public static partial class ColumnReview {
 const string Key="exterior.column.proof";static IEnumerator task;static int frame;static double deadline;
 static ColumnReview(){EditorApplication.update+=Tick;}
 static bool Loaded=>SessionState.GetBool(Key+".loaded",false);
 static bool Motion=>SessionState.GetBool(Key+".motion",false);
 static string Prefix=>Motion?"column-walk":Loaded?"column-loaded":"column-proof";
 public static void Proof(){if(File.Exists(Root+Prefix+".csv"))throw new Exception("Preserve evidence");EditorSceneManager.OpenScene(ScenePath);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 public static void LoadedProof(){SessionState.SetBool(Key+".loaded",true);Proof();}
 public static void MotionProof(){SessionState.SetBool(Key+".motion",true);Proof();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);deadline=EditorApplication.timeSinceStartup+360;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Column timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static Mesh Candidate(string key,Mesh original){
  var d=PlinthContinuityEditor.Load(Root+"column-normal-candidate-"+key+".bin");var source=PlinthContinuityEditor.Load(Root+"column-source-"+key+".bin");var actual=PlinthContinuityEditor.Read(original);Equal(Loaded||Motion?d:source,actual);
  return Build(d,original,"Column normal proof "+key);
 }
 static Mesh Build(PlinthContinuityEditor.Data d,Mesh original,string name){
  var m=new Mesh{name=name,indexFormat=original.indexFormat};m.vertices=d.v;m.normals=d.n;m.tangents=d.t;m.uv=d.uv;m.subMeshCount=d.ix.Length;for(int s=0;s<d.ix.Length;s++)m.SetTriangles(d.ix[s],s);m.bounds=original.bounds;m.UploadMeshData(true);Equal(d,PlinthContinuityEditor.Read(m));return m;
 }
 static void Equal(PlinthContinuityEditor.Data a,PlinthContinuityEditor.Data b){if(a.v.Length!=b.v.Length||a.ix.Length!=b.ix.Length)throw new Exception("Length");for(int k=0;k<a.v.Length;k++)if(!Bits(a,k).SequenceEqual(Bits(b,k)))throw new Exception("Attribute "+k);for(int s=0;s<a.ix.Length;s++)if(!a.ix[s].SequenceEqual(b.ix[s]))throw new Exception("Index");}
 static string Shot(Camera c,string id,bool p,bool save){
  int w=p?540:960,h=p?960:540;c.aspect=(float)w/h;c.fieldOfView=p?58:55;var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var previous=RenderTexture.active;Texture2D img=null;c.targetTexture=rt;
  try{var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);Graphics.Blit(rt,resolved);RenderTexture.active=resolved;img=new Texture2D(w,h,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,w,h),0,0);img.Apply();var bytes=img.GetRawTextureData<byte>().ToArray();if(bytes.Count(v=>v>5)<w*h/10)throw new Exception("Black capture");if(save)File.WriteAllBytes(Root+"Views/column-"+id+(p?"-P":"-L")+".png",img.EncodeToPNG());using var sha=System.Security.Cryptography.SHA256.Create();return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");}finally{c.targetTexture=null;RenderTexture.active=previous;if(img)UnityEngine.Object.Destroy(img);RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
 }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;if(Motion){var walk=Walk(app);while(walk.MoveNext())yield return walk.Current;yield break;}foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var c=new GameObject("Column review camera").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;var cd=c.GetUniversalAdditionalCameraData();var sd=app.view.GetUniversalAdditionalCameraData();cd.antialiasing=sd.antialiasing;cd.renderPostProcessing=sd.renderPostProcessing;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=c.transform;Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var fs=new[]{Find("Facade__Redwood"),Find("Hall__Redwood")};var old=fs.Select(f=>f.sharedMesh).ToArray();var mesh=new[]{Candidate("facade",old[0]),Candidate("hall",old[1])};var rows=new List<string>{"station,aspect,mode,x,y,z,msaa,sha256"};bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  File.WriteAllText(Root+Prefix+"-readback.json","{\"source_or_loaded_candidate_float32_exact\":true,\"scope\":\"Unity mesh readback only; no topology/assembly certification.\"}");
  try{foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("court",new(0,1.65f,-40),new(0,14,34)),("southwest",new(-42,1.65f,-2),new(-8,11,34)),("porch",new(-24,5.265f,20.5f),new(1,9.7f,21.5f)),("post",new(-21,5.265f,16.2f),new(-24.5f,8,18.2f)),("rear",new(26.5f,5.265f,47),new(23,9.3f,33))}){
   c.transform.position=eye;c.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
   foreach(bool p in new[]{false,true}){string baseline=null;foreach(string mode in new[]{"baseline","candidate","restored"}){for(int k=0;k<fs.Length;k++)fs[k].sharedMesh=mode=="candidate"?mesh[k]:old[k];string hash=Shot(c,(Loaded?"loaded-":"")+id+"-"+mode,p,Loaded?mode=="baseline":mode!="restored");if(mode=="baseline")baseline=hash;if((mode=="restored"||Loaded)&&hash!=baseline)throw new Exception("Restore or loaded rebuild differs "+id);rows.Add(FormattableString.Invariant($"{id},{(p?"P":"L")},{mode},{eye.x},{eye.y},{eye.z},{((UniversalRenderPipelineAsset)live).msaaSampleCount},{hash}"));File.WriteAllLines(Root+Prefix+".csv",rows);}}
  }}finally{for(int k=0;k<fs.Length;k++)fs[k].sharedMesh=old[k];foreach(var m in mesh)UnityEngine.Object.Destroy(m);UnityEngine.Object.Destroy(c.gameObject);ShaderUtil.allowAsyncCompilation=async;}
 }
}
