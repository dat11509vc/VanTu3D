using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VanTu.UX00R02B;

public static partial class MP1HallCompletion {
 static IEnumerator CheckAccess(UXApp app){
  var actor=app.actor;Physics.SyncTransforms();
  void Place(float x,float y){actor.enabled=false;actor.transform.position=S(x,y,3.64f);actor.enabled=true;Physics.SyncTransforms();}
  var route=new[]{new Vector2(0,175.6f),new Vector2(14,175.6f),new Vector2(21,175.6f),new Vector2(21,190.8f),new Vector2(14,190.8f),new Vector2(-14,190.8f),new Vector2(-21,190.8f),new Vector2(-21,175.6f),new Vector2(-14,175.6f),new Vector2(0,175.6f)};
  var rows=new List<string>{"direction,waypoint,x,site_y,foot_y,min_foot,max_step,route_m"};
  foreach(bool reverse in new[]{false,true}){
   Place(0,175.6f);var motor=new LocalMotor(actor){Speed=3.2f};for(int i=0;i<30;i++)motor.Tick(1f/60);
   float length=0,minimum=actor.transform.position.y,maxStep=0;int waypoint=0;
   foreach(var point in reverse?route.Reverse():route){bool reached=false;
    for(int k=0;k<1500;k++){
     var p=actor.transform.position;var delta=new Vector2(point.x-p.x,point.y-148-p.z);if(delta.magnitude<.08f){motor.HardStop();reached=true;break;}
     motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var q=actor.transform.position;length+=new Vector2(q.x-p.x,q.z-p.z).magnitude;minimum=Mathf.Min(minimum,q.y);maxStep=Mathf.Max(maxStep,Mathf.Abs(q.y-p.y));if(k%30==0)yield return null;
    }
    var end=actor.transform.position;rows.Add(FormattableString.Invariant($"{reverse},{waypoint++},{end.x:F4},{end.z+148:F4},{end.y:F4},{minimum:F4},{maxStep:F4},{length:F4}"));File.WriteAllLines(Root+"hall-access-route.csv",rows);
    if(!reached||minimum<3.5f||maxStep>.15f)throw new Exception("New finish access route failed at "+point);
   }
  }
  var contacts=new List<string>{"kind,x,site_y,angle,final_x,final_site_y,foot_y,clearance,blocked"};
  int failed=0;
  foreach(float x in new[]{-21f,-14f,14f,21f}){
   Place(x,176.6f);var motor=new LocalMotor(actor){Speed=3.2f};for(int i=0;i<30;i++)motor.Tick(1f/60);motor.SetIntent(Vector2.down,0);
   for(int i=0;i<100;i++)motor.Tick(1f/60);var p=actor.transform.position;
   float face=Mathf.Abs(x)>20?25.685f:25.205f;float clearance=p.z-face-actor.radius;
   bool blocked=clearance>=-.10f&&p.z<27&&p.y>3.5f&&Mathf.Abs(p.x-x)<.1f;if(!blocked)failed++;
   contacts.Add(FormattableString.Invariant($"door,{x},173,0,{p.x:F4},{p.z+148:F4},{p.y:F4},{clearance:F4},{blocked}"));
  }
  foreach(float x in new[]{-17.5f,17.5f})foreach(float y in new[]{178.4f,185.6f,193.8f})foreach(float angle in new[]{0f,90f,180f,270f}){
   var dir=new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));Place(x+dir.x*1.8f,y+dir.y*1.8f);
   var motor=new LocalMotor(actor){Speed=3.2f};for(int i=0;i<30;i++)motor.Tick(1f/60);motor.SetIntent(-dir,0);for(int i=0;i<100;i++)motor.Tick(1f/60);
   var p=actor.transform.position;float distance=new Vector2(p.x-x,p.z+148-y).magnitude;float clearance=distance-actor.radius-.55f;
   bool blocked=clearance>=-.10f&&distance<1.3f&&p.y>3.5f&&p.y<3.95f;if(!blocked)failed++;
   contacts.Add(FormattableString.Invariant($"post,{x},{y},{angle},{p.x:F4},{p.z+148:F4},{p.y:F4},{clearance:F4},{blocked}"));
  }
  File.WriteAllLines(Root+"hall-access-contacts.csv",contacts);File.WriteAllText(Root+"hall-access-summary.txt",$"routes=2\ncontacts={contacts.Count-1}\nfailed={failed}\nScope=Changed front closed doors and outer post seats, Editor LocalMotor, not Android. No East visitor-service retest.\n");
  if(failed>0)throw new Exception("Hall new contacts failed "+failed);
 }
}
