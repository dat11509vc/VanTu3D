using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using Unity.Collections;using VanTu.UX00R02B;
[InitializeOnLoad]public static class ExteriorCircuit {
 const string Key="exterior.circuit";static string Root=>SessionState.GetBool(Key+".current",false)?"D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current":"E:/VanTuEvidence/ExteriorCircuit";static IEnumerator task;static int frame;static double end;
 static ExteriorCircuit(){EditorApplication.update+=Tick;}
 public static void CurrentShadowMatched(){ShadowReview.MatchedRun();}
 public static void CurrentShadowCalibrated(){ShadowReview.CalibratedRun();}
 public static void CurrentShadow(){ShadowReview.Run();}
 public static void Run(){if(new DriveInfo("E").AvailableFreeSpace<256L*1024*1024)throw new Exception("Storage preflight: less than 256 MiB");Directory.CreateDirectory(Root+"/Views");EditorSceneManager.OpenScene("Assets/FrameFinishStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 public static void Current(){
  long freeC=new DriveInfo("C").AvailableFreeSpace,freeE=new DriveInfo("E").AvailableFreeSpace; if(freeC<6L*1024*1024*1024||freeE<2L*1024*1024*1024)throw new Exception($"Full scene reserve: C={freeC} E={freeE}; need C>=6442450944 E>=2147483648");
  SessionState.SetBool(Key+".current",true);bool probe=SessionState.GetBool(Key+".probe",false);if(File.Exists(Root+(SessionState.GetBool(Key+".rearIntegrated",false)?"/rear-loaded.csv":SessionState.GetBool(Key+".rearPair",false)?"/rear-pair-comparison.csv":SessionState.GetBool(Key+".rearMobile",false)?"/rear-mobile-compile.csv":SessionState.GetBool(Key+".rearCoherent",false)?"/walk-coherent-complete.txt":SessionState.GetBool(Key+".rearWalk",false)?"/walk-complete.txt":SessionState.GetBool(Key+".rearInterior",false)?"/interior-frame-rays.csv":SessionState.GetBool(Key+".rearSync",false)?"/rear-shader-synchronous.txt":SessionState.GetBool(Key+".rearAudit",false)?"/rear-shader-runtime.txt":SessionState.GetBool(Key+".rear",false)?"/rear-comparison.csv":SessionState.GetBool(Key+".hall",false)?"/hall-shading.csv":probe?"/north-frame-rays.csv":"/eyes.csv")))throw new Exception("Preserve prior current evidence");
  Directory.CreateDirectory(Root+"/Views");
  EditorBuildSettings.scenes=NorthPorchDelivery.Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
  EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 public static void CurrentRearIntegrated(){SessionState.SetBool(Key+".rearIntegrated",true);Current();}
 public static void CurrentRearPair(){SessionState.SetBool(Key+".rearPair",true);SessionState.SetBool(Key+".rear",true);Current();}
 public static void CurrentRearMobile(){SessionState.SetBool(Key+".rearMobile",true);SessionState.SetBool(Key+".rearSync",true);SessionState.SetBool(Key+".rearAudit",true);Current();}
 public static void CurrentRearCoherent(){SessionState.SetBool(Key+".rearCoherent",true);SessionState.SetBool(Key+".rearWalk",true);Current();}
 public static void CurrentRearWalk(){SessionState.SetBool(Key+".rearWalk",true);Current();}
 public static void CurrentRearInterior(){SessionState.SetBool(Key+".rearInterior",true);Current();}
 public static void CurrentRearSync(){SessionState.SetBool(Key+".rearSync",true);SessionState.SetBool(Key+".rearAudit",true);Current();}
 public static void CurrentRearRuntime(){SessionState.SetBool(Key+".rearAudit",true);Current();}
 public static void CurrentRearAudit(){RearHighCapture.Audit();}
 public static void CurrentRearProof(){SessionState.SetBool(Key+".rear",true);Current();}
 public static void CurrentHallProbe(){SessionState.SetBool(Key+".hall",true);SessionState.SetBool(Key+".probe",true);SessionState.SetBool(Key+".north",true);Current();}
 public static void CurrentNorthProbe(){SessionState.SetBool(Key+".probe",true);SessionState.SetBool(Key+".north",true);Current();}
 public static void Probe(){SessionState.SetBool(Key+".probe",true);Run();}
 public static void ProbeNorth(){SessionState.SetBool(Key+".north",true);Probe();}
 static bool Hit(Ray r,Vector3 a,Vector3 b,Vector3 c,out float t){t=0;var ab=b-a;var ac=c-a;var p=Vector3.Cross(r.direction,ac);float det=Vector3.Dot(ab,p);if(Mathf.Abs(det)<1e-9f)return false;var q=r.origin-a;float u=Vector3.Dot(q,p)/det;if(u<0||u>1)return false;var v=Vector3.Cross(q,ab);float w=Vector3.Dot(r.direction,v)/det;if(w<0||w+u>1)return false;t=Vector3.Dot(ac,v)/det;return t>0;}
 static void Rays(Camera cam,bool north,(int,int)[] custom=null,string evidence=null){
  var pixels=north?new[]{(180,260),(360,260),(62,260),(476,260),(270,190),(270,300)}:new[]{(270,145),(270,152),(180,180),(360,182),(140,115),(400,115)};if(north&&SessionState.GetBool(Key+".current",false))pixels=new[]{(270,194),(90,194),(450,194),(270,299),(80,299),(120,450),(420,450)};if(custom!=null)pixels=custom;var rays=pixels.Select(p=>cam.ViewportPointToRay(new Vector3((p.Item1+.5f)/540,1-(p.Item2+.5f)/960,0))).ToArray();var best=Enumerable.Repeat(float.PositiveInfinity,rays.Length).ToArray();var lines=new string[rays.Length];var owners=new MeshRenderer[rays.Length];
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
   var f=r.GetComponent<MeshFilter>();if(!r.enabled||!f||!f.sharedMesh||!rays.Any(ray=>r.bounds.IntersectRay(ray)))continue;var m=f.sharedMesh;using var data=MeshUtility.AcquireReadOnlyMeshData(m);var d=data[0];using var v=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);d.GetVertices(v);var matrix=r.localToWorldMatrix;
   for(int s=0;s<m.subMeshCount;s++){using var ix=new NativeArray<int>(d.GetSubMesh(s).indexCount,Allocator.Temp);d.GetIndices(ix,s,true);for(int t=0;t<ix.Length;t+=3){var a=matrix.MultiplyPoint3x4(v[ix[t]]);var b=matrix.MultiplyPoint3x4(v[ix[t+1]]);var c=matrix.MultiplyPoint3x4(v[ix[t+2]]);for(int k=0;k<rays.Length;k++){if(!Hit(rays[k],a,b,c,out float distance)||distance>=best[k])continue;best[k]=distance;owners[k]=r;var pos=rays[k].GetPoint(distance);var material=r.sharedMaterials[Math.Min(s,r.sharedMaterials.Length-1)];lines[k]=FormattableString.Invariant($"{pixels[k].Item1},{pixels[k].Item2},{r.name},{s},{t/3},{pos.x},{pos.y},{pos.z},{AssetDatabase.GetAssetPath(m)},{AssetDatabase.GetAssetPath(material)},{material.shader.name}");}}}
  }
  var station=evidence??(north?"north":"east");File.WriteAllLines(Root+"/"+station+"-frame-rays.csv",new[]{"px,py,renderer,submesh,triangle,x,y,z,mesh,material,shader"}.Concat(lines));
  var mask=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mask.SetColor("_BaseColor",Color.magenta);foreach(var r in owners.Where(o=>o).Distinct())r.sharedMaterials=r.sharedMaterials.Select(m=>mask).ToArray();Snap(cam,station+"-id",true);
 }
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(new DriveInfo("E").AvailableFreeSpace<128L*1024*1024)throw new Exception("Storage stop below 128 MiB");if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+(SessionState.GetBool(Key+".rearWalk",false)?600:SessionState.GetBool(Key+".rear",false)?300:180);}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static Vector3 S(float x,float y,float h)=>new(x,h,y-148);
 static void CaptureBindings(Camera cam,string name,bool portrait){
  if(!SessionState.GetBool(Key+".current",false))return;
  var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();
  string path=Root+"/capture-bindings.csv";
  if(!File.Exists(path))File.WriteAllText(path,"frame,stone_detailed,stone_busy,stone_distance,renderer,material,base_texture,width,height,normal_texture,normal_width,normal_height\n");
  var names=new[]{"R28 A | dressed stone","Facade__Redwood","Facade__Wood","RoofLow__Wood","RoofMid__Wood","RoofTop__Wood"};
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.enabled&&names.Contains(r.name))){
   foreach(var m in r.sharedMaterials){
    var b=m.HasProperty("_BaseMap")?m.GetTexture("_BaseMap"):null;var n=m.HasProperty("_BumpMap")?m.GetTexture("_BumpMap"):null;
    File.AppendAllText(path,FormattableString.Invariant($"{name}{(portrait?"-P":"-L")},{(stone&&stone.Detailed)},{(stone&&stone.Busy)},{(stone?stone.Distance(cam.transform.position):-1)},{r.name},{AssetDatabase.GetAssetPath(m)},{AssetDatabase.GetAssetPath(b)},{(b?b.width:0)},{(b?b.height:0)},{AssetDatabase.GetAssetPath(n)},{(n?n.width:0)},{(n?n.height:0)}\n"));
   }
  }
 }
 static string Snap(Camera cam,string name,bool p,bool save=true){CaptureBindings(cam,name,p);int w=p?540:960,h=p?960:540;cam.aspect=(float)w/h;cam.fieldOfView=p?58:55;var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();string hash;using(var digest=System.Security.Cryptography.SHA256.Create())hash=BitConverter.ToString(digest.ComputeHash(im.GetRawTextureData<byte>().ToArray())).Replace("-","");if(save)File.WriteAllBytes(Root+"/Views/"+name+(p?"-P":"-L")+".png",im.EncodeToPNG());UnityEngine.Object.Destroy(im);RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);return hash;}
 static IEnumerator RearProof(Camera cam,StoneFinishStream stone,CourseVisibility courses,bool pair=false){
  var target=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Single(r=>r.enabled&&r.name=="Hall__Wood");
  var original=target.sharedMaterial;
  cam.transform.position=S(0,218,1.65f);cam.transform.LookAt(S(0,182,12));courses.Inspect(cam.transform.position);
  for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
  if(!pair){var build=RearHighCapture.Build(cam);while(build.MoveNext())yield return build.Current;}
  var candidate=AssetDatabase.LoadAssetAtPath<Material>("Assets/FrameCircuitStudy/Rear high timber.mat");
  if(!candidate||ShaderUtil.ShaderHasError(candidate.shader))throw new Exception("Rear candidate unavailable");
  var column=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Single(r=>r.enabled&&r.name=="Hall__Redwood");var oldColumn=column.sharedMaterial;var newColumn=pair?RearHighCapture.PrepareColumn():null;string prefix=pair?"rear-pair":"rear";
  bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  var rows=new List<string>{"station,state,material,eye_x,eye_y,eye_z,target_x,target_y,target_z,sha_L,sha_P"};
  var stations=new[]{("north",S(0,218,1.65f),S(0,182,12)),("northeast",S(39,208,1.65f),S(0,182,12)),("court",S(0,108,1.65f),S(0,182,14)),("interior",S(0,173,5.265f),S(0,190,10))};
  if(pair)stations=stations.Concat(new[]{("porch",S(-14,199.15f,5.285f),S(-17,198.1f,11.6f))}).ToArray();
  try{
   foreach(var (id,eye,aim) in stations){
    cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);
    for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
    foreach(string state in new[]{"baseline","candidate","restored"}){
     target.sharedMaterial=state=="candidate"?candidate:original;
     if(pair)column.sharedMaterial=state=="candidate"?newColumn:oldColumn;
     string hashL=Snap(cam,prefix+"-"+id+"-"+state,false,!pair||state!="restored"),hashP=Snap(cam,prefix+"-"+id+"-"+state,true,!pair||state!="restored");
     rows.Add(FormattableString.Invariant($"{id},{state},{AssetDatabase.GetAssetPath(target.sharedMaterial)},{eye.x},{eye.y},{eye.z},{aim.x},{aim.y},{aim.z},{hashL},{hashP}"));
    }
   }
   File.WriteAllLines(Root+"/"+prefix+"-comparison.csv",rows);
  }finally{target.sharedMaterial=original;column.sharedMaterial=oldColumn;ShaderUtil.allowAsyncCompilation=async;}
 }
 static IEnumerator RearLoaded(Camera cam,StoneFinishStream stone,CourseVisibility courses){
  var renderers=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
  foreach(var pair in new[]{("Hall__Wood","Rear high timber"),("Hall__Redwood","Rear high redwood")}){
   var r=renderers.Single(x=>x.enabled&&x.name==pair.Item1);if(AssetDatabase.GetAssetPath(r.sharedMaterial)!="Assets/FrameCircuitStudy/"+pair.Item2+".mat")throw new Exception("Saved binding "+pair.Item1);
  }
  var expected=File.ReadAllLines(Root+"/rear-pair-comparison.csv").Skip(1).Select(x=>x.Split(',')).Where(x=>x[1]=="candidate").ToDictionary(x=>x[0]);
  var rows=new List<string>{"station,orientation,expected,actual,match"};bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  try{
   foreach(var(id,eye,aim)in new[]{("north",S(0,218,1.65f),S(0,182,12)),("northeast",S(39,208,1.65f),S(0,182,12)),("court",S(0,108,1.65f),S(0,182,14)),("interior",S(0,173,5.265f),S(0,190,10)),("porch",S(-14,199.15f,5.285f),S(-17,198.1f,11.6f))}){
    cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
    foreach(bool p in new[]{false,true}){string hash=Snap(cam,"rear-loaded-"+id,p,false),want=expected[id][p?10:9];rows.Add($"{id},{(p?"P":"L")},{want},{hash},{want==hash}");File.WriteAllLines(Root+"/rear-loaded.csv",rows);if(want!=hash)throw new Exception("Saved candidate render mismatch "+id+" "+p);}
   }
  }finally{ShaderUtil.allowAsyncCompilation=async;}
 }
 static void HallShade(Camera cam){
  var target=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Single(r=>r.enabled&&r.name=="Hall__Wood");
  var old=target.sharedMaterial;var shader=Shader.Find("VanTu/Diagnostic/Current hall timber");
  if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Diagnostic shader");
  var copy=new Material(old);copy.shader=shader;bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  string[] flags={"_VT_CoreDropFallback","_VT_CoreDisableSpecular","_VT_CoreDisableDiffuse"};var prior=flags.Select(Shader.GetGlobalFloat).ToArray();
  var rows=new List<string>{"mode,material,shader,normal_scale,drop_fallback,drop_local_reflection,direct_spec_off"};
  void Mode(string tag,bool clone,float normal,float drop,bool direct){
   target.sharedMaterial=clone?copy:old;copy.CopyPropertiesFromMaterial(old);copy.shader=shader;copy.SetFloat("_BumpScale",normal);
   if(direct)copy.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
   Shader.SetGlobalFloat(flags[0],drop);Shader.SetGlobalFloat(flags[1],drop);Shader.SetGlobalFloat(flags[2],0);
   Snap(cam,"hall-"+tag,true);
   rows.Add(FormattableString.Invariant($"{tag},{AssetDatabase.GetAssetPath(old)},{target.sharedMaterial.shader.name},{normal},{drop},{drop},{direct}"));
  }
  try{
   float normal=old.GetFloat("_BumpScale");Mode("baseline",false,normal,0,false);Mode("control",true,normal,0,false);
   Mode("no-environment",true,normal,1,false);Mode("no-normal",true,0,0,false);Mode("no-direct-spec",true,normal,0,true);
   Mode("restored",false,normal,0,false);File.WriteAllLines(Root+"/hall-shading.csv",rows);
  }finally{target.sharedMaterial=old;for(int i=0;i<flags.Length;i++)Shader.SetGlobalFloat(flags[i],prior[i]);ShaderUtil.allowAsyncCompilation=async;UnityEngine.Object.Destroy(copy);}
 }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Exterior circuit survey").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=cam.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  if(SessionState.GetBool(Key+".rearIntegrated",false)){var loaded=RearLoaded(cam,stone,courses);while(loaded.MoveNext())yield return loaded.Current;yield break;}
  if(SessionState.GetBool(Key+".rearWalk",false)){var walk=RearHighWalk.Run(app,SessionState.GetBool(Key+".rearCoherent",false));while(walk.MoveNext())yield return walk.Current;yield break;}
  if(SessionState.GetBool(Key+".rearInterior",false)){cam.transform.position=S(0,173,5.265f);cam.transform.LookAt(S(0,190,10));courses.Inspect(cam.transform.position);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;Snap(cam,"interior-probe",true);Rays(cam,false,new[]{(379,468),(160,468),(380,487),(159,487),(266,458),(273,417)},"interior");yield break;}
  if(SessionState.GetBool(Key+".rearAudit",false)){
   bool sync=SessionState.GetBool(Key+".rearSync",false);
   if(sync){
    var target=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Single(r=>r.enabled&&r.name=="Hall__Wood");var old=target.sharedMaterial;
    var rt=RenderTexture.GetTemporary(64,64,24);bool async=ShaderUtil.allowAsyncCompilation;
    try{ShaderUtil.allowAsyncCompilation=false;target.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/FrameCircuitStudy/Rear high timber.mat");cam.transform.position=S(0,218,1.65f);cam.transform.LookAt(S(0,182,12));cam.targetTexture=rt;
     var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,request);RenderPipeline.SubmitRenderRequest(cam,request);
     if(SessionState.GetBool(Key+".rearMobile",false))RearHighCapture.CompileMobile();else RearHighCapture.Audit(true,true);
    }finally{target.sharedMaterial=old;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);ShaderUtil.allowAsyncCompilation=async;}
   }else RearHighCapture.Audit(true);
   yield break;
  }
  if(SessionState.GetBool(Key+".rear",false)){var rear=RearProof(cam,stone,courses,SessionState.GetBool(Key+".rearPair",false));while(rear.MoveNext())yield return rear.Current;yield break;}
  if(SessionState.GetBool(Key+".hall",false)){cam.transform.position=S(0,218,1.65f);cam.transform.LookAt(S(0,182,12));courses.Inspect(cam.transform.position);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;HallShade(cam);yield break;}
  if(SessionState.GetBool(Key+".probe",false)){bool north=SessionState.GetBool(Key+".north",false);cam.transform.position=north?S(0,218,1.65f):S(42,182,1.65f);cam.transform.LookAt(S(0,182,12));courses.Inspect(cam.transform.position);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;Snap(cam,north?"north-probe":"east-probe",true);Rays(cam,north);SessionState.EraseBool(Key+".probe");SessionState.EraseBool(Key+".north");yield break;}
  var eyes=new List<string>{"station,site_x,site_y,height,target_x,target_site_y,target_height"};
  var stations=new[]{("southwest",S(-42,146,1.65f),S(-8,182,11)),("east",S(42,182,1.65f),S(0,182,12)),("northeast",S(39,208,1.65f),S(0,182,12)),("north",S(0,218,1.65f),S(0,182,12)),("west",S(-43,183,1.65f),S(0,182,12)),("rear-porch",S(-12,199,5.265f),S(0,190,9))};
  if(SessionState.GetBool(Key+".current",false))stations=new[]{("court",S(0,108,1.65f),S(0,182,14)),("southwest",S(-42,146,1.65f),S(-8,182,11)),("porch",S(0,164.8f,5.265f),S(0,171,9)),("door",S(0,168.3f,5.265f),S(0,190,7.5f)),("east",S(42,182,1.65f),S(0,182,12)),("north",S(0,218,1.65f),S(0,182,12))};
  foreach(var(id,eye,aim)in stations){
   cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;Snap(cam,id,false);Snap(cam,id,true);eyes.Add(FormattableString.Invariant($"{id},{eye.x},{eye.z+148},{eye.y},{aim.x},{aim.z+148},{aim.y}"));
  }
  File.WriteAllLines(Root+"/eyes.csv",eyes);
  var rows=new List<string>{"renderer,material,shader,mesh,center_x,center_height,center_z,size_x,size_y,size_z"};
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.enabled&&r.GetComponent<MeshFilter>())){
   var f=r.GetComponent<MeshFilter>();if(!f.sharedMesh)continue;var b=r.bounds;if(b.min.y>32||b.max.y<3||b.min.x>35||b.max.x< -35||b.min.z>60||b.max.z<10)continue;
   foreach(var m in r.sharedMaterials)if(m)rows.Add(FormattableString.Invariant($"{r.name},{AssetDatabase.GetAssetPath(m)},{m.shader.name},{AssetDatabase.GetAssetPath(f.sharedMesh)},{b.center.x},{b.center.y},{b.center.z},{b.size.x},{b.size.y},{b.size.z}"));
  }File.WriteAllLines(Root+"/bindings.csv",rows);
 }
}
