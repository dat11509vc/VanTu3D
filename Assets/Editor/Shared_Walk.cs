using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static class SharedWalk {
    static SharedWalk(){EditorApplication.update+=Update;}
    const string Key="shared-mesh-walk";
    static UXApp app;static CourseVisibility vis;static R35TileLod[] old;static IEnumerator run;static int frame;static double deadline;static List<string> lines=new();static string Stage=>SessionState.GetString(Key,"");
    public static void Old(){Start("base",SharedEditor.Base);}public static void New(){Start("new",SharedEditor.Main);}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    static void Update(){
        if(Stage==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{
            if(run==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();old=UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None);run=Go();deadline=EditorApplication.timeSinceStartup+200;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timed out at "+app.actor.transform.position);
            if(!run.MoveNext())Finish(0);
        }catch(Exception ex){lines.Add(ex.ToString());Finish(5);}
    }
    static void Finish(int code){File.WriteAllLines(Path.Combine(SharedEditor.Root,"Reports/walk-"+Stage+".csv"),lines);SessionState.EraseString(Key);EditorApplication.Exit(code);}
    static void Record(string tag,bool photograph){
        var pos=app.view.transform.position;int count=0,tri=0;
        if(vis){vis.Inspect(pos);foreach(var m in vis.patches)if(m.enabled){count++;tri+=(int)m.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;}}
        foreach(var l in old){l.Apply(pos);if(l.shell.enabled){count++;tri+=(int)l.shell.sharedMesh.GetIndexCount(0)/3;}}
        lines.Add(FormattableString.Invariant($"{tag},{app.actor.transform.position.z:F3},{app.actor.transform.position.y:F3},{pos.x:F3},{pos.y:F3},{pos.z:F3},{count},{tri}"));
        if(photograph){
            var rt=new RenderTexture(960,540,24);rt.Create();var c=app.view;var prev=c.targetTexture;c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);var oldRT=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(SharedEditor.Root,"Views/"+Stage+"_walk_"+tag+".png"),tex.EncodeToPNG());RenderTexture.active=oldRT;c.targetTexture=prev;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);
        }
    }
    static IEnumerator Go(){
        for(int i=0;i<15;i++)yield return null;
        if(Mathf.Abs(app.actor.transform.position.z+144)>.2f||(!vis&&old.Length!=3))throw new Exception("Bad spawn or roof");
        var stream=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();var residency=new List<string>{"station,distance,detail,loads,drops"};
        if(stream&&(stream.Detailed||stream.drops!=0||stream.loads!=0))throw new Exception("unexpected detailed spawn");
        app.enabled=false;QualitySettings.renderPipeline=app.proofPipeline;lines.Add("station,actor_z,actor_y,eye_x,eye_y,eye_z,enabled_renderers,enabled_course_tris");Record("spawn",false);
        foreach(var (tag,z) in new[]{("gate",-117f),("yard",-40f),("landing",-5f),("first",5f),("porch",16.9f),("door",24.65f),("descent",4f),("return",-40f)}){
            int ticks=0;float d;
            while(Mathf.Abs(d=z-app.actor.transform.position.z)>.12f){
                if(++ticks>3400)throw new Exception("Stalled "+tag);app.Motor.SetIntent(new Vector2(0,Mathf.Sign(d)),0);app.Motor.Tick(1f/60);app.Follow.Tick(1f/60,false,false,app.Motor.Velocity);if(ticks%30==0){Record("step",false);yield return null;}
            }
            app.Motor.HardStop();for(int i=0;i<30;i++)app.Follow.Tick(1f/60,false,false,Vector3.zero);yield return null;
            if(stream){
                float gap=stream.Distance(app.view.transform.position);while(stream.Busy||(gap<17&&!stream.Detailed)||(gap>30&&stream.Detailed))yield return null;
                residency.Add(FormattableString.Invariant($"{tag},{gap:F2},{stream.Detailed},{stream.loads},{stream.drops}"));
            }
            if(tag=="door"&&app.actor.transform.position.y<3.5f)throw new Exception("Failed to ascend");Record(tag,tag=="yard"||tag=="porch"||tag=="door");
        }
        if(stream){
            // At the usual return station the approach rails can still be within the release band.
            while(app.actor.transform.position.z> -78){app.Motor.SetIntent(Vector2.down,0);app.Motor.Tick(1f/60);app.Follow.Tick(1f/60,false,false,app.Motor.Velocity);if(Time.frameCount%13==0)yield return null;}
            app.Motor.HardStop();while(stream.Detailed||stream.Busy)yield return null;
            if(stream.loads!=1||stream.drops!=1)throw new Exception("detail residency did not complete");
            residency.Add(FormattableString.Invariant($"away,{stream.Distance(app.view.transform.position):F2},{stream.Detailed},{stream.loads},{stream.drops}"));
            File.WriteAllLines(Path.Combine(SharedEditor.Root,"Reports/stone-"+Stage+".csv"),residency);
        }
    }
}


