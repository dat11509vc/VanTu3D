using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEngine.SceneManagement;using UnityEngine.Profiling;using Unity.Profiling;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad]public static partial class MP1LoadReview {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/MP1Review/Reports/",Key="mp1.current-load";static IEnumerator task;static int frame;static double deadline;
 static MP1LoadReview(){EditorApplication.update+=Tick;}
 public static void Run(){if(File.Exists(Root+"current-load-frames.csv"))throw new Exception("Preserve existing measurements");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=SessionState.GetBool(Key+".porchcascade",false)?PorchCascadeGo(app):SessionState.GetBool(Key+".tilematerial",false)?TileMaterialGo(app):SessionState.GetBool(Key+".seam",false)?RoofSeamGo(app):SessionState.GetBool(Key+".tiles",false)?TileCasterGo(app):SessionState.GetBool(Key+".shadow",false)?ShadowGo(app):Go(app);deadline=EditorApplication.timeSinceStartup+600;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Load review timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static void FreezeReviewInput(UXApp app){
  var active=QualitySettings.renderPipeline;
  if(!active||active!=GraphicsSettings.currentRenderPipeline||AssetDatabase.Contains(active))throw new Exception("Expected transient runtime pipeline before freezing UXApp");
  app.enabled=false;QualitySettings.renderPipeline=active;
  if(GraphicsSettings.currentRenderPipeline!=active)throw new Exception("Review pipeline ownership lost");
 }
 static string Q(string s)=>"\""+s.Replace("\"","\"\"")+"\"";
 static string Scenes()=>string.Join("|",Enumerable.Range(0,SceneManager.sceneCount).Select(i=>SceneManager.GetSceneAt(i)).Where(s=>s.isLoaded).Select(s=>s.name).OrderBy(n=>n));
 static IEnumerator Go(UXApp app){
  for(int k=0;k<30;k++)yield return null;FreezeReviewInput(app);var c=app.view;foreach(var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))if(cam!=c)cam.enabled=false;foreach(var ren in app.actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  string[] names={"Draw Calls Count","SetPass Calls Count","Triangles Count","Vertices Count"};var counters=names.Select(n=>ProfilerRecorder.StartNew(ProfilerCategory.Render,n,1)).ToArray();
  var rows=new List<string>{"station,aspect,sample,render_callbacks,draw_calls,setpass,triangles,vertices,unity_draw_calls,unity_setpass,unity_triangles,allocated_editor_bytes,reserved_editor_bytes,loaded_scenes"};var positions=new List<string>{"station,aspect,x,y,z,aim_x,aim_y,aim_z,fov,width,height,scene_signature_start,scene_signature_end"};var inventory=new List<string>{"station,aspect,renderer,scene,enabled,is_visible,intersects_frustum,mesh,mesh_id,vertices,triangles,native_editor_bytes,materials"};
  File.WriteAllText(Root+"current-load-environment.txt",$"Unity={Application.unityVersion}\nGPU={SystemInfo.graphicsDeviceName}\nGraphicsAPI={SystemInfo.graphicsDeviceType}\nEditor={Application.isEditor}\nOS={SystemInfo.operatingSystem}\nRender counter validity={string.Join("|",counters.Select((r,i)=>names[i]+":"+r.Valid))}\nScope=Editor headless, fixed poses and active streaming. Not Android, not FPS, no CPU/GPU timing claim.\nOnly production camera enabled; actor visuals hidden, HUD remains visible and is included. Scene includes source-only ledger cleanup after APK v60.\n");
  int done=0;Action<ScriptableRenderContext,Camera> callback=(ctx,cam)=>{if(cam==c)done++;};RenderPipelineManager.endCameraRendering+=callback;
  try{foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("gate",new(0,1.65f,-130),new(0,13,34)),("court",new(0,1.65f,-40),new(0,14,34)),("southwest",new(-42,1.65f,-2),new(-8,11,34)),("porch",new(-24,5.265f,20.5f),new(1,9.7f,21.5f)),("north",new(0,1.65f,65),new(0,10,34)),("pond",new(-50,1.65f,-70),new(0,15,34))}){
   app.actor.enabled=false;app.actor.transform.position=eye-new Vector3(0,1.65f,0);app.actor.enabled=true;c.transform.position=eye;c.transform.LookAt(aim);
   foreach(bool portrait in new[]{false,true}){
    int w=portrait?540:960,h=portrait?960:540;c.aspect=(float)w/h;c.fieldOfView=portrait?58:55;
    var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);c.targetTexture=rt;c.enabled=true;
    try{
     int start=done;while(done-start<180)yield return null;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();while(stone&&stone.Busy)yield return null;
     string startScene=Scenes();int mark=done;
     for(int n=0;n<30;n++){int prev=done;while(done==prev)yield return null;rows.Add(FormattableString.Invariant($"{id},{(portrait?"P":"L")},{n},{done-mark},{string.Join(",",counters.Select(v=>v.Valid?v.LastValue:-1))},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles},{Profiler.GetTotalAllocatedMemoryLong()},{Profiler.GetTotalReservedMemoryLong()},{Scenes()}"));}
     File.WriteAllLines(Root+"current-load-frames.csv",rows);positions.Add(FormattableString.Invariant($"{id},{(portrait?"P":"L")},{eye.x},{eye.y},{eye.z},{aim.x},{aim.y},{aim.z},{c.fieldOfView},{w},{h},{startScene},{Scenes()}"));File.WriteAllLines(Root+"current-load-poses.csv",positions);
     var planes=GeometryUtility.CalculateFrustumPlanes(c);
     foreach(var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      var ren=mf.GetComponent<MeshRenderer>();var mesh=mf.sharedMesh;if(!ren||!mesh||!mf.gameObject.scene.IsValid()||!mf.gameObject.scene.isLoaded)continue;long count=0;for(int s=0;s<mesh.subMeshCount;s++)count+=mesh.GetIndexCount(s)/3;
      inventory.Add($"{id},{(portrait?"P":"L")},{Q(ren.name)},{Q(mf.gameObject.scene.name)},{ren.enabled&&ren.gameObject.activeInHierarchy},{ren.isVisible},{GeometryUtility.TestPlanesAABB(planes,ren.bounds)},{Q(AssetDatabase.GetAssetPath(mesh))},{mesh.GetEntityId()},{mesh.vertexCount},{count},{Profiler.GetRuntimeMemorySizeLong(mesh)},{Q(string.Join("|",ren.sharedMaterials.Select(m=>m?AssetDatabase.GetAssetPath(m):"null")))}");
     }File.WriteAllLines(Root+"current-load-meshes.csv",inventory);
     if(!portrait){var image=new Texture2D(w,h,TextureFormat.RGB24,false);Graphics.Blit(rt,resolved);var prior=RenderTexture.active;RenderTexture.active=resolved;image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();RenderTexture.active=prior;File.WriteAllBytes(Root+"current-load-"+id+"-L.png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);}
    }finally{c.enabled=false;c.targetTexture=null;RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
   }
  }}finally{foreach(var recorder in counters)recorder.Dispose();RenderPipelineManager.endCameraRendering-=callback;ShaderUtil.allowAsyncCompilation=async;}
  File.WriteAllText(Root+"current-load-complete.txt","Completed 12 fixed-pose/aspect sets. Editor-only counters, not frame timing or Android proof.");for(int k=0;k<8;k++)yield return null;
 }
}
