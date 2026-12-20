using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class TowerPathOrbit {
 const string Key="tower.path.orbit";static IEnumerator task;static int frame;static double end;
 static TowerPathOrbit(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene(TowerPathEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);end=EditorApplication.timeSinceStartup+150;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static IEnumerator Go(UXApp app){
 for(int i=0;i<20;i++)yield return null;app.enabled=false;var actor=app.actor;var motor=app.Motor;var cam=app.view;var solver=cam.GetComponent<SiteCameraClearance>();var rest=cam.GetComponents<RestPavilionCamera>();
 var tower=GameObject.Find("B | provisional tower footprint and envelope");var collider=tower.GetComponent<MeshCollider>();var mf=tower.GetComponent<MeshFilter>();var original=solver.obstacles;var rows=new List<string>{"registered,portrait,station,yaw,cam_x,cam_site_y,cam_height,tower_between_camera_and_avatar,near_plane_rays_hit,visible_avatar"};
 foreach(bool registered in new[]{false,true}){
 solver.enabled=false;solver.obstacles=registered?original:original.Where(x=>x!=mf).ToArray();solver.SendMessage("Awake");solver.enabled=true;
 foreach(bool portrait in new[]{false,true}){
 int w=portrait?540:960,h=portrait?960:540;app.OverrideViewport(w,h,new Rect(0,0,w,h));cam.aspect=(float)w/h;
 foreach(var (id,xy) in new[]{("east",new Vector2(-50.45f,173)),("west",new Vector2(-57.55f,173)),("north",new Vector2(-54,176.55f)),("south",new Vector2(-54,169.45f))}){
 actor.enabled=false;actor.transform.position=new(xy.x,.15f,xy.y-148);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<40;i++)motor.Tick(1f/60);
 for(int yaw=0;yaw<360;yaw+=15){app.Follow.Yaw=yaw;app.Follow.Pitch=9;for(int i=0;i<50;i++){app.Follow.Tick(1f/60,portrait,false,Vector3.zero);solver.Resolve(1f/60);foreach(var s in rest)s.Resolve(1f/60);}yield return null;
 Vector3 eye=actor.transform.position+Vector3.up*1.55f,toEye=eye-cam.transform.position;bool hidden=collider.Raycast(new Ray(cam.transform.position,toEye.normalized),out _,toEye.magnitude);int clip=0;
 foreach(var uv in new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one,new Vector2(.5f,.5f)}){Vector3 near=cam.ViewportToWorldPoint(new Vector3(uv.x,uv.y,cam.nearClipPlane));var d=near-eye;if(collider.Raycast(new Ray(eye,d.normalized),out _,d.magnitude))clip++;}
 rows.Add(FormattableString.Invariant($"{registered},{portrait},{id},{yaw},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4},{hidden},{clip},{!app.Follow.AvatarHidden}"));
 if(id=="east"&&yaw==90)TowerPathVisit.Photo(cam,"orbit-"+(registered?"registered":"unregistered"),portrait);
 }
 }
 }
 }
 File.WriteAllLines(Path.Combine(TowerPathEditor.Root,"Reports/orbit.csv"),rows);
 }
}
