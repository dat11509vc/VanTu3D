using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.MP1;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class MP1JourneyValidation {
 const string Key="mp1.journey.validation",Root=MP1JourneyProduction.Root;
 static IEnumerator task;static double deadline;static int frame;static readonly List<string> checks=new();
 static MP1JourneyValidation(){EditorApplication.update+=Tick;}
 static string JourneyPath=>Environment.GetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH");
 public static void Run()=>Begin(false);
 public static void Resume()=>Begin(true);
 public static void Audio()=>Begin(true,true);
 static void Begin(bool resume,bool audio=false){
  string profile=Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");
  if(string.IsNullOrEmpty(profile)||File.Exists(profile)||string.IsNullOrEmpty(JourneyPath)||File.Exists(JourneyPath)!=resume)throw new Exception("Isolated fixture precondition");
  CharacterProfile.TryCreate("Nguyễn An",CharacterProfile.Female,"tied","linen",out var p);File.WriteAllText(profile,JsonUtility.ToJson(p));
  EditorSceneManager.OpenScene(MP1JourneyProduction.Main);SessionState.SetString(Key,audio?"audio":resume?"resume":"play");EditorApplication.EnterPlaymode();
 }
 static void Check(bool condition,string text){checks.Add((condition?"PASS ":"FAIL ")+text);File.WriteAllLines(Root+"journey-"+SessionState.GetString(Key,"")+"-checks.txt",checks);if(!condition)throw new Exception(text);}
 static void Tick(){if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var j=UnityEngine.Object.FindAnyObjectByType<MP1Journey>();if(!app||!app.Ready||!j||!j.Initialized||app.EntryGate)return;task=Go(app,j,SessionState.GetString(Key,"")!="play");deadline=EditorApplication.timeSinceStartup+360;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Journey validation timeout");if(!task.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}
  }catch(Exception e){Debug.LogException(e);SessionState.EraseString(Key);EditorApplication.Exit(8);}
 }
 static IEnumerator Photo(UXApp app,string name,bool portrait){
  int w=portrait?720:1280,h=portrait?1280:720;var c=app.view;var rt=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;c.targetTexture=rt;
  app.OverrideViewport(w,h,new Rect(0,0,w,h));app.GetComponent<MP1Journey>().Rebuild();
  for(int i=0;i<20;i++)yield return null;Canvas.ForceUpdateCanvases();
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;
  var image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();File.WriteAllBytes(Root+"Views/journey-"+name+(portrait?"-P":"-L")+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);RenderTexture.active=prior;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
 static IEnumerator Go(UXApp app,MP1Journey j,bool resume){
  app.TestMode=true;
  // Isolate settings too: no test locale, input preference or audio decision touches the user's files.
  app.ReloadSettingsFrom(Path.Combine(Path.GetDirectoryName(JourneyPath),"journey-settings.json"));
  app.ChangeLocale("vi");app.ChangeRotation(RotationMode.Auto);
  for(int i=0;i<30;i++)yield return null;
  if(resume){
   Check(j.State.visited.Length==6,"Six discoveries restored after fresh Unity startup");Check(!j.State.sound&&!j.State.guide,"Sound and guidance preferences restored");
   if(SessionState.GetString(Key,"")=="audio"){
    var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
    var voice=(AudioSource)typeof(MP1Journey).GetField("bellVoice",flags).GetValue(j);
    var visitor=(AudioSource)typeof(MP1Journey).GetField("oneShot",flags).GetValue(j);
    var next=typeof(MP1Journey).GetField("nextBell",flags);
    var sound=typeof(MP1Journey).GetMethod("Sound",flags);
    j.SendMessage("OnApplicationFocus",true);
    j.ToggleSound();app.InteractionCount++;sound.Invoke(j,null);float deadline=(float)next.GetValue(j);
    Check(deadline>Time.unscaledTime+4,"First bell establishes cooldown");
    for(int i=0;i<20;i++){app.InteractionCount++;sound.Invoke(j,null);}
    Check((float)next.GetValue(j)==deadline,"Twenty repeated taps do not restart bell during cooldown");
    visitor.pitch=.93f;Check(voice!=visitor&&voice.pitch==1&&!voice.loop,"Bell has independent fixed pitch and one non-looping voice");
    j.ToggleSound();Check(!voice.isPlaying&&!visitor.isPlaying,"Sound off stops both voices");
    j.SendMessage("OnApplicationFocus",false);Check(!voice.isPlaying&&!visitor.isPlaying,"Focus loss leaves both voices stopped");
    j.ToggleGuide();app.actor.enabled=false;app.actor.transform.position=JourneyPlaces.All[0].position;app.actor.enabled=true;Physics.SyncTransforms();
    var current=Photo(app,"gate-current",true);while(current.MoveNext())yield return current.Current;j.ToggleGuide();yield break;
   }
   j.OpenJournal();var snap=Photo(app,"restored-journal",true);while(snap.MoveNext())yield return snap.Current;j.Close();Check(!app.ExplorationOpen&&app.Hud.Root.gameObject.activeSelf,"Closing restored journal returns existing HUD");yield break;
  }
  Check(j.State.visited.Length==0,"Fresh journey starts with no discoveries");
  var fields=new List<string>{"point,x,z,foot_y,distance_walked"};float length=0;
  IEnumerator Walk(float x,float siteY){bool arrived=false;
   for(int i=0;i<4000;i++){
    var p=app.actor.transform.position;var delta=new Vector2(x-p.x,siteY-148-p.z);if(delta.magnitude<.09f){app.Motor.HardStop();arrived=true;break;}
    app.Motor.SetIntent(delta.normalized,0);app.Motor.Tick(1f/60);var move=app.actor.transform.position-p;length+=new Vector2(move.x,move.z).magnitude;if(i%24==0)yield return null;
   }Check(arrived,"Motor reaches "+x+" / "+siteY);
  }
  var leg=Walk(0,11.5f);while(leg.MoveNext())yield return leg.Current;
  for(int i=0;i<3;i++)yield return null;j.RefreshNearest();Check(j.Nearest==0,"Gate discovery available on the walking route");
  var hud=Photo(app,"gate-discover",true);while(hud.MoveNext())yield return hud.Current;
  var hit=j.HitRects.Last().center;app.Router.Begin(700,hit);Check(app.Router.Role(700)==PointerRole.UI,"New discovery hit region is consumed as UI, not joystick");app.Router.End(700,hit);
  j.OpenNearby();Check(app.ExplorationOpen&&!app.Hud.Root.gameObject.activeSelf,"Discovery card locks world input and hides existing controls");
  Vector3 fixedAt=app.actor.transform.position;for(int i=0;i<10;i++)yield return null;Check(Vector3.Distance(fixedAt,app.actor.transform.position)<.001f,"No player drift while reading");
  var card=Photo(app,"gate-card",true);while(card.MoveNext())yield return card.Current;
  Check(j.Record()&&j.State.visited.SequenceEqual(new[]{"gate"}),"Gate explicitly recorded");j.Record();Check(j.State.visited.Length==1,"Repeated record does not duplicate progress");j.Close();
  foreach(var p in new[]{new Vector2(-30,11.5f),new Vector2(-30,28.7f),new Vector2(-53.95f,28.7f),new Vector2(-54.18f,26.42f)}){leg=Walk(p.x,p.y);while(leg.MoveNext())yield return leg.Current;}
  yield return null;j.OpenNearby();Check(j.Nearest==1&&j.Record(),"Welcome porch reached and recorded through current slope route");j.Close();
  foreach(var p in new[]{new Vector2(-54.05f,30),new Vector2(-65.5f,30.15f),new Vector2(-65.5f,40),new Vector2(-40,40),new Vector2(-40,80)}){leg=Walk(p.x,p.y);while(leg.MoveNext())yield return leg.Current;}
  yield return null;j.OpenNearby();Check(j.Nearest==2&&j.Record(),"Lotus bank reached and recorded through existing path and steps");j.Close();
  fields.Add(FormattableString.Invariant($"gate-welcome-lotus,{app.actor.transform.position.x},{app.actor.transform.position.z},{app.actor.transform.position.y},{length:F4}"));
  // Remaining points are local interaction checks, not a claim of walking the entire ensemble again.
  for(int index=3;index<6;index++){
   var p=JourneyPlaces.All[index].position;app.actor.enabled=false;app.actor.transform.position=p+Vector3.up*.1f;app.actor.enabled=true;Physics.SyncTransforms();var motor=new LocalMotor(app.actor);for(int i=0;i<40;i++)motor.Tick(1f/60);yield return null;
   j.OpenNearby();Check(j.Nearest==index&&j.Record(),"Local interaction at "+JourneyPlaces.All[index].id);j.Close();fields.Add(FormattableString.Invariant($"{JourneyPlaces.All[index].id},{app.actor.transform.position.x},{app.actor.transform.position.z},{app.actor.transform.position.y},teleport-local-check"));
  }
  File.WriteAllLines(Root+"journey-walk.csv",fields);
  Check(j.State.visited.Length==6,"All six discoveries complete");
  j.OpenJournal();
  foreach(string language in new[]{"vi","en","zh-Hans"})foreach(bool portrait in new[]{false,true}){
   app.ChangeLocale(language);j.Rebuild();var snap=Photo(app,"journal-"+language,portrait);while(snap.MoveNext())yield return snap.Current;
   foreach(var button in j.Buttons.Values){var r=button.GetComponent<RectTransform>();var corners=new Vector3[4];r.GetWorldCorners(corners);var points=corners.Select(p=>RectTransformUtility.WorldToScreenPoint(app.view,p)).ToArray();Check(points.All(p=>p.x>=-.5&&p.y>=-.5&&p.x<=app.Width+.5&&p.y<=app.Height+.5),"Button inside viewport "+language+" "+portrait+" "+button.name);}
  }
  app.ChangeLocale("vi");j.ToggleSound();j.ToggleGuide();Check(!j.State.sound&&!j.State.guide,"Sound and guidance can be disabled independently");j.Close();
  Check(!app.ExplorationOpen&&app.Hud.Root.gameObject.activeSelf,"Existing HUD returns after journal");
  app.OpenSettings();yield return null;Check(!j.HitTest(Vector2.zero),"Journey UI hidden behind existing settings");app.CloseSettings();yield return null;
  var loaded=new JourneyStore(JourneyPath).Load();Check(loaded.visited.Length==6&&!loaded.sound&&!loaded.guide,"Progress and options read back from disk");
  string future=JourneyPath+".future";File.WriteAllText(future,"{\"version\":99}");string before=File.ReadAllText(future);var store=new JourneyStore(future);store.Load();Check(!store.Save(new JourneyState())&&File.ReadAllText(future)==before,"Future journal schema preserved without overwrite");
  foreach(var clip in new[]{j.wind,j.water,j.bird,j.step,j.discovery,j.bellSound})Check(clip&&clip.samples>0&&clip.channels==1,"Original audio clip imported "+clip.name);
  File.WriteAllText(Root+"journey-play-complete.txt","New discovery flow, modal input, three locales/two aspects, partial real route, local remaining points and independent persistence checked. No full-ensemble or Android claim.\n");
 }
}
