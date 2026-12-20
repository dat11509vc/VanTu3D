using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
[InitializeOnLoad]public static class InnerRoofWalk {
 const string Root="E:/VanTuEvidence/InnerRoofWalk",Key="inner.roof.walk";
 static IEnumerator task;static int frame=-1;static double end;static string Tag=>SessionState.GetString(Key,"");
 static InnerRoofWalk(){EditorApplication.update+=Tick;}
 public static void Landscape()=>Start("landscape");public static void Portrait()=>Start("portrait");
 static void Start(string tag){EditorSceneManager.OpenScene("Assets/InnerRoofStudy/MP1Visit.unity");SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
 static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Go(a);end=EditorApplication.timeSinceStartup+600;}if(EditorApplication.timeSinceStartup>end)throw new Exception("Walk timeout");if(!task.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}}catch(Exception ex){File.WriteAllText(Root+"/"+Tag+"-failure.txt",ex.ToString());Debug.LogException(ex);SessionState.EraseString(Key);EditorApplication.Exit(5);}}
 static byte[] Snap(Camera cam,RenderTexture rt,Texture2D im,string file){cam.targetTexture=rt;RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});var old=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=old;var data=im.GetRawTextureData<byte>().ToArray();if(file!=null)File.WriteAllBytes(file,im.EncodeToJPG(95));return data;}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  bool portrait=Tag=="portrait";int w=portrait?324:576,h=portrait?576:324;var actor=app.actor;var motor=app.Motor;var cam=app.view;
  app.OverrideViewport(w,h,new Rect(0,0,w,h));cam.aspect=(float)w/h;
  var clearance=cam.GetComponent<SiteCameraClearance>();var solvers=cam.GetComponents<RestPavilionCamera>();
  void Follow(){app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);foreach(var s in solvers)s.Resolve(1f/60);}
  Physics.SyncTransforms();motor.HardStop();for(int i=0;i<35;i++)motor.Tick(1f/60);
  var root=GameObject.Find("R35 exterior");var rr=new[]{"Low","Mid","Top"}.Select(t=>root.GetComponentsInChildren<MeshRenderer>().Single(r=>r.enabled&&r.name=="Roof"+t+"__Wood")).ToArray();
  var fresh=rr.Select(r=>r.sharedMaterial).ToArray();var old=rr.Select(r=>AssetDatabase.LoadAssetAtPath<Material>("Assets/EaveResponseStudy/"+r.name+" reflected environment.mat")).ToArray();
  if(old.Any(m=>!m)||fresh.Any(m=>!m||m.shader.name!="VanTu/MP1/Inner and outer roof reflection"))throw new Exception("Material source mismatch");
  void Swap(bool next){for(int k=0;k<rr.Length;k++)rr[k].sharedMaterial=next?fresh[k]:old[k];}
  var tex=fresh[0].GetTexture("_InnerGloss");File.WriteAllText(Root+"/"+Tag+"-runtime.txt","Editor runtime texture memory bytes="+UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex)+"\nMotor speed="+((LocalMotor)motor).Speed+"\nResolution="+w+"x"+h+"\nNot device GPU memory, not benchmark FPS.\n");
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var rt=new RenderTexture(w,h,24);rt.Create();var im=new Texture2D(w,h,TextureFormat.RGB24,false);app.Follow.Pinch(900,450);
  var arrivals=new List<string>{"target_x,target_site_y,actual_x,actual_site_y,root_y,cumulative_metres,pending_textures"};float travelled=0;
  IEnumerator Approach(IEnumerable<Vector2> goals){foreach(var dest in goals){int j=0;while(j++<5000){var p=actor.transform.position;var d=dest-new Vector2(p.x,p.z+148);if(d.magnitude<.055f)break;motor.SetIntent(d.normalized*Mathf.Min(1,d.magnitude*7),0);motor.Tick(1f/60);var delta=actor.transform.position-p;travelled+=new Vector2(delta.x,delta.z).magnitude;app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg,2);app.Follow.Pitch=7;Follow();if(j%12==0){cam.targetTexture=rt;RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});yield return null;}}if(j>=5000)throw new Exception("Approach blocked target "+dest+" actual "+actor.transform.position);motor.HardStop();var q=actor.transform.position;arrivals.Add(FormattableString.Invariant($"{dest.x},{dest.y},{q.x},{q.z+148},{q.y},{travelled},{Texture.streamingTexturePendingLoadCount}"));File.WriteAllLines(Root+"/"+Tag+"-arrival.csv",arrivals);}}
  IEnumerator Film(string name,Vector2[] goals,float yaw,float pitch){
   string dir=Root+"/"+name+"-"+Tag;Directory.CreateDirectory(dir+"/old");Directory.CreateDirectory(dir+"/fresh");
   for(int i=0;i<120;i++){app.Follow.Yaw=Mathf.MoveTowardsAngle(app.Follow.Yaw,yaw,3);app.Follow.Pitch=Mathf.MoveTowards(app.Follow.Pitch,pitch,1);Follow();if(i%4==0)yield return null;}
   var rows=new List<string>{"frame,x,site_y,root_y,camera_x,camera_site_y,camera_y,yaw,pitch,boom,fov,leg,avatar_hidden,pending_textures,compiling,repeat_max_rgb,repeat_changed_pixels"};int leg=0,hold=0,n=0;int[] pause=new int[goals.Length+1];
   while(n<900&&hold<24){for(int i=0;i<4;i++){bool looking=leg>0&&leg<goals.Length&&pause[leg]<80;var p=actor.transform.position;
    if(looking){motor.HardStop();pause[leg]++;}else if(leg<goals.Length){var d=goals[leg]-new Vector2(p.x,p.z+148);if(d.magnitude<.065f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*Mathf.Min(.73f,d.magnitude*7),0);}else motor.HardStop();
    motor.Tick(1f/60);var delta=actor.transform.position-p;travelled+=new Vector2(delta.x,delta.z).magnitude;
    app.Follow.Yaw=yaw;app.Follow.Pitch=Mathf.MoveTowards(app.Follow.Pitch,looking?pitch-14:pitch,.8f);app.RefreshInteraction();app.Hud.RefreshDynamic();Follow();}
    if(leg>=goals.Length)hold++;yield return null;Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
    var pose=cam.transform.localToWorldMatrix;Swap(false);var before=Snap(cam,rt,im,dir+"/old/"+n.ToString("000")+".jpg");Swap(true);Snap(cam,rt,im,dir+"/fresh/"+n.ToString("000")+".jpg");
    int max=-1,changed=-1;if(n%30==0){Swap(false);var repeat=Snap(cam,rt,im,null);max=0;changed=0;for(int k=0;k<before.Length;k+=3){int md=0;for(int c=0;c<3;c++)md=Math.Max(md,Math.Abs(before[k+c]-repeat[k+c]));max=Math.Max(max,md);if(md>0)changed++;}Swap(true);}
    if(cam.transform.localToWorldMatrix!=pose)throw new Exception("Camera changed inside pair");
    var q=actor.transform.position;var cp=cam.transform.position;rows.Add(FormattableString.Invariant($"{n},{q.x:F5},{q.z+148:F5},{q.y:F5},{cp.x:F5},{cp.z+148:F5},{cp.y:F5},{app.Follow.Yaw:F3},{app.Follow.Pitch:F3},{app.Follow.ActualDistance:F4},{cam.fieldOfView:F3},{leg},{app.Follow.AvatarHidden},{Texture.streamingTexturePendingLoadCount},{ShaderUtil.anythingCompiling},{max},{changed}"));n++;
   }
   File.WriteAllLines(Root+"/"+name+"-"+Tag+".csv",rows);if(leg!=goals.Length||hold<24)throw new Exception("Film incomplete "+name);motor.HardStop();
  }
  var approach=Approach(new[]{new Vector2(0,164.9f),new(0,168.42f),new(0,173)});while(approach.MoveNext())yield return approach.Current;
  var film=Film("interior",new[]{new Vector2(0,178),new(0,181.5f),new(0,173)},0,-24);while(film.MoveNext())yield return film.Current;
  var way=new List<Vector2>{new(0,168.42f),new(0,145),new(21,150),new(32,161),new(40,178),new(40,190)};
  for(int j=1;j<=12;j++){float t=j/18f,u=1-t;way.Add(new(40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t,190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t));}
  way.Add(new(28,213));way.Add(new(18,218));approach=Approach(way);while(approach.MoveNext())yield return approach.Current;
  film=Film("north",new[]{new Vector2(0,218),new(-18,218)},180,-24);while(film.MoveNext())yield return film.Current;
  File.WriteAllText(Root+"/"+Tag+"-complete.txt",FormattableString.Invariant($"Completed motor path including approaches {travelled:F3} m. No actor teleport. No scene save.\n"));
  cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);
 }
}
