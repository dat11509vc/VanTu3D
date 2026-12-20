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
using VanTu.UX00R02B;

[InitializeOnLoad] public static class HallFocusAxis {
 const string Key="hall-focus-v30-views";
 static HallFocusAxis(){EditorApplication.update+=Tick;}
 static string Tag=>SessionState.GetString(Key,"");
 static IEnumerator job;static int last;static double deadline;
 static void Start(string key,string path){EditorSceneManager.OpenScene(path);SessionState.SetString(Key,key);EditorApplication.EnterPlaymode();}

 public static void Base()=>Start("v29",GardenWalkEditor.Main);
 public static void Candidate()=>Start("v30",HallFocusEditor.Main);
 static void Done(int code){SessionState.EraseString(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(Tag==""||!Application.isPlaying||last==Time.frameCount)return;last=Time.frameCount;
  try{if(job==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;job=Walk(app);deadline=EditorApplication.timeSinceStartup+300;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timed out");if(!job.MoveNext())Done(0);
  }catch(Exception e){Debug.LogException(e);Done(4);}
 }
 static Texture2D Capture(Camera c,int w,int h){
  var rt=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;c.targetTexture=rt;c.aspect=w/(float)h;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
  RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  c.targetTexture=null;RenderTexture.active=prior;RenderTexture.ReleaseTemporary(rt);return tex;
 }
 static void Save(Texture2D im,string key){File.WriteAllBytes(Path.Combine(HallFocusEditor.Root,"Views",key+".png"),im.EncodeToPNG());UnityEngine.Object.Destroy(im);}
 static IEnumerator Walk(UXApp app){
  for(int i=0;i<16;i++)yield return null;
  var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var a=app.actor;var motor=app.Motor;
  if(Vector2.Distance(new(a.transform.position.x,a.transform.position.z),new(0,-144))>.15f||!GameObject.Find("MP1 | GChu1 lakeside bell"))throw new Exception("G1 spawn or context");
  var cam=new GameObject("entry readback").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  var bodies=a.GetComponentsInChildren<Renderer>().Where(v=>v.enabled).ToArray();if(bodies.Length==0)throw new Exception("avatar absent");
  var target=GameObject.Find("CB1 Body")?.GetComponent<MeshRenderer>();if((Tag!="v21")!=(target!=null))throw new Exception("target state");
  var marker=new Material(Shader.Find("Hidden/VTLab/Normal zones"));var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  var path=new List<string>{"station,x,site_y,foot,distance"};var trace=new List<string>{"station,format,mode,eye_x,eye_h,eye_site_y,fov,visible,possible"};float dist=0;
  var route=new List<(string,float,float,bool)>{("gate",0,28,false),("court",0,108,true),("before-steps",0,142,true),("stair",0,154,true),("landing",0,164,true),("porch",0,168,true),("outside",0,171.5f,true),("threshold",0,174.5f,true),("pause",0,181.5f,true),("east",14,181.5f,true),("east-back",14,190.8f,false),("west-back",-14,190.8f,false),("west",-14,181.5f,true),("center",0,181.5f,false),("outside-return",0,170.4f,false)};
  route=new(){("court",0,108,false),("stair",0,154,true),("porch",0,168,true),("west-door",-1.25f,171.5f,true),("outside",0,171.5f,true),("east-door",1.25f,171.5f,true),("center",0,171.5f,false),("threshold",0,174.5f,true),("pause",0,181.5f,true),("east",14,181.5f,true),("east-back",14,190.8f,false),("west-back",-14,190.8f,false),("west",-14,181.5f,true)};
  foreach(var (key,x,y,photo) in route){
   bool reached=false;
   for(int j=0;j<4500;j++){var p=a.transform.position;var d=new Vector2(x-p.x,y-148-p.z);if(d.magnitude<.07f){motor.HardStop();reached=true;break;}
    motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var delta=a.transform.position-p;dist+=new Vector2(delta.x,delta.z).magnitude;if(j%20==0)yield return null;}
   if(!reached)throw new Exception(key+" stalled "+a.transform.position);
   var at=a.transform.position;path.Add(FormattableString.Invariant($"{key},{at.x:F4},{at.z+148:F4},{at.y:F4},{dist:F4}"));if(!photo)continue;
   foreach(bool port in new[]{false,true}){
    if(Tag=="west-turn"&&!port)continue;int w=port?540:960,h=port?960:540;string format=port?"P":"L";
    app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=key=="east"?-50:key=="west"?50:0;app.Follow.Pitch=13;
    if(Tag=="west-turn"){app.Follow.Yaw=key=="left-swipe"?38:key=="right-swipe"?62:50;if(key=="pinch")app.Follow.Pinch(135,540);}
    app.view.aspect=(float)w/h;var clearance=app.view.GetComponent<SiteCameraClearance>();for(int j=0;j<120;j++){app.Follow.Tick(1f/60,port,false,Vector3.zero);clearance.Resolve(1f/60);}
    foreach(bool eye in new[]{false,true}){
     if(Tag=="west-turn"&&eye)continue;foreach(var ren in bodies)ren.enabled=!eye;
     if(eye){cam.transform.position=new Vector3(at.x,at.y+1.615f,at.z);cam.transform.LookAt(new Vector3(0,6.9f,41));cam.fieldOfView=2*Mathf.Atan(18f/29/(port?1:16f/9))*Mathf.Rad2Deg;}
     else{cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;}
     course.Inspect(cam.transform.position);for(int j=0;j<6||stone.Busy;j++)yield return null;
     string mode=eye?"eye":"play",id=key+"-"+mode+"-"+format;
     Save(Capture(cam,w,h),Tag+"-"+id);
     int visible=0,possible=0;
     if(target){
      var mat=target.sharedMaterial;int layer=target.gameObject.layer,all=cam.cullingMask;var bg=cam.backgroundColor;var clear=cam.clearFlags;
      target.sharedMaterial=marker;target.gameObject.layer=31;cam.cullingMask=all|1<<31;var screen=Capture(cam,w,h);
      cam.cullingMask=1<<31;cam.backgroundColor=Color.black;cam.clearFlags=CameraClearFlags.SolidColor;var iso=Capture(cam,w,h);
      cam.cullingMask=all;cam.clearFlags=clear;cam.backgroundColor=bg;target.sharedMaterial=mat;target.gameObject.layer=layer;
      var full=iso.GetPixels32();var actual=screen.GetPixels32();
      int Zone(Color32 c){if(c.r>170&&c.g<75&&c.b>170)return 1;if(c.r<75&&c.g>170&&c.b>170)return 2;if(c.r>170&&c.g>170&&c.b<75)return 3;return 0;}
      for(int i=0;i<full.Length;i++){int z=Zone(full[i]);if(z==0)continue;possible++;if(Zone(actual[i])==z)visible++;}
      if(Tag=="v29"){Save(screen,"mask-"+id);Save(iso,"iso-"+id);}else{UnityEngine.Object.Destroy(screen);UnityEngine.Object.Destroy(iso);}
     }
     var v=cam.transform.position;trace.Add(FormattableString.Invariant($"{key},{format},{mode},{v.x:F4},{v.y:F4},{v.z+148:F4},{cam.fieldOfView:F4},{visible},{possible}"));
    }
    foreach(var ren in bodies)ren.enabled=true;
   }
  }
  File.WriteAllLines(Path.Combine(HallFocusEditor.Root,"Reports",Tag+"-path.csv"),path);File.WriteAllLines(Path.Combine(HallFocusEditor.Root,"Reports",Tag+"-sight.csv"),trace);
 }
}
