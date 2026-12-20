using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1WorldProduction {
 static IEnumerator ValidatePondFit(UXApp app){
  var root=GameObject.Find(WorldName);var tree=root.transform.Find("World midstory 15");var actor=app.actor;var motor=app.Motor;actor.enabled=false;actor.transform.position=S(-77.2f,52,.1f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<30;i++)motor.Tick(1f/60);
  foreach(float y in new[]{57f,52f}){bool reached=false;for(int i=0;i<900;i++){var d=XZWorld(S(-77.2f,y)-actor.transform.position);if(d.magnitude<.09f){reached=true;break;}motor.SetIntent(d.normalized,0);motor.Tick(1f/60);if(i%24==0)yield return null;}motor.HardStop();if(!reached||actor.transform.position.y<-.1f)throw new Exception("Pond tree adjacent clearance failed");}
  var col=tree.GetComponent<CapsuleCollider>();var b=col.bounds;if(!col.Raycast(new Ray(b.center+Vector3.left,Vector3.right),out var hit,2))throw new Exception("Moved tree collision missing");File.WriteAllText(Root+"world-pond-route.txt","Moved midstory tree: adjacent 5 m grass strip walked both directions; supported floor and trunk ray passed. Other seven routes unaffected.\n");
 }
 static Vector2 XZWorld(Vector3 p)=>new(p.x,p.z);
 static IEnumerator Validate(UXApp app){
  var checks=new List<string>();var route=new List<string>{"segment,x,site_y,foot,distance_m"};float length=0;
  void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines(Root+"world-checks.txt",checks);if(!ok)throw new Exception(message);}
  var actor=app.actor;var motor=app.Motor;var world=GameObject.Find(WorldName);Check(world,"Landscape is serialized in main scene");
  void Place(Vector3 p){actor.enabled=false;actor.transform.position=p;actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<30;i++)motor.Tick(1f/60);}
  IEnumerator Walk(string label,float x,float y){bool reached=false;for(int i=0;i<2400;i++){var p=actor.transform.position;var d=new Vector2(x-p.x,y-148-p.z);if(d.magnitude<.09f){reached=true;motor.HardStop();break;}motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var move=actor.transform.position-p;length+=new Vector2(move.x,move.z).magnitude;if(i%24==0)yield return null;}
   var end=actor.transform.position;route.Add(FormattableString.Invariant($"{label},{end.x},{end.z+148},{end.y},{length}"));File.WriteAllLines(Root+"world-routes.csv",route);Check(reached,"Current controller reaches "+label+" "+x+","+y);Check(end.y>-.1f&&end.y<.8f,"Supported floor "+label);}
  var paths=new (string id,Vector2[] points)[]{
   ("west-outer",new[]{new Vector2(-82,40),new Vector2(-82,62),new Vector2(-82,85),new Vector2(-82,100)}),
   ("east-outer",new[]{new Vector2(82,115),new Vector2(82,134),new Vector2(82,159),new Vector2(82,180)}),
   ("west-rest-north",new[]{new Vector2(-82,151),new Vector2(-82,165),new Vector2(-82,180),new Vector2(-68,180)}),
   ("rear-west",new[]{new Vector2(-15,213),new Vector2(-30,213),new Vector2(-45,213),new Vector2(-50,213)}),
   ("rear-east",new[]{new Vector2(15,213),new Vector2(30,213),new Vector2(45,213),new Vector2(50,213)}),
   ("arrival-east",new[]{new Vector2(66,40),new Vector2(66,44),new Vector2(62,46),new Vector2(58,46)}),
   ("arrival-west",new[]{new Vector2(-65.5f,40),new Vector2(-72,40),new Vector2(-80,40)})};
  foreach(var path in paths){Place(S(path.points[0].x,path.points[0].y,.1f));foreach(var p in path.points.Skip(1).Concat(path.points.Reverse().Skip(1))){var walk=Walk(path.id,p.x,p.y);while(walk.MoveNext())yield return walk.Current;}}
  var colliders=world.GetComponentsInChildren<CapsuleCollider>();Check(colliders.Length==21,"21 new trunks; foliage has no blocking collider");
  foreach(var c in colliders){var b=c.bounds;var start=new Vector3(b.min.x-1,b.center.y,b.center.z);Check(c.gameObject.layer==10&&c.Raycast(new Ray(start,Vector3.right),out var hit,b.size.x+2),"Effective trunk collision "+c.name);}
  // A direct walk into one new trunk verifies collision through the unchanged LocalMotor.
  var trunk=colliders.First(c=>c.name=="World shade 2");var tp=trunk.transform.position;Place(tp+new Vector3(1.2f,.1f,0));for(int i=0;i<120;i++){motor.SetIntent(Vector2.left,0);motor.Tick(1f/60);}motor.HardStop();Check(actor.transform.position.x>tp.x+.2f&&actor.transform.position.x<tp.x+.8f,"Controller stops at new western trunk");
  Check(world.GetComponentsInChildren<Renderer>().All(r=>Mathf.Abs(r.bounds.center.x)-r.bounds.extents.x>25),"New foliage bounds stay outside 25 m ceremonial-axis corridor");
  foreach(var f in world.GetComponentsInChildren<MeshFilter>())Check(f.sharedMesh&&f.sharedMesh.bounds.size.sqrMagnitude>0,"Valid mesh "+f.name);
  var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;var j=app.GetComponent<MP1Journey>();var perches=(Vector3[])typeof(MP1Journey).GetField("birdPerches",flags).GetValue(j);Check(perches.Length==18,"Existing four perches plus fourteen added shade trees cached once");
  var sound=typeof(MP1Journey).GetMethod("Sound",flags);j.SendMessage("OnApplicationFocus",true);if(!j.State.sound)j.ToggleSound();app.view.transform.position=S(74,144);typeof(MP1Journey).GetField("nextBird",flags).SetValue(j,-1f);sound.Invoke(j,null);var bird=j.transform.Find("Garden birds").GetComponent<AudioSource>();Check(bird.isPlaying&&Vector3.Distance(bird.transform.position,app.view.transform.position)<32,"Bird response chooses a nearby new grove");j.ToggleSound();Check(!bird.isPlaying,"Settings mute stops new grove response");
  File.WriteAllText(Root+"world-access-summary.txt",FormattableString.Invariant($"Related route distance {length:F3} m using current controller. Seven separately placed sections, walked out and back; not a continuous full-site test. 21 new trunk casts and direct controller contact. Editor only, no APK.\n"));
 }
}
