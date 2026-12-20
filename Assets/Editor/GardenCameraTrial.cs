using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class GardenCameraTrial {
    const string Key="mp1-camera-proof-v28";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static GardenCameraTrial(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Base()=>Start("v27",SouthWingsEditor.Main);
    public static void Check()=>Start("v28",GardenCameraEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+600;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<18;i++)yield return null;
  var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  var actor=app.actor;var motor=app.Motor;var cam=app.view;var follow=app.Follow;
  var old=UnityEngine.Object.FindAnyObjectByType<HallCameraClearance>();
  var fix=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
  if((Tag=="v28")!=(fix!=null))throw new Exception("wrong resolver");
  var wall=GameObject.Find("SC1 | garden walls only");
  // Use the actual rendered triangle surfaces as independent occlusion witnesses.
  var probes=new List<MeshCollider>();
  foreach(var mesh in wall.GetComponentsInChildren<MeshFilter>().Where(m=>!m.name.Contains("FarScreen"))){
   var o=new GameObject("SC1 witness");o.layer=31;o.transform.SetParent(mesh.transform,false);
   var mc=o.AddComponent<MeshCollider>();mc.sharedMesh=mesh.sharedMesh;Physics.IgnoreCollision(actor,mc);
   probes.Add(mc);
  }
  bool backfaces=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;Physics.SyncTransforms();
  bool Blocked(Vector3 a,Vector3 b){
   var delta=b-a;float length=delta.magnitude;if(length<.0001f)return false;
   var ray=new Ray(a,delta/length);return probes.Any(c=>c.Raycast(ray,out _,length));
  }
  void Resolve(){if(fix)fix.Resolve(1f/60);else old.Resolve(1f/60);}
  var lines=new List<string>{"side,inward,portrait,frame,x,site_y,foot,blocked_avatar_rays,blocked_near_corners,native_length,actual_length,max_drop_tick,yaw"};
  var v=Path.Combine(GardenCameraEditor.Root,"Views");
  var cache=Path.GetFullPath(Path.Combine(GardenCameraEditor.Root,"../../../.utmp/GardenCamera-frames/"+Tag));Directory.CreateDirectory(cache);
  foreach(int side in new[]{1,-1})foreach(bool inward in new[]{true,false})foreach(bool portrait in new[]{true,false}){
   string station=(side==1?"east":"west")+"-"+(inward?"in":"out")+"-"+(portrait?"P":"L");
   int w=portrait?450:800,h=portrait?800:450;app.OverrideViewport(w,h,new Rect(0,0,w,h));cam.aspect=(float)w/h;
   var rt=new RenderTexture(w,h,24);rt.Create();var im=new Texture2D(w,h,TextureFormat.RGB24,false);
   Vector2 Site(float x,float y)=>new(side*x,inward?y:40-y);
   float Aim(float a)=>inward?side*a:180-side*a;
   var start=Site(28,11);
   actor.enabled=false;actor.transform.SetPositionAndRotation(new(start.x,.06f,start.y-148),Quaternion.identity);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
   for(int j=0;j<35;j++)motor.Tick(1f/60);
   follow.Yaw=Aim(-12);follow.Pitch=3;
   for(int j=0;j<220;j++){follow.Tick(1f/60,portrait,false,Vector3.zero);Resolve();}
   float prev=fix?fix.ObservedLength:old.ObservedLength;
   var goals=new[]{Site(30,17),Site(30,23),Site(29,29)};int leg=0,hold=0;
   for(int f=0;hold<48;f++){
    if(f>=500)throw new Exception("motor stalled at "+station);
    float drop=0;Vector3 pivot=default;
    for(int j=0;j<4;j++){
     var p=actor.transform.position;
     if(leg<goals.Length){var delta=goals[leg]-new Vector2(p.x,p.z+148);if(delta.magnitude<.07f)leg++;else motor.SetIntent(delta.normalized*.75f,0);}else motor.HardStop();
     motor.Tick(1f/60);float y=actor.transform.position.z+148;
     follow.Yaw=Aim(Mathf.Lerp(-12,-35,Mathf.InverseLerp(11,29,inward?y:40-y)));follow.Pitch=3;follow.Tick(1f/60,portrait,false,Vector3.zero);
     pivot=cam.transform.position+cam.transform.forward*follow.ActualDistance;Resolve();
     float length=Vector3.Distance(pivot,cam.transform.position);drop=Mathf.Max(drop,prev-length);prev=length;
    }
    if(leg>=goals.Length)hold++;
    int rays=0,corners=0;var foot=actor.transform.position;
    foreach(var offset in new[]{new Vector3(0,1.25f,0),new(0,1.65f,0),new(0,.5f,0),cam.transform.right*.2f+Vector3.up*1.25f,-cam.transform.right*.2f+Vector3.up*1.25f})
     if(Blocked(cam.transform.position,foot+offset))rays++;
    foreach(float x in new[]{0f,1f})foreach(float y in new[]{0f,1f})if(Blocked(pivot,cam.ViewportToWorldPoint(new(x,y,cam.nearClipPlane))))corners++;
    lines.Add(FormattableString.Invariant($"{side},{inward},{portrait},{f},{foot.x:F4},{foot.z+148:F4},{foot.y:F4},{rays},{corners},{follow.ActualDistance:F4},{prev:F4},{drop:F4},{follow.Yaw:F3}"));
    if(station=="east-in-P")Snap(cam,rt,im,Path.Combine(cache,f.ToString("000")+".jpg"),false);
    if(f==48||f==62||f==80)Snap(cam,rt,im,Path.Combine(v,$"{Tag}-{station}-{f}.png"),true);
    yield return null;
   }
   cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);
  }
  Physics.queriesHitBackfaces=backfaces;
  File.WriteAllLines(Path.Combine(GardenCameraEditor.Root,"Reports",Tag+"-camera.csv"),lines);
 }
}
