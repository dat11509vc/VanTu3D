using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1GardenProduction {
 static IEnumerator CheckBellAudio(UXApp app){
  var checks=new List<string>();void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines(Root+"garden-audio-checks.txt",checks);if(!ok)throw new Exception(message);}
  var j=app.GetComponent<MP1Journey>();j.enabled=false;j.SendMessage("OnApplicationFocus",true);
  var bell=UnityEngine.Object.FindAnyObjectByType<GalleryBellTongue>();Check(bell&&bell.strike&&bell.app==app,"Existing interactive bell found with legacy voice");bell.enabled=false;bell.strike.Stop();
  var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var sound=typeof(MP1Journey).GetMethod("Sound",flags);
  app.InteractionCount++;sound.Invoke(j,null);bell.SendMessage("LateUpdate");
  Check(!bell.strike.isPlaying,"Legacy voice does not double the MP1 spatial bell");Check(j.transform.Find("Bell response").GetComponent<AudioSource>().isPlaying&&app.InteractionCooldown==4.5f,"Spatial bell receives the existing interaction; cooldown is owned by the shared input gate");
  Check((float)typeof(GalleryBellTongue).GetField("age",flags).GetValue(bell)<1,"Existing tongue motion still receives interaction");
  j.ToggleSound();app.InteractionCount++;sound.Invoke(j,null);bell.SendMessage("LateUpdate");
  Check(!bell.strike.isPlaying&&!j.transform.Find("Bell response").GetComponent<AudioSource>().isPlaying,"Sound off silences both current and legacy bell routes");
  Check(!j.PanelOpen&&!j.Buttons.ContainsKey("journal"),"Approved optional information UX retained");
  yield break;
 }
 static IEnumerator CheckGarden(UXApp app){
  var checks=new List<string>();var route=new List<string>{"route,x,site_y,foot,distance_m"};float length=0;
  void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines(Root+"garden-"+SessionState.GetString(Key,"")+"-checks.txt",checks);if(!ok)throw new Exception(message);}
  var actor=app.actor;var motor=app.Motor;
  void Place(Vector3 p){actor.enabled=false;actor.transform.position=p;actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<30;i++)motor.Tick(1f/60);}
  IEnumerator Walk(string label,float x,float y){bool reached=false;for(int i=0;i<4500;i++){var p=actor.transform.position;var delta=new Vector2(x-p.x,y-148-p.z);if(delta.magnitude<.09f){reached=true;motor.HardStop();break;}motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var d=actor.transform.position-p;length+=new Vector2(d.x,d.z).magnitude;if(i%24==0)yield return null;}
   var end=actor.transform.position;route.Add(FormattableString.Invariant($"{label},{end.x},{end.z+148},{end.y},{length}"));File.WriteAllLines(Root+"garden-"+SessionState.GetString(Key,"")+"-routes.csv",route);Check(reached,"Walking access "+label+" "+x+","+y);Check(end.y>-.1f&&end.y<.8f,"Walking floor remains supported");}
  // Actual current controller, only paths affected by restored/new landscape.
  if(SessionState.GetString(Key,"")=="after"){
  Place(S(51.5f,100.5f,.04f));
  var line=new[]{new Vector2(51.5f,101),new Vector2(51.41f,101.84f),new Vector2(51.16f,102.66f),new Vector2(50.80f,103.41f),new Vector2(50.36f,104.13f),new Vector2(49.87f,104.82f),new Vector2(49.37f,105.51f),new Vector2(48.91f,106.23f),new Vector2(48.53f,106.99f),new Vector2(48.28f,107.8f),new Vector2(48.2f,108.6f)};
  foreach(var p in line.Concat(line.Reverse())){var walk=Walk("east-restored",p.x,p.y);while(walk.MoveNext())yield return walk.Current;}
  Place(S(-40,40,.04f));foreach(var p in new[]{new Vector2(-40,92),new Vector2(-59,92),new Vector2(-80,92),new Vector2(-80,46),new Vector2(-40,46),new Vector2(-40,40)}){var walk=Walk("pond-loop",p.x,p.y);while(walk.MoveNext())yield return walk.Current;}
  }
  Place(S(-48,135,.19f));foreach(var p in new[]{new Vector2(-48,145.4f),new Vector2(-53.15f,145.4f),new Vector2(-56.3f,145.4f),new Vector2(-58.5f,147.8f),new Vector2(-58.15f,144.3f),new Vector2(-58.15f,140.1f),new Vector2(-66,140.1f),new Vector2(-66,135.7f),new Vector2(-53.15f,135.7f),new Vector2(-53.15f,145.4f),new Vector2(-48,145.4f)}){var walk=Walk("west-rest",p.x,p.y);while(walk.MoveNext())yield return walk.Current;}
  var root=GameObject.Find(GardenName);Check(root&&root.transform.childCount==10,"Ten planted beds integrated");
  foreach(var c in root.GetComponentsInChildren<MeshCollider>()){
   var b=c.bounds;Vector3 start=new(b.min.x-1,b.center.y,b.center.z);bool hit=Physics.SphereCast(start,.12f,Vector3.right,out var found,3,1<<10,QueryTriggerInteraction.Ignore);Check(hit&&found.collider==c,"Stone group has effective collider "+c.name);
  }
  if(SessionState.GetString(Key,"")=="placed"){File.WriteAllText(Root+"garden-west-final-route.txt",FormattableString.Invariant($"Rest access loop after moving beds clear of paved mesh: {length:F3} m.\n"));yield break;}
  var east=GameObject.Find(EastShadeEditor.Module);Check(east&&east.GetComponentsInChildren<LODGroup>().Length==2,"Restored garden retains two current tree LODs");
  // A fixed set of casts checks the restored physical objects, not old enclosure proofs.
  foreach(var c in east.GetComponentsInChildren<Collider>()){
   if(c.name=="Garden Walk"||c.name=="Garden Planting")continue;
   Check(c.enabled&&!c.isTrigger,"Restored object collision active "+c.name);
  }
  int near=0,far=0;foreach(var lod in root.GetComponentsInChildren<LODGroup>()){
   var levels=lod.GetLODs();Check(levels.Length==2,"Foliage has two levels "+lod.name);near+=levels[0].renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);far+=levels[1].renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);
  }
  Check(near<50000&&far<15000,"New foliage geometry bounded: "+near+" near / "+far+" far triangles");
  foreach(var m in root.GetComponentsInChildren<MeshFilter>())Check(m.sharedMesh.vertices.All(v=>float.IsFinite(v.x+v.y+v.z)),"Finite geometry "+m.name);
  var j=app.GetComponent<MP1Journey>();j.SendMessage("OnApplicationFocus",true);// Pond-water checks retired by owner decision; no water AudioSource is created.
  foreach(string name in new[]{"Garden birds","Bell response"}){var voice=j.transform.Find(name).GetComponent<AudioSource>();Check(voice.spatialBlend==1&&voice.dopplerLevel==0&&voice.maxDistance<=36,"Spatial audio bounded without Doppler: "+name);}
  j.ToggleSound();Check(!j.State.sound&&j.GetComponentsInChildren<AudioSource>().Where(s=>!s.loop).All(s=>!s.isPlaying),"Sound toggle stops all spatial one-shot voices");
  File.WriteAllText(Root+"garden-access-summary.txt",FormattableString.Invariant($"Actual controller distance: {length:F3} m. East garden, pond perimeter and west-rest transition only. Foliage near {near}, far {far}. Editor does not certify mobile frame time or listening quality.\n"));
 }
}
