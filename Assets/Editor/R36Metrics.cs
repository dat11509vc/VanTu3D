using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static class R36Metrics {
    static string Root=>Environment.GetEnvironmentVariable("R36_ROOT");
    static R36Metrics(){EditorApplication.update+=Tick;}
    public static void Start(){EditorSceneManager.OpenScene("Assets/R36/Exterior.unity");SessionState.SetBool("r36-live",true);EditorApplication.EnterPlaymode();}
    static Camera eye;static R35TileLod[] lods;static int frames,stage;static List<string> log=new();static ProfilerRecorder batch,draw,passes;
    static float[] d={6,18,27,33.9f,35.1f,45,64};
    static void Tick(){
        if(!SessionState.GetBool("r36-live",false)||!Application.isPlaying)return;
        try{
            if(!eye){
                var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;
                eye=new GameObject("PlayerLoop inspection").AddComponent<Camera>();eye.CopyFrom(app.view);app.view.enabled=false;eye.enabled=true;eye.depth=app.view.depth+1;
                lods=UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None);
                foreach(var l in lods)l.eye=eye;batch=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");draw=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");passes=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
                log.Add("stage,distance_to_lower_m,weight,visible,batches,draw_calls,setpass,editor_draws");
            }
            var lower=lods.First(l=>l.name.Contains("LOWER"));var box=lower.shell.localBounds;var at=new Vector3(-27.8f,15.8f,16.2f);
            if(stage<d.Length){
                eye.transform.position=new Vector3(-27.8f,15.8f,box.min.z-d[stage]);eye.transform.LookAt(at);
                eye.fieldOfView=33;eye.aspect=16f/9;
            }else{
                eye.transform.position=new Vector3(-29.6f,16,8.5f);eye.transform.LookAt(at);eye.aspect=16f/9;eye.fieldOfView=2*Mathf.Atan(18f/35/eye.aspect)*Mathf.Rad2Deg;
                int wt=new[]{0,50,100,101}[stage-d.Length];foreach(var l in lods){l.enabled=false;l.shell.enabled=wt<=100;l.shell.SetBlendShapeWeight(0,Mathf.Min(wt,100));}
            }
            if(++frames<12)return;frames=0;
            string n=stage<d.Length?"travel_"+stage:"LOD_"+new[]{0,50,100,101}[stage-d.Length];
            log.Add(FormattableString.Invariant($"{n},{Mathf.Sqrt(box.SqrDistance(eye.transform.position)):F2},{lower.shell.GetBlendShapeWeight(0):F1},{lower.shell.enabled},{(batch.Valid?batch.LastValue:-1)},{(draw.Valid?draw.LastValue:-1)},{(passes.Valid?passes.LastValue:-1)},{UnityStats.drawCalls}"));
            var rt=new RenderTexture(896,504,24);rt.Create();var prev=RenderTexture.active;
            var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(eye,req);RenderTexture.active=rt;
            var tex=new Texture2D(896,504,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,896,504),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Root,"Renders/"+n+".png"),tex.EncodeToPNG());
            RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);stage++;
            if(stage>=d.Length+4){File.WriteAllLines(Path.Combine(Root,"Reports/live_lod.csv"),log);SessionState.SetBool("r36-live",false);EditorApplication.Exit(0);}
        }catch(Exception e){Debug.LogException(e);SessionState.SetBool("r36-live",false);EditorApplication.Exit(7);}
    }
}


