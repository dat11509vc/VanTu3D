using System;using System.IO;using System.Linq;using System.Text;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using VanTu.UX00R02B;
public static class RearHighWalk {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current";
 const string Encoder="C:/Users/Admin/AppData/Roaming/Python/Python314/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe";
 public static IEnumerator Run(UXApp app,bool coherent=false){
  string prefix=coherent?"walk-coherent":"walk";
  if(File.Exists(Root+"/"+prefix+"-complete.txt"))throw new Exception("Preserve completed walk");
  var target=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Single(r=>r.enabled&&r.name=="Hall__Wood");var original=target.sharedMaterial;
  var fresh=AssetDatabase.LoadAssetAtPath<Material>("Assets/FrameCircuitStudy/Rear high timber.mat");if(!fresh)throw new Exception("Missing rear material");
  var column=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Single(r=>r.enabled&&r.name=="Hall__Redwood");var oldColumn=column.sharedMaterial;
  Material highColumn=null;if(coherent){highColumn=new Material(oldColumn){name="Rear high redwood temporary",shader=fresh.shader};highColumn.SetTexture("_RearHighRadiance",fresh.GetTexture("_RearHighRadiance"));}
  var actor=app.actor;var motor=app.Motor;var cam=app.view;string prefs=JsonUtility.ToJson(app.Prefs);
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
  var upper=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(upper)upper.eye=cam.transform;
  var clearance=cam.GetComponent<SiteCameraClearance>();var north=cam.GetComponent<NorthPorchCameraClearance>();var rests=cam.GetComponents<RestPavilionCamera>();
  var summary=new List<string>{"route,orientation,frames,metres,min_foot,max_foot,completed,encoder_exit"};bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  try{
   foreach(string route in new[]{"corner","porch"})foreach(bool portrait in new[]{false,true}){
    string label=route+(portrait?"-P":"-L");int w=portrait?324:576,h=portrait?576:324;
    string output=Root+"/"+prefix+"-"+label+".mp4";if(File.Exists(output))throw new Exception("Preserve walk "+label);
    bool porch=route=="porch";var start=porch?new Vector3(22,3.70f,51.15f):new Vector3(34,.10f,53);
    var goals=porch?new[]{new Vector2(13,51.15f),new Vector2(4,51.15f)}:new[]{new Vector2(34,59),new Vector2(20,59)};
    actor.enabled=false;actor.transform.position=start;actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<40;i++)motor.Tick(1f/60);
    app.OverrideViewport(w,h,new Rect(0,0,w,h));cam.aspect=(float)w/h;app.Follow=new FollowCamera(cam,actor.transform);app.Follow.Pinch(900,324);
    void Follow(){
     var p=actor.transform.position;var aim=porch?new Vector3(p.x-3,11.6f,50.1f):new Vector3(22,12.0f,50.1f);
     var d=aim-(p+Vector3.up*1.65f);app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg);app.Follow.Pitch=Mathf.Clamp(-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,-65,65);
     app.Follow.Tick(1f/60,portrait,false,motor.Velocity);clearance.Resolve(1f/60);if(north&&north.enabled)north.Resolve(1f/60);foreach(var r in rests)if(r.enabled)r.Resolve(1f/60);course.Inspect(cam.transform.position);
    }
    for(int i=0;i<100;i++)Follow();for(int i=0;i<30;i++)yield return null;while(stone.Busy)yield return null;
    var rt=RenderTexture.GetTemporary(w,h,24);var im=new Texture2D(w,h,TextureFormat.RGB24,false);var combined=new byte[w*h*6];var errors=new StringBuilder();
    var info=new System.Diagnostics.ProcessStartInfo(Encoder,$"-nostdin -hide_banner -loglevel error -f rawvideo -pixel_format rgb24 -video_size {w*2}x{h} -framerate 15 -i pipe:0 -vf vflip -an -c:v libx264 -preset fast -crf 19 -pix_fmt yuv420p -movflags +faststart -n \"{output}\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
    using var encoder=new System.Diagnostics.Process{StartInfo=info};encoder.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(errors)errors.AppendLine(e.Data);};encoder.Start();encoder.BeginErrorReadLine();
    var rows=new List<string>{"frame,leg,actor_x,actor_y,actor_z,camera_x,camera_y,camera_z,yaw,pitch,boom,fov,metres,changed_pixels,max_channel_delta,pose_unchanged"};
    int frame=0,leg=0,hold=0,stalled=0;float travel=0,minY=actor.transform.position.y,maxY=minY;bool completed=false;
    byte[] Capture(Material material){
     target.sharedMaterial=material;if(coherent)column.sharedMaterial=material==fresh?highColumn:oldColumn;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
     var prior=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();RenderTexture.active=prior;cam.targetTexture=null;return im.GetRawTextureData<byte>().ToArray();
    }
    try{
     while(frame<600&&hold<18){
      int priorLeg=leg;var priorActor=actor.transform.position;
      for(int tick=0;tick<4;tick++){
       var a=actor.transform.position;
       if(leg<goals.Length){var d=goals[leg]-new Vector2(a.x,a.z);if(d.magnitude<.06f){motor.HardStop();leg++;}else motor.SetIntent(d.normalized*Mathf.Min(.7f,d.magnitude*7),0);}else motor.HardStop();
       motor.Tick(1f/60);var b=actor.transform.position;travel+=Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));minY=Mathf.Min(minY,b.y);maxY=Mathf.Max(maxY,b.y);Follow();
      }
      if(leg>=goals.Length)hold++;else if(Vector3.Distance(priorActor,actor.transform.position)<.0001f)stalled++;else stalled=0;
      if(stalled>45)throw new Exception("Route blocked "+label+" at "+actor.transform.position);
      yield return null;Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
      var cp=cam.transform.position;var cq=cam.transform.rotation;var ap=actor.transform.position;
      var aBytes=Capture(original);var bBytes=Capture(fresh);int changed=0,maxDelta=0;
      for(int i=0;i<aBytes.Length;i+=3){bool diff=false;for(int c=0;c<3;c++){int delta=Math.Abs(aBytes[i+c]-bBytes[i+c]);maxDelta=Math.Max(maxDelta,delta);diff|=delta>0;}if(diff)changed++;}
      bool stable=cp==cam.transform.position&&cq==cam.transform.rotation&&ap==actor.transform.position;if(!stable)throw new Exception("Pair moved");
      if(frame==0||leg!=priorLeg||hold==18){
       File.WriteAllBytes(Root+"/Views/"+prefix+"-"+label+"-"+frame.ToString("000")+"-candidate.png",im.EncodeToPNG());im.LoadRawTextureData(aBytes);im.Apply();File.WriteAllBytes(Root+"/Views/"+prefix+"-"+label+"-"+frame.ToString("000")+"-baseline.png",im.EncodeToPNG());
      }
      for(int y=0;y<h;y++){Buffer.BlockCopy(aBytes,y*w*3,combined,y*w*6,w*3);Buffer.BlockCopy(bBytes,y*w*3,combined,y*w*6+w*3,w*3);}
      encoder.StandardInput.BaseStream.Write(combined,0,combined.Length);target.sharedMaterial=original;column.sharedMaterial=oldColumn;
      rows.Add(FormattableString.Invariant($"{frame},{leg},{ap.x},{ap.y},{ap.z},{cp.x},{cp.y},{cp.z},{app.Follow.Yaw},{app.Follow.Pitch},{app.Follow.ActualDistance},{cam.fieldOfView},{travel},{changed},{maxDelta},{stable}"));frame++;
     }
     completed=leg==goals.Length&&hold==18;if(!completed)throw new Exception("Incomplete route "+label);
    }finally{
     target.sharedMaterial=original;column.sharedMaterial=oldColumn;encoder.StandardInput.Close();if(!encoder.WaitForExit(20000)){encoder.Kill();throw new Exception("Encoder timeout "+label);}encoder.WaitForExit();
     File.WriteAllLines(Root+"/"+prefix+"-"+label+".csv",rows);File.WriteAllText(Root+"/"+prefix+"-"+label+"-encoder.txt",errors.ToString());
     cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(im);
     summary.Add(FormattableString.Invariant($"{route},{(portrait?"P":"L")},{frame},{travel},{minY},{maxY},{completed},{encoder.ExitCode}"));File.WriteAllLines(Root+"/"+prefix+"-summary.csv",summary);
    }
    if(encoder.ExitCode!=0)throw new Exception("Encoder failed "+label);
   }
   if(JsonUtility.ToJson(app.Prefs)!=prefs)throw new Exception("Preferences changed");
   File.WriteAllText(Root+"/"+prefix+"-complete.txt","Two staged route starts, native motor and native follow/clearance; four ticks per video frame. Left baseline, right candidate at identical poses. No hardware touch test. 15fps playback is not game performance. No production scene save or APK.\n");
  }finally{target.sharedMaterial=original;column.sharedMaterial=oldColumn;if(highColumn)UnityEngine.Object.Destroy(highColumn);ShaderUtil.allowAsyncCompilation=async;}
 }
}
