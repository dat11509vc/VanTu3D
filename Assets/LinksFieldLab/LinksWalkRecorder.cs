using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

[DefaultExecutionOrder(950)]
public sealed class LinksWalkRecorder : MonoBehaviour {
    const int Duration=60,Capacity=32768;
    struct Frame {
        public int id,load;public double seconds,ms;
        public Vector3 position;public long draws,passes,tris,verts,memory,graphics;
        public ulong timestamp;public double cpu,gpu;
    }
    readonly FrameTiming[] timing=new FrameTiming[1];
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    readonly List<ProfilerRecorder> counters=new();
    Frame[] frames;UXApp app;PondResidency pond;EastHallStream east;StoneFinishStream stone;
    string folder;double start,previous;int firstFrame,initialWidth,initialHeight,count,capFps;ulong lastHardware;
    public string LastResult {get;private set;}
    public string LastFolder {get;private set;}
    public string State {get;private set;}="idle";
    public bool Running=>State=="recording";
    public int Remaining=>Math.Max(0,Duration-(int)(Time.realtimeSinceStartupAsDouble-start));
    string PathRoot {
        get {
#if UNITY_EDITOR
            var lab=Environment.GetEnvironmentVariable("VT_FIELD_EVIDENCE");if(!string.IsNullOrEmpty(lab))return lab;
#endif
            return Path.Combine(Application.persistentDataPath,"WalkReports","v15");
        }
    }
    void Start(){
        app=FindAnyObjectByType<UXApp>();pond=FindAnyObjectByType<PondResidency>();east=FindAnyObjectByType<EastHallStream>();stone=FindAnyObjectByType<StoneFinishStream>();
        try{if(Directory.Exists(PathRoot)){var recent=Directory.GetDirectories(PathRoot).OrderByDescending(s=>s,StringComparer.Ordinal).FirstOrDefault(d=>File.Exists(Path.Combine(d,"summary.txt")));if(recent!=null){LastResult=File.ReadAllText(Path.Combine(recent,"summary.txt"));LastFolder=recent;}}}catch(IOException e){Debug.LogWarning(e.Message);}
    }
    public bool Begin(){
        if(Running||!app||!app.Ready||app.SettingsOpen)return false;
        try{
            folder=Path.Combine(PathRoot,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff",Inv));Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,"started.txt"),"MP1 v15 · Result pending. A closed summary marks the end of a recorded interval.");
            frames=new Frame[Capacity];count=0;lastHardware=0;
            foreach(string name in new[]{"Draw Calls Count","SetPass Calls Count","Triangles Count","Vertices Count","Total Used Memory","Gfx Used Memory"})
                counters.Add(ProfilerRecorder.StartNew(counters.Count<4?ProfilerCategory.Render:ProfilerCategory.Memory,name,1));
            start=previous=Time.realtimeSinceStartupAsDouble;firstFrame=Time.frameCount;capFps=Application.targetFrameRate;initialWidth=Screen.width;initialHeight=Screen.height;State="recording";return true;
        }catch(Exception e){Release();State="write-error";Debug.LogException(e);return false;}
    }
    long Read(int n){
        var c=counters[n];long value=c.Valid&&c.Count>0?c.LastValue:-1;
        // This kit samples a visible 3D scene. Some backends expose empty rendering counters as zero.
        return value>0?value:-1;
    }
    void LateUpdate(){
        if(!Running||Time.frameCount==firstFrame)return;
        if(initialWidth!=Screen.width||initialHeight!=Screen.height){Finish("viewport-changed");return;}
        if(app.SettingsOpen){Finish("settings-open");return;}
        double now=Time.realtimeSinceStartupAsDouble;
        var f=new Frame{id=Time.frameCount,seconds=now-start,ms=(now-previous)*1000,position=app.actor.transform.position,load=(pond.Bound?1:0)|(east.Bound?2:0)|(stone.Detailed?4:0),
            draws=Read(0),passes=Read(1),tris=Read(2),verts=Read(3),memory=Read(4),graphics=Read(5),cpu=-1,gpu=-1};
        if(FrameTimingManager.IsFeatureEnabled()){
            FrameTimingManager.CaptureFrameTimings();
            if(Time.frameCount-firstFrame>5&&FrameTimingManager.GetLatestTimings(1,timing)>0){
                var t=timing[0];if(t.frameStartTimestamp>lastHardware){lastHardware=f.timestamp=t.frameStartTimestamp;if(t.cpuFrameTime>0&&double.IsFinite(t.cpuFrameTime))f.cpu=t.cpuFrameTime;if(t.gpuFrameTime>0&&double.IsFinite(t.gpuFrameTime))f.gpu=t.gpuFrameTime;}
            }
        }
        frames[count++]=f;previous=now;
        if(f.seconds>=Duration)Finish("window-ended");else if(count==Capacity)Finish("buffer-full");
    }
    static string F(double x)=>x.ToString("0.###",Inv);
    static string Quant(IEnumerable<double> values,double p){
        var a=values.Where(v=>double.IsFinite(v)&&v>=0).OrderBy(v=>v).ToArray();
        return a.Length==0?"NA":F(a[Math.Max(0,(int)Math.Ceiling(p*a.Length)-1)]);
    }
    public void Finish(string reason){
        if(!Running)return;State="saving";Release();
        try{
            var a=new ArraySegment<Frame>(frames,0,count);double elapsed=count==0?0:frames[count-1].seconds;
            bool complete=reason=="window-ended"&&elapsed>=Duration&&count>=2;
            using(var w=new StreamWriter(Path.Combine(folder,"frames.csv"))){
                w.WriteLine("frame,elapsed_s,loop_ms,x,site_y,foot_height,loaded_mask,draw_calls,setpass,triangles,vertices,unity_used_bytes,gfx_used_bytes,last_hw_start,cpu_frame_ms,gpu_ms");
                foreach(var f in a)w.WriteLine(FormattableString.Invariant($"{f.id},{f.seconds:F6},{f.ms:F5},{f.position.x:F3},{f.position.z+148:F3},{f.position.y:F3},{f.load},{f.draws},{f.passes},{f.tris},{f.verts},{f.memory},{f.graphics},{f.timestamp},{f.cpu:F4},{f.gpu:F4}"));
            }
            double distance=0;for(int i=1;i<count;i++)distance+=Vector2.Distance(new(frames[i-1].position.x,frames[i-1].position.z),new(frames[i].position.x,frames[i].position.z));
            var pipe=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var lines=new List<string>{
                "Vân Tự MP1 v15 · Field Run 4 · "+(complete?"RECORDED":"INCOMPLETE")+" / "+reason,
                Application.platform+" / "+SystemInfo.deviceModel+" / "+SystemInfo.operatingSystem,
                SystemInfo.graphicsDeviceName+" / "+SystemInfo.graphicsDeviceType+" / Unity "+Application.unityVersion,
                $"{initialWidth}×{initialHeight} / URP scale {F(pipe?pipe.renderScale:1)} / target {capFps} FPS",
                $"{count} intervals / {F(elapsed)} s / {F(distance)} m",
                "Unity loop FPS "+(elapsed>0?F(count/elapsed):"NA")+" / p50, p95, p99 ms "+Quant(a.Select(f=>f.ms),.5)+" / "+Quant(a.Select(f=>f.ms),.95)+" / "+Quant(a.Select(f=>f.ms),.99),
                "Loop >50 ms "+a.Count(f=>f.ms>50)+" / max ms "+Quant(a.Select(f=>f.ms),1),
                "CPU frame p95 ms "+Quant(a.Select(f=>f.cpu),.95)+" (n="+a.Count(f=>f.cpu>0)+") / GPU p95 ms "+Quant(a.Select(f=>f.gpu),.95)+" (n="+a.Count(f=>f.gpu>0)+")",
                "Draw / SetPass / tris / verts p95 "+Quant(a.Select(f=>(double)f.draws),.95)+" / "+Quant(a.Select(f=>(double)f.passes),.95)+" / "+Quant(a.Select(f=>(double)f.tris),.95)+" / "+Quant(a.Select(f=>(double)f.verts),.95),
                "Unity used / graphics estimated peak MiB "+Quant(a.Where(f=>f.memory>0).Select(f=>f.memory/1048576d),1)+" / "+Quant(a.Where(f=>f.graphics>0).Select(f=>f.graphics/1048576d),1),
                "Observed loaded · pond="+a.Any(f=>(f.load&1)!=0)+" deputy="+a.Any(f=>(f.load&2)!=0)+" close stone="+a.Any(f=>(f.load&4)!=0),
                "Run "+Path.GetFileName(folder)+" UTC"};
            foreach(var bucket in a.GroupBy(f=>f.load).OrderBy(g=>g.Key)){
                double seconds=bucket.Sum(f=>f.ms)/1000;
                string zone=bucket.Key==0?"base":string.Join("+",new[]{(bucket.Key&1)!=0?"pond":null,(bucket.Key&2)!=0?"deputy":null,(bucket.Key&4)!=0?"stone":null}.Where(s=>s!=null));
                lines.Add($"{zone} · {F(seconds)} s · loop p95 {Quant(bucket.Select(f=>f.ms),.95)} ms");
            }
            string summary=string.Join("\n",lines);string tmp=Path.Combine(folder,"summary.tmp");File.WriteAllText(tmp,summary);File.Move(tmp,Path.Combine(folder,"summary.txt"));LastResult=summary;LastFolder=folder;State=complete?"recorded":"incomplete";
        }catch(Exception e){State="write-error";Debug.LogException(e);}finally{frames=null;}
    }
    void Release(){foreach(var c in counters)c.Dispose();counters.Clear();}
    void OnApplicationPause(bool paused){if(paused)Finish("background");}
    void OnApplicationFocus(bool focused){if(!focused)Finish("focus-lost");}
    void OnDisable(){Finish("disabled");}
    void OnApplicationQuit(){Finish("quit");}
}
