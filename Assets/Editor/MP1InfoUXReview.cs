using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.MP1;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class MP1InfoUXReview {
 const string Key="mp1.info.ux",Root=MP1JourneyProduction.Root;
 static IEnumerator task;static double deadline;static int frame;static readonly List<string> checks=new();
 static string PathJ=>Environment.GetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH");
 static MP1InfoUXReview(){EditorApplication.update+=Tick;}
 public static void Before()=>Begin("before");
 public static void After()=>Begin("after");
 public static void Controls()=>Begin("controls");
 static void Begin(string stage){
  string profile=Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");
  if(string.IsNullOrEmpty(profile)||File.Exists(profile)||string.IsNullOrEmpty(PathJ)||File.Exists(PathJ))throw new Exception("Fixture collision");
  CharacterProfile.TryCreate("Nguyễn An",CharacterProfile.Female,"tied","linen",out var p);File.WriteAllText(profile,JsonUtility.ToJson(p));
  File.WriteAllText(PathJ,JsonUtility.ToJson(new JourneyState{visited=new[]{"welcome","lotus"},target="hall",sound=true,guide=true}));
  EditorSceneManager.OpenScene(MP1JourneyProduction.Main);SessionState.SetString(Key,stage);EditorApplication.EnterPlaymode();
 }
 static void Check(bool value,string message){checks.Add((value?"PASS ":"FAIL ")+message);File.WriteAllLines(Root+"journey-ux-"+SessionState.GetString(Key,"")+"-checks.txt",checks);if(!value)throw new Exception(message);}
 static void Tick(){if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var j=UnityEngine.Object.FindAnyObjectByType<MP1Journey>();if(!app||!app.Ready||!j||!j.Initialized||app.EntryGate)return;task=Go(app,j,SessionState.GetString(Key,"")=="before");deadline=EditorApplication.timeSinceStartup+360;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Review timeout");if(!task.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}
  }catch(Exception e){Debug.LogException(e);SessionState.EraseString(Key);EditorApplication.Exit(8);}
 }
 static void Position(UXApp app,int index){app.actor.enabled=false;app.actor.transform.position=JourneyPlaces.All[index].position;app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();}
 static void Click(Button b){var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};ExecuteEvents.Execute(b.gameObject,data,ExecuteEvents.pointerClickHandler);}
 static Rect Bounds(RectTransform rt){var root=rt.GetComponentInParent<Canvas>().GetComponent<RectTransform>();var corners=new Vector3[4];rt.GetWorldCorners(corners);var lo=(Vector2)root.InverseTransformPoint(corners[0])-root.rect.min;var hi=(Vector2)root.InverseTransformPoint(corners[2])-root.rect.min;return Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);}
 static bool Inside(Rect outer,Rect inner)=>inner.xMin>=outer.xMin-.5f&&inner.yMin>=outer.yMin-.5f&&inner.xMax<=outer.xMax+.5f&&inner.yMax<=outer.yMax+.5f;
 static IEnumerator Photo(UXApp app,string label,bool portrait,bool inset=false){
  int w=portrait?720:1280,h=portrait?1280:720;var c=app.view;var rt=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;c.targetTexture=rt;
  app.OverrideViewport(w,h,inset?new Rect(40,48,w-80,h-110):new Rect(0,0,w,h));app.GetComponent<MP1Journey>().Rebuild();
  for(int i=0;i<20;i++)yield return null;Canvas.ForceUpdateCanvases();
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;
  var image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();File.WriteAllBytes(Root+"Views/info-"+label+(portrait?"-P":"-L")+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);RenderTexture.active=prior;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
 static IEnumerator Go(UXApp app,MP1Journey j,bool before){
  app.TestMode=true;app.ReloadSettingsFrom(System.IO.Path.ChangeExtension(PathJ,"settings.json"));app.ChangeLocale("vi");app.ChangeRotation(RotationMode.Auto);Position(app,0);app.Follow.Yaw=0;app.Follow.Pitch=19;
  for(int i=0;i<30;i++)yield return null;
  string stage=SessionState.GetString(Key,"");
  if(stage=="controls"){var controls=ControlsCheck(app,j);while(controls.MoveNext())yield return controls.Current;yield break;}
  foreach(bool portrait in new[]{true,false}){
   j.Close();var photo=Photo(app,stage+"-hint",portrait);while(photo.MoveNext())yield return photo.Current;
   j.OpenNearby();photo=Photo(app,stage+"-card",portrait);while(photo.MoveNext())yield return photo.Current;j.Close();
  }
  if(before)yield break;
  string original=File.ReadAllText(PathJ);
  Check(!j.PanelOpen&&j.Buttons.Count==1&&j.Buttons.ContainsKey("info"),"Only a nearby optional prompt, no journal/progress HUD");
  for(int i=0;i<20;i++)yield return null;Check(!j.PanelOpen,"Proximity never opens a sheet automatically");
  var hit=j.HitRects.Single().center;app.Router.Begin(901,hit);Check(app.Router.Role(901)==PointerRole.UI,"Prompt touch is classified as UI");app.Router.End(901,hit);Click(j.Buttons["info"]);
  Check(j.PanelOpen&&app.ExplorationOpen&&!app.Hud.Root.gameObject.activeSelf,"Explicit prompt click opens sheet and gates world input");
  var position=app.actor.transform.position;var rotation=app.view.transform.rotation;
  for(int i=0;i<10;i++)yield return null;Check(Vector3.Distance(position,app.actor.transform.position)<.001f&&Quaternion.Angle(rotation,app.view.transform.rotation)<.01f,"Reading does not move actor or camera");
  Check(j.HitTest(new Vector2(app.Width/2,app.Height-10)),"Outside sheet tap is consumed before world controls");
  Click(j.Buttons["dismiss"]);Check(!j.PanelOpen&&!app.ExplorationOpen&&app.Hud.Root.gameObject.activeSelf,"Outside tap closes sheet and restores existing HUD");
  Check(File.ReadAllText(PathJ)==original,"Opening/closing information never marks a discovery or rewrites legacy progress");
  var coverage=new List<string>{"locale,portrait,place,sheet_height,safe_height,body_height,viewport_height"};
  foreach(string language in new[]{"vi","en","zh-Hans"})foreach(bool portrait in new[]{true,false}){
   app.ChangeLocale(language);int w=portrait?720:1280,h=portrait?1280:720;app.OverrideViewport(w,h,new Rect(40,48,w-80,h-110));
   for(int index=0;index<6;index++){
    Position(app,index);j.Close();j.RefreshNearest();j.Rebuild();Check(!j.PanelOpen&&j.Nearest==index,"Optional proximity "+language+" "+portrait+" "+index);
    Click(j.Buttons["info"]);Canvas.ForceUpdateCanvases();
    var sheet=j.Buttons["close"].transform.parent.GetComponent<RectTransform>();var rect=Bounds(sheet);
    Check(Inside(app.Safe,rect)&&rect.height<=app.Usable.height*.46f+.5f,"Sheet inside Safe Area and below 46% usable height "+language+" "+portrait+" "+index);
    Check(Inside(app.Safe,Bounds(j.Buttons["close"].GetComponent<RectTransform>())),"Close touch inside Safe Area");
    var body=sheet.GetComponentsInChildren<Text>().Single(t=>t.name=="Place information text");var viewport=body.transform.parent.GetComponent<RectTransform>();
    Check(body.preferredHeight<=body.rectTransform.rect.height+.5f,"Information text has full content height");
    Check(body.rectTransform.rect.height<=viewport.rect.height+.5f||viewport.GetComponent<ScrollRect>(),"Content fits or scrolls without truncation");
    Check(!j.Buttons.ContainsKey("record")&&!j.Buttons.ContainsKey("journal"),"No record action or checklist in card");
    coverage.Add(FormattableString.Invariant($"{language},{portrait},{index},{rect.height},{app.Safe.height},{body.rectTransform.rect.height},{viewport.rect.height}"));
    if(index==0){var photo=Photo(app,"safe-"+language+"-card",portrait,true);while(photo.MoveNext())yield return photo.Current;}
    Click(j.Buttons["close"]);Check(!app.ExplorationOpen&&app.Hud.Root.gameObject.activeSelf,"Close button restores controls");
   }
  }
  File.WriteAllLines(Root+"journey-ux-layout.csv",coverage);
  Check(File.ReadAllText(PathJ)==original,"All 36 reading cases preserve legacy journey file byte-for-byte");
  var controlsFinal=ControlsCheck(app,j);while(controlsFinal.MoveNext())yield return controlsFinal.Current;
 }
 static IEnumerator ControlsCheck(UXApp app,MP1Journey j){
  app.ChangeLocale("vi");Position(app,0);j.RefreshNearest();j.Rebuild();
  app.OpenSettings();yield return null;Check(!j.HitTest(Vector2.zero),"Nearby overlay hidden while Settings is open");
  app.Hud.SettingsScroll.verticalNormalizedPosition=0;Click(app.Hud.Buttons["ambient_sound"]);Click(app.Hud.Buttons["nearby_info"]);
  Check(!j.State.sound&&!j.State.guide,"Both preferences controlled from Settings");
  Check(app.Hud.SettingsScroll.verticalNormalizedPosition<.01f,"Toggling preserves Settings scroll position");
  var loaded=new JourneyStore(PathJ).Load();Check(!loaded.sound&&!loaded.guide&&loaded.visited.SequenceEqual(new[]{"welcome","lotus"})&&loaded.target=="hall","Settings persist without losing previous visited IDs or target");
  if(SessionState.GetString(Key,"")!="controls")foreach(bool portrait in new[]{true,false}){
   // Photo applies viewport then waits; retain the bottom of existing Settings scroll for review.
   int w=portrait?720:1280,h=portrait?1280:720;app.OverrideViewport(w,h,new Rect(40,48,w-80,h-110));app.Hud.SettingsScroll.verticalNormalizedPosition=0;
   var shot=SettingsPhoto(app,portrait);while(shot.MoveNext())yield return shot.Current;
  }
  app.CloseSettings();yield return null;Check(j.Buttons.Count==0,"Guide disabled removes nearby prompt");
  app.OpenSettings();Click(app.Hud.Buttons["nearby_info"]);app.CloseSettings();yield return null;Check(j.Buttons.ContainsKey("info"),"Enabling nearby information restores prompt");
  Click(j.Buttons["info"]);Check(j.PanelOpen,"Restored prompt opens information");Click(j.Buttons["close"]);yield return null;
  Check(!j.PanelOpen&&!app.ExplorationOpen&&app.Hud.Root.gameObject.activeSelf,"Close after Settings restores existing HUD");
  app.ToggleHud();yield return null;Check(j.Buttons.Count==0,"Existing hide-HUD option also hides information prompt");app.ToggleHud();yield return null;
  // An unrelated world position has no persistent exploration UI.
  app.actor.enabled=false;app.actor.transform.position=new Vector3(25,.04f,-100);app.actor.enabled=true;yield return null;
  Check(j.Nearest<0&&!j.PanelOpen&&j.Buttons.Count==0,"Away from points no information HUD is shown");
  var move=app.MoveRegion.center;app.Router.Begin(902,move);app.Router.Drag(902,move+new Vector2(30,0));app.Router.Flush();Check(app.Router.Value.sqrMagnitude>0,"Existing movement input works after sheets and Settings close");app.Router.End(902,move);
  File.WriteAllText(Root+"journey-ux-complete.txt","Editor UX checks completed. Synthetic touch/raycast routing and UI clicks, not Android touch acceptance. No scene save or APK build.\n");
 }
 static IEnumerator SettingsPhoto(UXApp app,bool portrait){
  int w=portrait?720:1280,h=portrait?1280:720;var c=app.view;var rt=RenderTexture.GetTemporary(w,h,24);var previous=RenderTexture.active;c.targetTexture=rt;
  for(int i=0;i<20;i++)yield return null;Canvas.ForceUpdateCanvases();
  foreach(var id in new[]{"ambient_sound","nearby_info"})Check(Inside(app.Safe,Bounds(app.Hud.Buttons[id].GetComponent<RectTransform>())),"Settings option visible within Safe Area "+id+" "+portrait);
  var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,request);RenderPipeline.SubmitRenderRequest(c,request);RenderTexture.active=rt;var image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();File.WriteAllBytes(Root+"Views/info-after-settings"+(portrait?"-P":"-L")+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);RenderTexture.active=previous;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
}
