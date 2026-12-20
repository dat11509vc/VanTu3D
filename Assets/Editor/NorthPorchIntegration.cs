using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;using System.Security.Cryptography;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad] public static class NorthPorchIntegration {
 const string Root="E:/VanTuEvidence/NorthPorchCamera/integration",ScenePath="Assets/NorthPorchStudy/MP1Visit.unity",Key="vantu.nt1.integration";
 static IEnumerator task;static int frame=-1;static double deadline;static MeshFilter[] filters;static int sampledTicks;
 static readonly string[] Names={"TileNearLOWER__Burnt","TileNearMIDDLE__Burnt","TileNearUPPER__Burnt"};
 static readonly string[] Details={"Assets/EastDaylight/D2Craft.unity","Assets/LotusMiddleStudy/LotusDetail.unity","Assets/NorthHall/NT1Close.unity","Assets/GalleryCompletion/W1Frame.unity"};
 static NorthPorchIntegration(){EditorApplication.update+=Tick;}
 public static void Run(){
  Check(File.ReadAllBytes("ProjectSettings/EditorBuildSettings.asset").SequenceEqual(File.ReadAllBytes(Root+"/../EditorBuildSettings-before.asset")),"Build settings preflight");
  EditorBuildSettings.scenes=new[]{ScenePath}.Concat(Details).Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
  File.WriteAllLines(Root+"/temporary-build-scenes.txt",EditorBuildSettings.scenes.Select(s=>s.path));
  Directory.CreateDirectory(Root+"/Views");var scene=EditorSceneManager.OpenScene(ScenePath);
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var nt1=GameObject.Find("MP1 | NT1 north hall and approaches");Physics.SyncTransforms();
  Check(!app.view.GetComponent<NorthPorchCameraClearance>(),"Do not repeat installation");
  var old=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));
  var fix=app.view.gameObject.AddComponent<NorthPorchCameraClearance>();fix.app=app;
  fix.volumes=nt1.GetComponentsInChildren<Collider>(true).Where(c=>c is BoxCollider||c is CapsuleCollider).Select(c=>c.bounds).ToArray();
  fix.roofs=nt1.GetComponentsInChildren<MeshCollider>(true).Where(c=>c.name=="Rear__Boards"||c.name=="Rear__Ceramic").ToArray();Check(fix.volumes.Length==14&&fix.roofs.Length==2,"Fixed scope");
  Check(old.All(kv=>kv.Key&&EditorJsonUtility.ToJson(kv.Key)==kv.Value),"Existing component changed during integration");EditorSceneManager.SaveScene(scene);
  File.WriteAllText(Root+"/scene-install.txt",$"One NorthPorchCameraClearance added in existing candidate. {old.Count} pre-existing components unchanged before save; 14 bounds and 2 existing mesh collider references.");
  SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
 }
 static void Check(bool b,string message){if(!b)throw new Exception(message);}
 static void Disabled(){if(filters==null)return;foreach(var f in filters){Check(f&&!f.sharedMesh,"Candidate mesh reference restored unexpectedly "+f.name);Check(!f.GetComponent<MeshRenderer>().enabled&&!f.GetComponent<LODGroup>().enabled,"Legacy rendering reactivated "+f.name);}sampledTicks++;}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{
  if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);deadline=EditorApplication.timeSinceStartup+900;}
  Check(EditorApplication.timeSinceStartup<deadline,"Proof timeout");Disabled();if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}
 }catch(Exception ex){Debug.LogException(ex);File.WriteAllText(Root+"/failure.txt",ex.ToString());SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<25;i++)yield return null;
  filters=Names.Select(n=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(f=>f.name==n)).ToArray();Disabled();
  var found=Resources.FindObjectsOfTypeAll<Mesh>().Where(m=>Names.Contains(m.name)).Select(m=>m.name).ToArray();File.WriteAllLines(Root+"/resident-before-reference-control.txt",found);
  // Loading old meshes is deliberate for paired render controls; no memory-saving claim from this run.
  var originals=Names.Select(n=>AssetDatabase.LoadAssetAtPath<Mesh>("Assets/R31/"+n+".asset")).ToArray();Check(originals.All(m=>m),"Control meshes");
  var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;string prefs=JsonUtility.ToJson(app.Prefs);
  var actor=app.actor;var motor=app.Motor;var cam=app.view;var clearance=cam.GetComponent<SiteCameraClearance>();var rests=cam.GetComponents<RestPavilionCamera>();var local=cam.GetComponent<NorthPorchCameraClearance>();Check(local&&local.volumes.Length==14&&local.roofs.Length==2,"Saved local camera references");
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();
  var east=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();var west=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();var north=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();
  Check(course&&course.patches.Length==10&&stone&&east&&west&&north&&pond,"Required production owners");
  Check(!course.patches.Any(r=>filters.Any(f=>f.gameObject==r.gameObject)),"Active patches must be distinct");
  var rows=new List<string>{"station,orientation,state,sha256,camera_unchanged,actor_unchanged,ray_signature"};var route=new List<string>{"station,x,site_y,foot,walk_m,east,west,north,pond,active_patches"};var transitions=new List<string>{"tick,x,site_y,patch_bits"};
  float distance=0;bool portrait=false;string prior="";int motorTicks=0;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  void Follow(){app.Follow.Tick(1f/60,portrait,app.Observe,motor.Velocity);clearance.Resolve(1f/60);if(local.enabled)local.Resolve(1f/60);foreach(var r in rests)r.Resolve(1f/60);course.Inspect(cam.transform.position);}
  void State(){Disabled();string bits=string.Join("",course.patches.Select(r=>r.enabled?"1":"0"));if(bits!=prior){transitions.Add(FormattableString.Invariant($"{motorTicks},{actor.transform.position.x},{actor.transform.position.z+148},{bits}"));prior=bits;}}
  string Rays(){var parts=new List<string>();foreach(var uv in new[]{new Vector2(.5f,.5f),new Vector2(.2f,.3f),new Vector2(.8f,.3f)}){var hit=Physics.RaycastAll(cam.ViewportPointToRay(new Vector3(uv.x,uv.y,0)),200,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance);parts.Add(string.Join(";",hit.Select(h=>h.collider.GetEntityId()+":"+h.distance.ToString("R",System.Globalization.CultureInfo.InvariantCulture))));}return string.Join("|",parts);}
  string Snap(string station,string state,bool save){
   var cp=cam.transform.position;var cr=cam.transform.rotation;var ap=actor.transform.position;string rays=Rays();int w=portrait?540:960,h=portrait?960:540;
   var rt=RenderTexture.GetTemporary(w,h,24);var old=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;
   var image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();string hash;using(var d=SHA256.Create())hash=BitConverter.ToString(d.ComputeHash(image.GetRawTextureData<byte>().ToArray())).Replace("-","");
   bool c=cp==cam.transform.position&&cr==cam.transform.rotation,a=ap==actor.transform.position;Check(c&&a&&Rays()==rays&&actor.enabled,"Render/collider state changed");
   rows.Add($"{station},{(portrait?"P":"L")},{state},{hash},{c},{a},{rays}");if(save)File.WriteAllBytes(Root+"/Views/"+station+"-"+state+(portrait?"-P":"-L")+".png",image.EncodeToPNG());
   UnityEngine.Object.Destroy(image);cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);return hash;
  }
  IEnumerator Capture(string station){
   foreach(bool port in new[]{false,true}){
    portrait=port;app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));if(!app.Observe)app.Hud.Buttons["observe"].onClick.Invoke();
    app.Follow=new FollowCamera(cam,actor.transform);var aim=new Vector3(0,station=="court"?14.1f:11,30);if(station=="door")aim=new Vector3(0,6.34f,24.6f);
    var direction=aim-(actor.transform.position+Vector3.up*1.65f);app.Follow.Yaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;app.Follow.Pitch=-Mathf.Atan2(direction.y,new Vector2(direction.x,direction.z).magnitude)*Mathf.Rad2Deg;
    for(int j=0;j<150;j++){Follow();if(j%3==0)yield return null;}for(int j=0;j<30||stone.Busy;j++)yield return null;
    State();var p=cam.transform.position;var q=cam.transform.rotation;string rays=Rays();string candidate=Snap(station,"candidate",true);
    if(station!="NT1"){
     local.enabled=false;for(int j=0;j<150;j++)Follow();string without=Snap(station,"without-nt1",false);Check(candidate==without,"Local camera changed far view "+station);
     local.enabled=true;for(int j=0;j<150;j++)Follow();Check(candidate==Snap(station,"local-restored",false),"Local far camera restore mismatch");
    }

    try{for(int i=0;i<3;i++)filters[i].sharedMesh=originals[i];string baseline=Snap(station,"v53-refs",true);Check(candidate==baseline&&rays==Rays(),"Visible/collider delta "+station);}
    finally{foreach(var f in filters)f.sharedMesh=null;}
    string restored=Snap(station,"restored",false);Check(candidate==restored&&p==cam.transform.position&&q==cam.transform.rotation,"Restore mismatch");File.WriteAllLines(Root+"/renders.csv",rows);
   }
   if(app.Observe)app.Hud.Buttons["observe"].onClick.Invoke();
  }
  IEnumerator Move(string label,float x,float y){int n=0;while(n++<7000){var p=actor.transform.position;var d=new Vector2(x-p.x,y-p.z-148);if(d.magnitude<.065f)break;motor.SetIntent(d.normalized*Mathf.Min(1,d.magnitude*7),0);motor.Tick(1f/60);motorTicks++;distance+=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(actor.transform.position.x,actor.transform.position.z));app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg,2);app.Follow.Pitch=7;Follow();State();if(n%12==0)yield return null;}Check(n<7000,"Route blocked "+label+" at "+actor.transform.position);motor.HardStop();for(int j=0;j<12;j++)yield return null;var a=actor.transform.position;route.Add(FormattableString.Invariant($"{label},{a.x},{a.z+148},{a.y},{distance},{east.Bound},{west.Bound},{north.Bound},{pond.Bound},{course.patches.Count(r=>r.enabled)}"));File.WriteAllLines(Root+"/route.csv",route);}
  IEnumerator Wait(Func<bool> ready,string label){double until=EditorApplication.timeSinceStartup+40;while(!ready()&&EditorApplication.timeSinceStartup<until)yield return null;Check(ready(),label);}
  var goals=new List<(string,float,float)>{("court",0,108),("west-entry",-23,125),("west-roof-1",-23,136),("west-roof-2",-23,147),("west-roof-3",-23,158),("axis",0,143),("step-top",0,163),("porch",-2.1f,164.8f),("door",-.9f,168.3f),("return-top",0,163),("return-yard",0,143),("W1-approach",-40,110),("W1-south",-48,99),("W1-threshold",-48,110),("W1-entry",-48,130.5f),("W1-north",-48,157.9f)};
  for(int i=0;i<=24;i++){float t=i/24f,s=t*t*t*(10+t*(-15+6*t));goals.Add(("WJ1-"+i,-48+8*s,158+18*t));}
  goals.Add(("north-turn",-40,190));
  for(int i=1;i<=16;i++){float t=i/16f,u=1-t;goals.Add(("NT1-west-"+i,-(40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t),190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t));}
  goals.AddRange(new[]{("north-apron",0f,221.8f),("NT1",0f,225.4f),("north-return",0f,221.8f),("east-branch",15f,213f)});
  for(int i=1;i<=16;i++){float t=1-i/16f,u=1-t;goals.Add(("NT1-east-"+i,40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t,190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t));}
  goals.AddRange(new[]{("D2",40f,142f),("yard-east",0f,142f),("pond-turn",-40f,110f),("pond",-40f,80f),("south-west",-40f,40f),("south-axis",0f,40f),("G1-return",0f,4f)});
  foreach(var(label,x,y) in goals){var move=Move(label,x,y);while(move.MoveNext())yield return move.Current;
   Func<bool> ready=null;string detail=null;if(label=="W1-entry"){ready=()=>west.Bound;detail=Details[3];}if(label=="NT1"){ready=()=>north.Bound;detail=Details[2];}if(label=="D2"){ready=()=>east.Bound;detail=Details[0];}if(label=="pond"){ready=()=>pond.Bound;detail=Details[1];}
   if(ready!=null){var wait=Wait(ready,"Load "+label);while(wait.MoveNext())yield return wait.Current;Check(SceneManager.GetSceneByPath(detail).isLoaded,"Wrong additive path "+detail);File.AppendAllText(Root+"/stream-paths.txt",label+"="+detail+"\n");}
   if(new[]{"court","west-roof-1","west-roof-3","porch","door","NT1","D2","pond"}.Contains(label)){var cap=Capture(label);while(cap.MoveNext())yield return cap.Current;}
  }
  var released=Wait(()=>!east.Bound&&!west.Bound&&!north.Bound&&!pond.Bound&&Details.All(p=>!SceneManager.GetSceneByPath(p).isLoaded),"All additive details released at G1");while(released.MoveNext())yield return released.Current;
  Check(east.loads>0&&east.releases>0&&west.Loads>0&&west.Drops>0&&north.Loads>0&&north.Drops>0&&pond.loads>0&&pond.releases>0,"Load/drop counters");Check(prefs==JsonUtility.ToJson(app.Prefs),"Prefs changed");Disabled();File.WriteAllLines(Root+"/transitions.csv",transitions);
  File.WriteAllText(Root+"/complete.txt",FormattableString.Invariant($"Candidate route {distance:F4} m; motor ticks {motorTicks}; disabled-state checks {sampledTicks}; captures {rows.Count-1}; four actual v53 additive paths loaded and unloaded. No teleport; native motor, camera and clearance. API-driven Editor proof, not hardware touch or Android memory/performance test. Control meshes deliberately loaded for same-frame reference comparison.\n"));
 }
}
