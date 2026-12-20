using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using VanTu.UX00R02B;
namespace VanTu.MP1 {
 // v65 development-only investigation. Never changes stored settings, system volume,
 // listener gain, focus, or the game's existing sources. No product UI.
 public sealed class MP1AudioDiagnostic:MonoBehaviour {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
  MP1Journey journey;UXApp app;AudioSource probe;AudioClip tone;
  readonly float[] signal=new float[256];float next,started;int bellCount=-1;bool previousSound;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void Attach(){
#if UNITY_ANDROID && !UNITY_EDITOR
   try{using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");using var intent=activity.Call<AndroidJavaObject>("getIntent");if(!intent.Call<bool>("getBooleanExtra","vantu_audio_trace",false))return;}
   catch(AndroidJavaException){return;}
   var j=FindAnyObjectByType<MP1Journey>();if(j&&!j.GetComponent<MP1AudioDiagnostic>())j.gameObject.AddComponent<MP1AudioDiagnostic>();
#endif
  }
  static void Log(string text)=>Debug.LogFormat(LogType.Log,LogOption.NoStacktrace,null,"MP1Audio {0}",text);
  IEnumerator Start(){
   journey=GetComponent<MP1Journey>();app=GetComponent<UXApp>();started=Time.realtimeSinceStartup;
   AudioSettings.OnAudioConfigurationChanged+=Configuration;
   while(!journey.Initialized||!app.Ready||app.EntryGate){if(Time.realtimeSinceStartup-started>180){Destroy(this);yield break;}yield return null;}
   started=Time.realtimeSinceStartup;previousSound=journey.State.sound;Snapshot("ready");Route();
   // Deliberately audible reference independent of imported clips and spatial attenuation.
   // The enabled sound setting is respected; absence of a probe is logged explicitly.
   yield return new WaitForSecondsRealtime(2);
   if(!journey.State.sound||!Application.isFocused){Log("probe_skipped sound_disabled_or_unfocused");yield break;}
   var go=new GameObject("Development 2D audio reference");go.transform.SetParent(transform,false);probe=go.AddComponent<AudioSource>();probe.playOnAwake=false;probe.spatialBlend=0;probe.volume=.65f;
   const int rate=24000;var samples=new float[rate];for(int i=0;i<samples.Length;i++){float t=(float)i/rate;float u=t<.5f?t:t-.5f;float envelope=Mathf.Clamp01(u/.02f)*Mathf.Clamp01((.36f-u)/.06f);samples[i]=.22f*envelope*Mathf.Sin(2*Mathf.PI*(t<.5f?660:880)*t);}
   tone=AudioClip.Create("Original 660-880 diagnostic",rate,1,rate,false);tone.SetData(samples,0);probe.clip=tone;probe.Play();Log("probe_generated_start expected=two_short_tones spatial=0 volume=0.65");
   for(int n=0;n<8;n++){yield return new WaitForSecondsRealtime(.1f);Meter("generated_probe",probe);}
   yield return new WaitForSecondsRealtime(1);probe.Stop();
   // Same imported bell as gameplay, independently of position/interaction.
   if(journey.State.sound&&Application.isFocused){probe.clip=journey.bellSound;probe.volume=.22f;probe.Play();Log("probe_imported_start clip=BellResponse spatial=0 volume=0.22");for(int n=0;n<8;n++){yield return new WaitForSecondsRealtime(.2f);Meter("imported_probe",probe);}probe.Stop();}
   Snapshot("probes_complete");next=Time.realtimeSinceStartup+5;
  }
  void Update(){if(!journey||!journey.Initialized||!app||!app.Ready)return;
   if(bellCount!=app.InteractionCount){bellCount=app.InteractionCount;Snapshot("interaction_count="+bellCount);}
   if(previousSound!=journey.State.sound){previousSound=journey.State.sound;Snapshot("setting_changed");}
   if(Time.realtimeSinceStartup>=next){next=Time.realtimeSinceStartup+5;Snapshot("window");}
   if(Time.realtimeSinceStartup-started>120)Destroy(this);
  }
  static float Rms(float[] data){double sum=0;foreach(float f in data)sum+=(double)f*f;return (float)Math.Sqrt(sum/data.Length);}
  void Meter(string phase,AudioSource source){
   Array.Clear(signal,0,signal.Length);source.GetOutputData(signal,0);float src=Rms(signal);Array.Clear(signal,0,signal.Length);AudioListener.GetOutputData(signal,0);
   Log(FormattableString.Invariant($"meter phase={phase} dsp={AudioSettings.dspTime:F4} source_rms={src:F7} listener_rms={Rms(signal):F7} playing={source.isPlaying} clip_state={(source.clip?source.clip.loadState.ToString():"none")}"));
  }
  void Snapshot(string reason){if(!journey||!journey.Initialized)return;
   var listeners=FindObjectsByType<AudioListener>(FindObjectsSortMode.None);int active=listeners.Count(l=>l.isActiveAndEnabled);
   Log(FormattableString.Invariant($"state reason={reason} t={Time.realtimeSinceStartup:F2} dsp={AudioSettings.dspTime:F3} app_focus={Application.isFocused} journey_focus={journey.AudioFocus} sound={journey.State.sound} entry={app.EntryGate} settings={app.SettingsOpen} panel={journey.PanelOpen} listeners={active} pause={AudioListener.pause} volume={AudioListener.volume:F3} rate={AudioSettings.outputSampleRate}"));
   foreach(var s in GetComponentsInChildren<AudioSource>()){if(!s.clip&&!s.isPlaying)continue;var listener=listeners.FirstOrDefault(l=>l.isActiveAndEnabled);float distance=listener?Vector3.Distance(s.transform.position,listener.transform.position):-1;
    Log(FormattableString.Invariant($"source name={s.name.Replace(' ','_')} playing={s.isPlaying} sample={s.timeSamples} clip={(s.clip?s.clip.name:"none")} load={(s.clip?s.clip.loadState.ToString():"none")} gain={s.volume:F4} mute={s.mute} mixer={(s.outputAudioMixerGroup?s.outputAudioMixerGroup.name:"direct")} spatial={s.spatialBlend} distance={distance:F2} near={s.minDistance} far={s.maxDistance} rolloff={s.rolloffMode}"));Meter("runtime_"+s.name.Replace(' ','_'),s);}
  }
  void Configuration(bool changed){Log("configuration_changed device="+changed);Snapshot("configuration");Route();}
  void OnApplicationFocus(bool focused){Log("focus="+focused);if(focused){Snapshot("focus_return");Route();}}
  void OnApplicationPause(bool paused){Log("pause="+paused);}
  void Route(){
#if UNITY_ANDROID && !UNITY_EDITOR
   try{using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");using var manager=activity.Call<AndroidJavaObject>("getSystemService","audio");
    Log($"android media_volume={manager.Call<int>("getStreamVolume",3)} media_max={manager.Call<int>("getStreamMaxVolume",3)} media_muted={manager.Call<bool>("isStreamMute",3)} music_active={manager.Call<bool>("isMusicActive")} mode={manager.Call<int>("getMode")}");
    var devices=manager.Call<AndroidJavaObject[]>("getDevices",2);foreach(var device in devices){using(device)Log($"android_available_output type={device.Call<int>("getType")} id={device.Call<int>("getId")} (availability_not_active_route)");}
   }catch(Exception ex){Log("android_route_query_failed "+ex.GetType().Name);}
#endif
  }
  void OnDestroy(){AudioSettings.OnAudioConfigurationChanged-=Configuration;if(probe)Destroy(probe.gameObject);if(tone)Destroy(tone);}
#endif
 }
}
