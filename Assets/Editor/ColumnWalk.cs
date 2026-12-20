using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;using System.Text;
using UnityEngine;using UnityEditor;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
public static partial class ColumnReview {
 static IEnumerator Walk(UXApp app){
  const string encoderPath="C:/Users/Admin/AppData/Roaming/Python/Python314/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe";
  var targets=new[]{Find("Facade__Redwood"),Find("Hall__Redwood")};var current=targets.Select(f=>f.sharedMesh).ToArray();var original=new Mesh[2];
  for(int k=0;k<2;k++){string key=k==0?"facade":"hall";Equal(PlinthContinuityEditor.Load(Root+"column-normal-candidate-"+key+".bin"),PlinthContinuityEditor.Read(current[k]));original[k]=Build(PlinthContinuityEditor.Load(Root+"column-source-"+key+".bin"),current[k],"Former column "+key);}
  var actor=app.actor;var motor=app.Motor;var cam=app.view;string prefs=JsonUtility.ToJson(app.Prefs);
  var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  var upper=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(upper)upper.eye=cam.transform;
  var clearance=cam.GetComponent<SiteCameraClearance>();var north=cam.GetComponent<NorthPorchCameraClearance>();var rests=cam.GetComponents<RestPavilionCamera>();
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  var summary=new List<string>{"orientation,frames,metres,min_foot,max_foot,completed,encoder_exit,pipeline_msaa"};
  try{foreach(bool portrait in new[]{false,true}){
   string aspect=portrait?"P":"L",output=Root+"Views/column-walk-"+aspect+".mp4";if(File.Exists(output))throw new Exception("Preserve walk evidence");
   int w=portrait?324:576,h=portrait?576:324;
   actor.enabled=false;actor.transform.position=new Vector3(-26.5f,3.73f,27);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int k=0;k<40;k++)motor.Tick(1f/60);
   app.OverrideViewport(w,h,new Rect(0,0,w,h));cam.aspect=(float)w/h;app.Follow=new FollowCamera(cam,actor.transform);app.Follow.Pinch(900,324);
   void Follow(){var d=new Vector3(-24,8.4f,actor.transform.position.z+1.5f)-(actor.transform.position+Vector3.up*1.65f);app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg);app.Follow.Pitch=Mathf.Clamp(-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,-65,65);app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);if(north&&north.enabled)north.Resolve(1f/60);foreach(var r in rests)if(r.enabled)r.Resolve(1f/60);courses.Inspect(cam.transform.position);}
   for(int k=0;k<100;k++)Follow();for(int k=0;k<30;k++)yield return null;while(stone.Busy)yield return null;
   var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var image=new Texture2D(w,h,TextureFormat.RGB24,false);
   var errors=new StringBuilder();var info=new System.Diagnostics.ProcessStartInfo(encoderPath,$"-nostdin -hide_banner -loglevel error -f rawvideo -pixel_format rgb24 -video_size {w*2}x{h} -framerate 15 -i pipe:0 -vf vflip -an -c:v libx264 -preset fast -crf 19 -pix_fmt yuv420p -movflags +faststart -n \"{output}\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
   using var encoder=new System.Diagnostics.Process{StartInfo=info};encoder.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(errors)errors.AppendLine(e.Data);};encoder.Start();encoder.BeginErrorReadLine();
   var rows=new List<string>{"frame,leg,actor_x,actor_y,actor_z,camera_x,camera_y,camera_z,yaw,pitch,boom,fov,metres"};
   var goals=new[]{new Vector2(-26.5f,45),new Vector2(-26.5f,27)};int frame=0,leg=0,hold=0,stall=0;float travel=0,minY=actor.transform.position.y,maxY=minY;bool completed=false;
   try{while(frame<600&&hold<18){
    var previous=actor.transform.position;int priorLeg=leg;
    for(int tick=0;tick<4;tick++){var a=actor.transform.position;if(leg<goals.Length){var d=goals[leg]-new Vector2(a.x,a.z);if(d.magnitude<.06f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*Mathf.Min(.7f,d.magnitude*7),0);}else motor.HardStop();motor.Tick(1f/60);var b=actor.transform.position;travel+=Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));minY=Mathf.Min(minY,b.y);maxY=Mathf.Max(maxY,b.y);Follow();}
    if(leg==goals.Length)hold++;else if(Vector3.Distance(previous,actor.transform.position)<.0001f)stall++;else stall=0;
    if(stall>45)throw new Exception("Column walk stalled at "+actor.transform.position);
    yield return null;
    byte[] Capture(bool prior){for(int k=0;k<targets.Length;k++)targets[k].sharedMesh=prior?original[k]:current[k];var active=RenderTexture.active;try{cam.targetTexture=rt;var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,request);RenderPipeline.SubmitRenderRequest(cam,request);Graphics.Blit(rt,resolved);RenderTexture.active=resolved;image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();}finally{cam.targetTexture=null;RenderTexture.active=active;}var bytes=image.GetRawTextureData<byte>().ToArray();if(bytes.Count(v=>v>5)<w*h/10)throw new Exception("Black motion frame");return bytes;}
    var position=cam.transform.position;var rotation=cam.transform.rotation;var actorPosition=actor.transform.position;var previousBytes=Capture(true);var currentBytes=Capture(false);if(cam.transform.position!=position||cam.transform.rotation!=rotation||actor.transform.position!=actorPosition)throw new Exception("Motion pair pose changed");
    var combined=new byte[w*h*6];for(int y=0;y<h;y++){Buffer.BlockCopy(previousBytes,y*w*3,combined,y*w*6,w*3);Buffer.BlockCopy(currentBytes,y*w*3,combined,y*w*6+w*3,w*3);}encoder.StandardInput.BaseStream.Write(combined,0,combined.Length);
    if(frame==0||leg!=priorLeg){File.WriteAllBytes(Root+"Views/column-walk-"+aspect+"-"+frame.ToString("000")+"-current.png",image.EncodeToPNG());image.LoadRawTextureData(previousBytes);image.Apply();File.WriteAllBytes(Root+"Views/column-walk-"+aspect+"-"+frame.ToString("000")+"-previous.png",image.EncodeToPNG());}
    var p=actor.transform.position;var c=cam.transform.position;rows.Add(FormattableString.Invariant($"{frame},{leg},{p.x},{p.y},{p.z},{c.x},{c.y},{c.z},{app.Follow.Yaw},{app.Follow.Pitch},{app.Follow.ActualDistance},{cam.fieldOfView},{travel}"));frame++;
   }completed=leg==goals.Length&&hold==18;if(!completed)throw new Exception("Column walk incomplete");
   }finally{motor.HardStop();encoder.StandardInput.Close();if(!encoder.WaitForExit(20000)){encoder.Kill();throw new Exception("Encoder timeout");}encoder.WaitForExit();File.WriteAllLines(Root+"column-walk-"+aspect+".csv",rows);File.WriteAllText(Root+"column-walk-"+aspect+"-encoder.txt",errors.ToString());cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);RenderTexture.ReleaseTemporary(resolved);UnityEngine.Object.Destroy(image);summary.Add(FormattableString.Invariant($"{aspect},{frame},{travel},{minY},{maxY},{completed},{encoder.ExitCode},{((UniversalRenderPipelineAsset)QualitySettings.renderPipeline).msaaSampleCount}"));File.WriteAllLines(Root+"column-walk.csv",summary);}
   if(encoder.ExitCode!=0)throw new Exception("Encoder failed");
  }if(JsonUtility.ToJson(app.Prefs)!=prefs)throw new Exception("Preferences changed");File.WriteAllText(Root+"column-walk-complete.txt","Current serialized column normals on right; former normals on left; same pose, materials and geometry. native motor and follow/clearance, manual input/yaw aimed at west hall columns. Two staged starts, 18 m out and back per aspect. No scene save. MSAA 2x with resolved capture. 15 fps video is playback speed, not performance. No hardware touch/Android test.\n");
  }finally{for(int k=0;k<targets.Length;k++)targets[k].sharedMesh=current[k];foreach(var m in original)UnityEngine.Object.Destroy(m);ShaderUtil.allowAsyncCompilation=async;motor.HardStop();}
 }
}
