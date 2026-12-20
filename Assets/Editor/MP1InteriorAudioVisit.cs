using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.MP1;
using VanTu.UX00R02B;
[InitializeOnLoad] public static partial class MP1InteriorAudio {
 const string Key="mp1.interior.audio.v65";static IEnumerator work;static int frame;static double end;
 static MP1InteriorAudio(){EditorApplication.update+=Tick;}
 public static void Before()=>Begin("before");
 public static void After()=>Begin("after");
 public static void Final()=>Begin("final");
 static void Begin(string phase){
  if(File.Exists(Root+"interior-v65-"+phase+"-complete.txt"))throw new Exception("Preserve completed evidence");
  var path=Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");if(string.IsNullOrEmpty(path)||File.Exists(path))throw new Exception("Fresh owned profile required");
  if(!CharacterProfile.TryCreate("Kiểm nội điện",CharacterProfile.Female,"short","linen",out var value))throw new Exception("Fixture");File.WriteAllText(path,JsonUtility.ToJson(value));
  EditorSceneManager.OpenScene(Scene);SessionState.SetString(Key,phase);EditorApplication.EnterPlaymode();
 }
 static void Tick(){if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(work==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;work=Visit(app);end=EditorApplication.timeSinceStartup+350;}
   if(EditorApplication.timeSinceStartup>end)throw new Exception("Deadline");if(!work.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}
  }catch(Exception e){Debug.LogException(e);SessionState.EraseString(Key);EditorApplication.Exit(8);}
 }
 static void Snap(Camera c,string name){const int w=1440,h=810;c.aspect=(float)w/h;c.fieldOfView=58;var rt=RenderTexture.GetTemporary(w,h,24);var old=RenderTexture.active;c.targetTexture=rt;
  try{var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Root+"Views/interior-v65-"+name+".png",im.EncodeToPNG());UnityEngine.Object.Destroy(im);}
  finally{RenderTexture.active=old;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);}
 }
 static IEnumerator Visit(UXApp a){
  for(int i=0;i<40;i++)yield return null;string phase=SessionState.GetString(Key,"");var j=UnityEngine.Object.FindAnyObjectByType<MP1Journey>();
  var audio=new List<string>();audio.Add($"focus={Application.isFocused} listenerPause={AudioListener.pause} volume={AudioListener.volume} soundSetting={j.State.sound} entry={a.EntryGate} settings={a.SettingsOpen} panel={j.PanelOpen} rate={AudioSettings.outputSampleRate}");
  foreach(var l in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include,FindObjectsSortMode.None))audio.Add($"listener={PathOf(l.transform)} enabled={l.enabled} active={l.gameObject.activeInHierarchy}");
  foreach(var s in a.GetComponentsInChildren<AudioSource>())audio.Add($"source={s.name} playing={s.isPlaying} clip={(s.clip?s.clip.name:"none")} load={(s.clip?s.clip.loadState.ToString():"none")} volume={s.volume} mute={s.mute} mixer={s.outputAudioMixerGroup} spatial={s.spatialBlend}");
  File.WriteAllLines(Root+"audio-v65-"+phase+"-runtime.txt",audio);
  var pipeline=QualitySettings.renderPipeline;a.enabled=false;QualitySettings.renderPipeline=pipeline;var c=a.view;c.enabled=false;
  foreach(var r in a.actor.GetComponentsInChildren<Renderer>())r.enabled=false;foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
  var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();if(courses)courses.enabled=false;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();if(stone)stone.eye=c.transform;
  ShaderUtil.allowAsyncCompilation=false;Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  foreach(var(id,eye,aim) in new(string,Vector3,Vector3)[]{
   ("entry",new(0,5.265f,25),new(0,6,48)),("inside",new(11,5.265f,36),new(0,6,48)),("rear-close",new(5.6f,5.265f,45.5f),new(0,6,49.3f)),("court",new(0,1.65f,64),new(0,7,49.7f)),("terrace",new(6.8f,5.265f,50.95f),new(0,6,49.7f))}){
   a.actor.enabled=false;a.actor.transform.position=eye-Vector3.up*1.65f;a.actor.enabled=true;c.transform.position=eye;c.transform.LookAt(aim);if(courses)courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone&&stone.Busy)yield return null;Snap(c,phase+"-"+id);
  }
  if(phase=="after"||phase=="final"){
   var walk=Access(a);while(walk.MoveNext())yield return walk.Current;
   j.SendMessage("OnApplicationFocus",true);for(int i=0;i<50;i++)yield return null;
   var wind=a.GetComponentsInChildren<AudioSource>().Single(s=>s.name=="Garden breeze");
   audio.Add($"controlled_focus_return windVolume={wind.volume} playing={wind.isPlaying}");if(!wind.isPlaying||wind.volume<=0)throw new Exception("Focus return wind");
   j.ToggleSound();for(int i=0;i<10;i++)yield return null;if(wind.volume!=0)throw new Exception("Sound off");audio.Add("Setting off silenced ambience");
   j.ToggleSound();for(int i=0;i<35;i++)yield return null;if(wind.volume<=0)throw new Exception("Sound on");audio.Add("Setting on restored ambience; not an audible Android result");
   File.WriteAllLines(Root+"audio-v65-after-runtime.txt",audio);
  }
  File.WriteAllText(Root+"interior-v65-"+phase+"-complete.txt","Fixed player-eye cameras, same daylight/materials, no scene save during capture.\n");
 }
 static IEnumerator Access(UXApp app){
  var actor=app.actor;var rows=new List<string>{"route,station,x,site_y,foot,distance_m"};float total=0;
  var paths=new[]{new[]{new Vector2(0,26),new Vector2(0,44),new Vector2(14,44),new Vector2(14,46.9f),new Vector2(2,46.9f),new Vector2(-14,46.9f),new Vector2(-14,33.5f),new Vector2(0,33.5f),new Vector2(0,26)},new[]{new Vector2(26.35f,19.9f),new Vector2(26.35f,50.96f),new Vector2(0,50.96f),new Vector2(-26.35f,50.96f),new Vector2(-26.35f,19.9f)}};
  for(int route=0;route<paths.Length;route++){
   var path=paths[route];actor.enabled=false;actor.transform.position=new(path[0].x,3.68f,path[0].y);actor.enabled=true;Physics.SyncTransforms();var motor=new LocalMotor(actor){Speed=3.2f};for(int i=0;i<30;i++)motor.Tick(1f/60);
   for(int station=1;station<path.Length;station++){
    bool reached=false;for(int k=0;k<4000;k++){var p=actor.transform.position;var d=path[station]-new Vector2(p.x,p.z);if(d.magnitude<.09f){reached=true;break;}motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var q=actor.transform.position;total+=new Vector2(q.x-p.x,q.z-p.z).magnitude;if(q.y<3.5f||q.y>3.85f)throw new Exception("Affected route floor "+q);if(k%30==0)yield return null;}
    if(!reached)throw new Exception($"Affected route blocked {route}/{station} {actor.transform.position}");var at=actor.transform.position;rows.Add(FormattableString.Invariant($"{route},{station},{at.x:F4},{at.z+148:F4},{at.y:F4},{total:F4}"));motor.HardStop();
   }
  }
  File.WriteAllLines(Root+"interior-v65-access.csv",rows);
  var contacts=new List<string>();Physics.SyncTransforms();
  foreach(float x in new[]{-1.5f,0f,1.5f})foreach(float y in new[]{4f,6f,8.5f})foreach(int side in new[]{-1,1}){
   var origin=new Vector3(x,y,side<0?49f:50.2f);var direction=side<0?Vector3.forward:Vector3.back;
   if(!Physics.Raycast(origin,direction,out var hit,1.5f,1<<10,QueryTriggerInteraction.Ignore))throw new Exception("Rear infill hole "+origin);
   bool wall=hit.transform.IsChildOf(GameObject.Find("MP1 | rear sanctuary wall").transform)||hit.collider.name=="R33 | solid rear";
   if(!wall||hit.point.z<49.18f||hit.point.z>49.89f)throw new Exception("Unexpected rear contact "+hit.collider.name);
   contacts.Add(FormattableString.Invariant($"{x},{y},{side},{hit.collider.name},{hit.point.z:F4}"));
  }
  // The moved study must no longer obstruct its old footprint.
  if(Physics.CheckBox(new Vector3(0,5.5f,38),new Vector3(.8f,.7f,.2f),Quaternion.identity,1<<10,QueryTriggerInteraction.Ignore))throw new Exception("Old study ghost contact");
  File.WriteAllLines(Root+"interior-v65-contacts.csv",contacts);
 }
}
