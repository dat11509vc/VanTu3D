using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1NorthProduction {
 static IEnumerator CheckNewWork(UXApp app){
  var checks=new List<string>();void Check(bool ok,string text){checks.Add((ok?"PASS ":"FAIL ")+text);File.WriteAllLines(Root+"north-map-checks.txt",checks);if(!ok)throw new Exception(text);}
  var actor=app.actor;var motor=app.Motor;var world=GameObject.Find(WorldName);float length=0;var trail=new List<string>{"side,x,site_y,foot,distance_m"};
  void Place(Vector3 p){actor.enabled=false;actor.transform.position=p;actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int k=0;k<30;k++)motor.Tick(1f/60);}
  foreach(int sign in new[]{-1,1}){
   Place(S(sign*82,208,.1f));var points=new[]{new Vector2(sign*82,232),new Vector2(sign*55,232),new Vector2(sign*55,223),new Vector2(sign*50,213),new Vector2(sign*44,213)};
   foreach(var p in points.Concat(points.Reverse().Skip(1)).Concat(new[]{new Vector2(sign*82,208)})){
    bool reached=false;for(int k=0;k<2400;k++){var old=actor.transform.position;var delta=new Vector2(p.x-old.x,p.y-148-old.z);if(delta.magnitude<.09f){reached=true;motor.HardStop();break;}motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var move=actor.transform.position-old;length+=new Vector2(move.x,move.z).magnitude;if(k%24==0)yield return null;}
    var end=actor.transform.position;trail.Add(FormattableString.Invariant($"{sign},{end.x},{end.z+148},{end.y},{length}"));File.WriteAllLines(Root+"north-map-routes.csv",trail);Check(reached&&end.y>-.1f&&end.y<.8f,"North route "+sign+" reaches "+p);
   }
  }
  foreach(var col in world.GetComponentsInChildren<CapsuleCollider>()){var b=col.bounds;Check(col.Raycast(new Ray(b.center+Vector3.left*2,Vector3.right),out var hit,4),"New trunk collision "+col.name);}
  var reader=app.GetComponent<MP1MapReader>();var j=app.GetComponent<MP1Journey>();Check(reader&&reader.enabled,"Physical map reader serialized");
  var perches=(Vector3[])typeof(MP1Journey).GetField("birdPerches",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(j);Check(perches.Length==22,"Four new north perches reuse existing single-voice ambience");
  j.State.visited=new[]{"gate","lotus"};j.State.target="court";j.Store.Save(j.State);string state=JsonUtility.ToJson(j.State);
  string locale=app.Prefs.locale;bool hud=app.Prefs.hud;app.Prefs.hud=true;
  foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=true;
  int finger=700;
  try{
   foreach(bool portrait in new[]{false,true}){
    int w=portrait?810:1440,h=portrait?1440:810;var rt=RenderTexture.GetTemporary(w,h,24);var c=app.view;c.targetTexture=rt;c.fieldOfView=portrait?67:58;
    app.OverrideViewport(w,h,portrait?new Rect(0,36,w,h-72):new Rect(0,0,w,h));Place(S(-53.8f,26.4f,.48f));c.transform.position=S(portrait?-52.5f:-53.8f,26.4f,portrait?2.45f:2.25f);c.transform.LookAt(S(-55.45f,26.4f,2.12f));
    j.RefreshNearest();j.Rebuild();for(int k=0;k<8;k++)yield return null;
    for(int index=0;index<6;index++){
     var before=actor.transform.position;float yaw=app.Follow.Yaw;var pixel=(Vector2)c.WorldToScreenPoint(MP1MapReader.Point(index));Check(app.Usable.Contains(pixel),"Map target inside safe area "+portrait+"/"+index);
     app.Router.Begin(++finger,pixel);app.Router.End(finger,pixel);Check(j.PanelOpen&&app.ExplorationOpen,"Map tap opens existing short card "+portrait+"/"+index);Check(Vector3.Distance(before,actor.transform.position)<.001f&&Mathf.Abs(yaw-app.Follow.Yaw)<.001f,"Reading does not move player or camera");
     Check(j.Buttons.ContainsKey("close"),"Card retains explicit close control");j.Buttons["close"].onClick.Invoke();Check(!j.PanelOpen&&!app.ExplorationOpen&&app.Router.Value==Vector2.zero,"Closing restores world input without residual movement");
    }
    foreach(string lang in new[]{"vi","en","zh-Hans"}){
     app.Prefs.locale=lang;app.L.Locale=lang;var pixel=(Vector2)c.WorldToScreenPoint(MP1MapReader.Point(1));app.TryWorldTap(pixel);Check(j.PanelOpen,"Map card opens in "+lang);for(int k=0;k<8;k++)yield return null;Capture(c,"card-"+lang+(portrait?"-P":""),portrait);c.targetTexture=rt;j.Close();
    }
    var point=(Vector2)c.WorldToScreenPoint(MP1MapReader.Point(2));
    app.Router.Begin(++finger,point);app.Router.Drag(finger,point+Vector2.right*40*app.Scale);app.Router.End(finger,point);Check(!j.PanelOpen,"Drag over map does not open card");
    app.Router.Begin(++finger,point);int partner=++finger;app.Router.Begin(partner,point+Vector2.right*60);app.Router.Drag(partner,point+Vector2.right*110);app.Router.Flush();app.Router.End(partner,point+Vector2.right*110);app.Router.End(partner-1,point);Check(!j.PanelOpen,"Paired gesture does not open card");
    app.Router.Begin(++finger,point);app.Router.End(finger,point,true);Check(!j.PanelOpen,"Canceled tap does not open card");
    app.SettingsOpen=true;app.TryWorldTap(point);Check(!j.PanelOpen,"Settings blocks map interaction");app.SettingsOpen=false;
    Place(S(-50,26.4f,.1f));app.TryWorldTap(point);Check(!j.PanelOpen,"Distant player cannot read through map tap");Place(S(-53.8f,26.4f,.48f));
    var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Owned temporary map occlusion fixture";var target=MP1MapReader.Point(2);blocker.transform.position=Vector3.Lerp(c.transform.position,target,.6f);blocker.transform.localScale=Vector3.one*.35f;Physics.SyncTransforms();app.TryWorldTap(point);Check(!j.PanelOpen,"World obstacle blocks map target");UnityEngine.Object.DestroyImmediate(blocker);Physics.SyncTransforms();
    var cameraPos=c.transform.position;var rotation=c.transform.rotation;c.transform.position=target-MP1MapReader.Normal; c.transform.LookAt(target);app.TryWorldTap(c.WorldToScreenPoint(target));Check(!j.PanelOpen,"Back of physical board cannot activate marker");c.transform.SetPositionAndRotation(cameraPos,rotation);
    motor.SetIntent(Vector2.up,0);var start=actor.transform.position;for(int k=0;k<8;k++)motor.Tick(1f/60);motor.HardStop();Check(Vector3.Distance(start,actor.transform.position)>.05f,"Motor moves after reading and closing");
    Check(JsonUtility.ToJson(j.State)==state,"Map reading preserves visited IDs, target and settings");c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
   }
  }finally{app.Prefs.locale=locale;app.L.Locale=locale;app.Prefs.hud=hud;if(j.PanelOpen)j.Close();}
  File.WriteAllText(Root+"north-map-access-summary.txt",FormattableString.Invariant($"North sections walked out/back: {length:F3} m, with separate initial placement on each side. Includes grass transitions, not a certified paved accessibility route. Four new trunk rays. Six map targets in two orientations, three locales, gesture/gate/occlusion and data-preservation checks. Editor only.\n"));
 }
}
