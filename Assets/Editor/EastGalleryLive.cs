using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Collections;
using System.Text;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class EastGalleryLive {
 const string Key="east-bell-live-feedback";static IEnumerator task;static int frame;
 static EastGalleryLive(){EditorApplication.update+=Tick;}
 public static void Study(){EditorSceneManager.OpenScene(EastGalleryEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void End(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying||Time.frameCount==frame)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Run(app);}if(!task.MoveNext())End(0);}
  catch(Exception ex){Debug.LogException(ex);End(5);}
 }
 static IEnumerator Run(UXApp app){
  var bell=UnityEngine.Object.FindAnyObjectByType<GalleryBellTongue>();var actor=app.actor;app.TestMode=true;
  actor.enabled=false;actor.transform.position=new(48.4f,.185f,0);actor.enabled=true;Physics.SyncTransforms();
  app.OverrideViewport(450,800,new Rect(0,0,450,800));app.Follow.Yaw=90;app.Follow.Pitch=4;
  for(int i=0;i<30;i++)yield return null;
  if(!app.NearBell||bell.strike.isPlaying)throw new Exception("startup sound/interaction");
  if(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length!=1||!app.view.GetComponent<AudioListener>())throw new Exception("player listener");
  Time.captureFramerate=30;if(!AudioRenderer.Start())throw new Exception("Unity mixer capture unavailable");
  var pcm=new List<short>();float mixPeak=0;double energy=0;
  int channels=AudioSettings.speakerMode==AudioSpeakerMode.Stereo?2:1;
  if(channels!=2)throw new Exception("expected stereo proof");
  int old=app.InteractionCount;var origin=bell.transform.position;app.Interact();
  var samples=new List<string>{"frame,count,pulse,root_drift_m,world_scale,tongue_deg,playing,audio_sample,peak_source"};var buf=new float[1024];
  float pulse=0,angle=0,peak=0;bool heard=false;int maxSample=0;
  for(int i=0;i<153;i++){yield return null;float scale=bell.transform.lossyScale.x,drift=Vector3.Distance(origin,bell.transform.position);
   if(Mathf.Abs(scale-1)>.0002f||drift>.0002f)throw new Exception("bell mount moves with pulse "+scale+" drift "+drift);
   float a=Quaternion.Angle(Quaternion.identity,bell.tongue.localRotation);angle=Mathf.Max(angle,a);
   float s=app.bell.localScale.x;pulse=Mathf.Max(pulse,s);heard|=bell.strike.isPlaying;maxSample=Math.Max(maxSample,bell.strike.timeSamples);
   bell.strike.GetOutputData(buf,0);float p=0;foreach(float x in buf)p=Mathf.Max(p,Mathf.Abs(x));peak=Mathf.Max(peak,p);
   int length=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
   if(length>0){using var mix=new NativeArray<float>(length,Allocator.Temp);
    if(!AudioRenderer.Render(mix))throw new Exception("capture frame");
    for(int j=0;j<mix.Length;j++){float sample=mix[j];energy+=sample*sample;mixPeak=Mathf.Max(mixPeak,Mathf.Abs(sample));pcm.Add((short)Mathf.RoundToInt(Mathf.Clamp(sample,-1,1)*32767));}
   }
   samples.Add(FormattableString.Invariant($"{i},{app.InteractionCount},{s:F5},{drift:F6},{scale:F6},{a:F4},{bell.strike.isPlaying},{bell.strike.timeSamples},{p:F6}"));
  }
  AudioRenderer.Stop();Time.captureFramerate=0;
  using(var w=new BinaryWriter(File.Create(Path.Combine(EastGalleryEditor.Root,"Views/at-the-bell.wav")))){
   void Tag(string tag)=>w.Write(Encoding.ASCII.GetBytes(tag));
   Tag("RIFF");w.Write(36+pcm.Count*2);Tag("WAVE");Tag("fmt ");w.Write(16);w.Write((short)1);w.Write((short)channels);w.Write(AudioSettings.outputSampleRate);w.Write(AudioSettings.outputSampleRate*channels*2);w.Write((short)(channels*2));w.Write((short)16);Tag("data");w.Write(pcm.Count*2);foreach(var sample in pcm)w.Write(sample);
  }
  File.WriteAllLines(Path.Combine(EastGalleryEditor.Root,"Reports/live-feedback.csv"),samples);
  if(app.InteractionCount!=old+1||pulse<1.005f||angle<1f)throw new Exception("feedback not exercised");
  File.WriteAllText(Path.Combine(EastGalleryEditor.Root,"Reports/live-summary.txt"),FormattableString.Invariant($"active={heard} sample={maxSample} peak_source={peak:F6} swing_degrees={angle:F3} baseline_pulse_peak={pulse:F5} sample_rate={AudioSettings.outputSampleRate} stereo_frames={pcm.Count/2} mixer_peak={mixPeak:F7} mixer_rms={Math.Sqrt(energy/pcm.Count):F7}"));
  if(mixPeak<.0001f||pcm.Count<100000)throw new Exception("silent or short Unity mix");
 }
}
