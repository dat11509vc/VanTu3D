using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;

namespace VanTu.MP1 {
 // Development candidate only; opt-in by launch intent. No UI, profile writes or
 // per-frame log spam. Loop timing is NOT GPU time or presented-frame timing.
 public sealed class MP1DeviceMetrics:MonoBehaviour {
  const int Capacity=512;
  readonly float[] intervals=new float[Capacity];
  int count,overflow,over50,over100;float sum,max,next,start;int lastFrame;
  UXApp app;StoneFinishStream stone;WestBayStream west;NorthHallResidency north;EastHallStream east;PondResidency pond;
  int stoneState=-1,westState=-1,northState=-1,eastState=-1,pondState=-1;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void Attach(){
#if UNITY_ANDROID && !UNITY_EDITOR && DEVELOPMENT_BUILD
   try{
    using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
    using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
    using var intent=activity.Call<AndroidJavaObject>("getIntent");
    if(!intent.Call<bool>("getBooleanExtra","vantu_perf_trace",false))return;
    if(FindAnyObjectByType<MP1DeviceMetrics>())return;
    var go=new GameObject("MP1 opt-in device metrics");DontDestroyOnLoad(go);go.AddComponent<MP1DeviceMetrics>();
   }catch(AndroidJavaException){ }
#endif
  }
  static void Log(string message)=>Debug.LogFormat(LogType.Log,LogOption.NoStacktrace,null,"MP1Perf {0}",message);
  void Start(){
   app=FindAnyObjectByType<UXApp>();stone=FindAnyObjectByType<StoneFinishStream>();west=FindAnyObjectByType<WestBayStream>();north=FindAnyObjectByType<NorthHallResidency>();east=FindAnyObjectByType<EastHallStream>();pond=FindAnyObjectByType<PondResidency>();
   start=Time.realtimeSinceStartup;next=start+1;lastFrame=Time.frameCount;
   SceneManager.sceneLoaded+=Loaded;SceneManager.sceneUnloaded+=Unloaded;
   Log(FormattableString.Invariant($"start schema=1 build=82 frame={lastFrame} t={start:F3} active={SceneManager.GetActiveScene().name} loop_timing_not_gpu=1 max_seconds=900"));
  }
  void Loaded(Scene s,LoadSceneMode mode)=>Log(FormattableString.Invariant($"scene_loaded frame={Time.frameCount} t={Time.realtimeSinceStartup:F3} name={s.name}"));
  void Unloaded(Scene s)=>Log(FormattableString.Invariant($"scene_unloaded frame={Time.frameCount} t={Time.realtimeSinceStartup:F3} name={s.name}"));
  static int State(int loads,int drops,bool bound,bool busy=false)=>loads*100000+drops*4+(bound?2:0)+(busy?1:0);
  static void Resource(string name,int loads,int drops,bool bound,bool busy,ref int previous){
   int current=State(loads,drops,bound,busy);if(current==previous)return;previous=current;
   Log(FormattableString.Invariant($"resource frame={Time.frameCount} t={Time.realtimeSinceStartup:F3} name={name} loads={loads} drops={drops} bound={bound} busy={busy}"));
  }
  void LateUpdate(){
   if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
   float ms=Time.unscaledDeltaTime*1000;sum+=ms;max=Mathf.Max(max,ms);if(ms>50)over50++;if(ms>100)over100++;
   if(count<Capacity)intervals[count++]=ms;else overflow++;
   if(stone)Resource("stone_finish",stone.loads,stone.drops,stone.Detailed,stone.Busy,ref stoneState);
   if(west)Resource("W1",west.Loads,west.Drops,west.Bound,false,ref westState);
   if(north)Resource("NT1",north.Loads,north.Drops,north.Bound,false,ref northState);
   if(east)Resource("D2",east.loads,east.releases,east.Bound,false,ref eastState);
   if(pond)Resource("lotus",pond.loads,pond.releases,pond.Bound,false,ref pondState);
   float now=Time.realtimeSinceStartup;if(now>=next){Flush("window");next=now+1;}
   if(now-start>=900){Log("stop reason=duration_limit");Destroy(this);}
  }
  void Flush(string reason){
   if(count==0&&overflow==0)return;Array.Sort(intervals,0,count);var p=app&&app.actor?app.actor.transform.position:Vector3.zero;
   float p95=count>0?intervals[Mathf.Clamp(Mathf.CeilToInt(count*.95f)-1,0,count-1)]:0;
   Log(FormattableString.Invariant($"frames reason={reason} frame={Time.frameCount} t={Time.realtimeSinceStartup:F3} n={count+overflow} sum_ms={sum:F3} max_ms={max:F3} p95_ms={p95:F3} over50={over50} over100={over100} overflow={overflow} x={p.x:F3} site={p.z+148:F3} foot={p.y:F3}"));
   count=overflow=over50=over100=0;sum=max=0;
  }
  void OnApplicationPause(bool paused){Flush(paused?"pause":"resume");Log(FormattableString.Invariant($"pause value={paused} t={Time.realtimeSinceStartup:F3}"));next=Time.realtimeSinceStartup+1;}
  void OnDestroy(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneUnloaded-=Unloaded;Flush("stop");}
 }
}
