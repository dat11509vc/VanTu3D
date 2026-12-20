using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
public static partial class MP1LoadReview {
 public static void TileRuntimeRun(){if(File.Exists(Root+"runtime-tile-shadow-frames.csv"))throw new Exception("Preserve native proof");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key+".tiles",true);SessionState.SetBool(Key+".tileruntime",true);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 public static void TileCasterRun(){if(File.Exists(Root+"current-tile-shadow-frames.csv"))throw new Exception("Preserve shadow measurements");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key+".tiles",true);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 public static void TileSurfaceRun(){if(File.Exists(Root+"current-tile-surface-frames.csv"))throw new Exception("Preserve surface measurements");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key+".tiles",true);SessionState.SetBool(Key+".tileabove",true);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 public static void TileIntegrate(){
  if(File.Exists(Root+"tile-shadow-integrated.csv"))throw new Exception("Already integrated");
  foreach(var spec in new[]{("current-tile-shadow-images.csv",37),("current-tile-surface-images.csv",19)}){var rows=File.ReadAllLines(Root+spec.Item1);if(rows.Length!=spec.Item2||rows.Skip(1).Where(r=>r.Contains(",restored,")).Any(r=>!r.EndsWith(",True")))throw new Exception("Incomplete restoration evidence");}
  EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();if(!vis||vis.patches.Length!=10)throw new Exception("Ten patches required");
  var bases=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"}.Contains(r.name)&&r.enabled).ToArray();
  if(bases.Length!=3||bases.Any(r=>r.shadowCastingMode==ShadowCastingMode.Off)||vis.patches.Any(r=>r.shadowCastingMode!=ShadowCastingMode.On))throw new Exception("Unexpected caster state");
  var rowsOut=new List<string>{"renderer,global_id,old_mode,new_mode,mesh"};
  foreach(var r in vis.patches){rowsOut.Add($"{Q(r.name)},{GlobalObjectId.GetGlobalObjectIdSlow(r)},On,Off,{Q(AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh))}");r.shadowCastingMode=ShadowCastingMode.Off;EditorUtility.SetDirty(r);}
  EditorSceneManager.MarkSceneDirty(vis.gameObject.scene);if(!EditorSceneManager.SaveScene(vis.gameObject.scene))throw new Exception("Save failed");
  EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();if(!vis||vis.patches.Length!=10||vis.patches.Any(r=>r.shadowCastingMode!=ShadowCastingMode.Off))throw new Exception("Reopen failed");
  File.WriteAllLines(Root+"tile-shadow-integrated.csv",rowsOut);EditorApplication.Exit(0);
 }
 static IEnumerator TileCasterGo(UXApp app){
  bool native=SessionState.GetBool(Key+".tileruntime",false);bool above=SessionState.GetBool(Key+".tileabove",false);string prefix=native?"runtime-tile-shadow-":above?"current-tile-surface-":"current-tile-shadow-";
  for(int k=0;k<30;k++)yield return null;FreezeReviewInput(app);var c=app.view;foreach(var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))if(cam!=c)cam.enabled=false;foreach(var ren in app.actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  var frames=new List<string>{"station,aspect,mode,sample,draw_calls,setpass,triangles"};var shots=new List<string>{"station,aspect,mode,sha256,baseline_exact"};var inventory=new List<string>{"station,renderer,mesh,triangles,enabled,original_cast_mode,role"};
  int done=0;Action<ScriptableRenderContext,Camera> callback=(ctx,cam)=>{if(cam==c)done++;};RenderPipelineManager.endCameraRendering+=callback;
  var poses=new List<(string id,Vector3 eye,Vector3 aim)>(new(string,Vector3,Vector3)[]{("gate",new(0,1.65f,-130),new(0,13,34)),("court",new(0,1.65f,-40),new(0,14,34)),("southwest",new(-42,1.65f,-2),new(-8,11,34)),("corner",new(-27,5.265f,13.2f),new(-26,14,15.5f)),("porch",new(-24,5.265f,20.5f),new(1,9.7f,21.5f)),("north",new(0,1.65f,65),new(0,10,34))});
  if(above||native){if(above)poses.Clear();var tiles=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>().patches;foreach(string tier in new[]{"LOWER","MIDDLE","UPPER"}){var tile=tiles.Where(t=>t.name.StartsWith(tier)).OrderByDescending(t=>t.bounds.size.sqrMagnitude).First();var b=tile.bounds;poses.Add((tier.ToLower(),new Vector3(b.center.x-3,b.max.y+3,b.center.z-4),b.center));}}
  File.WriteAllLines(Root+prefix+"poses.csv",new[]{"station,eye_x,eye_y,eye_z,aim_x,aim_y,aim_z"}.Concat(poses.Select(p=>FormattableString.Invariant($"{p.id},{p.eye.x},{p.eye.y},{p.eye.z},{p.aim.x},{p.aim.y},{p.aim.z}"))));
  try{foreach(var(id,eye,aim)in poses){
   app.actor.enabled=false;app.actor.transform.position=eye-new Vector3(0,1.65f,0);app.actor.enabled=true;c.transform.position=eye;c.transform.LookAt(aim);
   foreach(bool portrait in new[]{false,true}){
    int w=portrait?540:960,h=portrait?960:540;c.aspect=(float)w/h;c.fieldOfView=portrait?58:55;var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var image=new Texture2D(w,h,TextureFormat.RGB24,false);c.targetTexture=rt;c.enabled=true;
    int start=done;while(done-start<180)yield return null;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();while(stone&&stone.Busy)yield return null;
    var targets=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>().patches;var old=targets.Select(t=>t.shadowCastingMode).ToArray();var bases=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"}.Contains(r.name)&&r.enabled).ToArray();
    if(bases.Length!=3||bases.Any(r=>r.shadowCastingMode==ShadowCastingMode.Off)||targets.Length!=10)throw new Exception("Required roof skin blockers / ten relief targets");
    if(!portrait)foreach(var pair in targets.Select((t,k)=>(t,role:"relief")).Concat(bases.Select(t=>(t,role:"retained S2 skin")))){var mesh=pair.t.GetComponent<MeshFilter>().sharedMesh;inventory.Add($"{id},{Q(pair.t.name)},{Q(AssetDatabase.GetAssetPath(mesh))},{mesh.GetIndexCount(0)/3},{pair.t.enabled},{pair.t.shadowCastingMode},{pair.role}");}File.WriteAllLines(Root+prefix+"targets.csv",inventory);
    if(native){if(old.Any(x=>x!=ShadowCastingMode.Off))throw new Exception("Expected v61 ten patch casters Off");var rp=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;if(rp!=GraphicsSettings.currentRenderPipeline||rp.name!="MP1 shadow range")throw new Exception("Native pipeline lost");string path=Root+prefix+"pipeline.csv";if(!File.Exists(path))File.WriteAllText(path,"station,aspect,pipeline,range,split,cascades,resolution\n");File.AppendAllText(path,FormattableString.Invariant($"{id},{(portrait?"P":"L")},{rp.name},{rp.shadowDistance},{rp.cascade2Split},{rp.shadowCascadeCount},{rp.mainLightShadowmapResolution}\n"));}
    string baseline=null;
    try{foreach(string mode in (native?new[]{"baseline","relief-casters-on","restored"}:new[]{"baseline","skin-caster","restored"})){
     for(int k=0;k<targets.Length;k++)targets[k].shadowCastingMode=mode=="relief-casters-on"?ShadowCastingMode.On:mode=="skin-caster"?ShadowCastingMode.Off:old[k];
     start=done;while(done-start<12)yield return null;for(int sample=0;sample<20;sample++){int last=done;while(done==last)yield return null;frames.Add($"{id},{(portrait?"P":"L")},{mode},{sample},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles}");}File.WriteAllLines(Root+prefix+"frames.csv",frames);
     Graphics.Blit(rt,resolved);var previous=RenderTexture.active;RenderTexture.active=resolved;image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();RenderTexture.active=previous;using var sha=System.Security.Cryptography.SHA256.Create();string hash=BitConverter.ToString(sha.ComputeHash(image.GetRawTextureData<byte>().ToArray())).Replace("-","");if(mode=="baseline")baseline=hash;
     if(mode=="baseline"||(mode!="restored"&&hash!=baseline))File.WriteAllBytes(Root+prefix+id+(portrait?"-P":"-L")+"-"+mode+".png",image.EncodeToPNG());shots.Add($"{id},{(portrait?"P":"L")},{mode},{hash},{hash==baseline}");File.WriteAllLines(Root+prefix+"images.csv",shots);if(mode=="restored"&&hash!=baseline)throw new Exception("Shadow restore differs "+id);
    }}finally{for(int k=0;k<targets.Length;k++)targets[k].shadowCastingMode=old[k];c.enabled=false;c.targetTexture=null;UnityEngine.Object.Destroy(image);RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
   }
  }}finally{RenderPipelineManager.endCameraRendering-=callback;ShaderUtil.allowAsyncCompilation=async;}
  for(int k=0;k<8;k++)yield return null;
 }
}
