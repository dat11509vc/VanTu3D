using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static class R36DrawAudit {
    static R36DrawAudit(){EditorApplication.update+=Tick;}
    public static void Start(){SessionState.SetBool("r36-draw",true);EditorSceneManager.OpenScene("Assets/R36/Exterior.unity");EditorApplication.EnterPlaymode();}
    const BindingFlags Flags=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    static RenderTexture rt;static int f;static List<string> log=new();static Dictionary<string,ProfilerRecorder> counters=new();
    static Type fd=typeof(Editor).Assembly.GetType("UnityEditorInternal.FrameDebuggerInternal.FrameDebuggerUtility");
    static void Tick(){
        if(!SessionState.GetBool("r36-draw",false)||!Application.isPlaying)return;
        try{
            var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;
            if(!rt){
                rt=new RenderTexture(896,504,24);rt.Create();app.view.targetTexture=rt;
                var available=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(available);
                foreach(var h in available){var d=ProfilerRecorderHandle.GetDescription(h);if(d.Name.IndexOf("batch",StringComparison.OrdinalIgnoreCase)>=0||d.Name=="Draw Calls Count"||d.Name=="SetPass Calls Count"){
                    log.Add("available="+d.Name);if(!counters.ContainsKey(d.Name))counters[d.Name]=ProfilerRecorder.StartNew(d.Category,d.Name);}}
            }
            if(f==14)fd.GetMethod("SetEnabled",Flags).Invoke(null,new object[]{true,0});
            RenderPipeline.SubmitRenderRequest(app.view,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
            if(++f>25){
                var bb=typeof(UnityStats).GetProperty("batchStats",Flags).GetValue(null);var bfield=bb.GetType().GetField("batches",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);log.Add("UnityStats batches="+bfield.GetValue(bb)+" draws="+UnityStats.drawCalls+" setpass="+UnityStats.setPassCalls);
                foreach(var k in counters)log.Add("record "+k.Key+"="+k.Value.LastValue);
                var arr=(Array)fd.GetMethod("GetFrameEvents",Flags).Invoke(null,null);var groups=arr.Cast<object>().GroupBy(e=>e.GetType().GetField("m_Type",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(e).ToString());
                foreach(var g in groups)log.Add("frame event "+g.Key+"="+g.Count());log.Add("events total="+arr.Length);
                fd.GetMethod("SetEnabled",Flags).Invoke(null,new object[]{false,0});End();
            }
        }catch(Exception e){log.Add(e.ToString());End();}
    }
    static void End(){File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("R36_ROOT"),"Reports/draws.txt"),log);SessionState.SetBool("r36-draw",false);EditorApplication.Exit(0);}
}

