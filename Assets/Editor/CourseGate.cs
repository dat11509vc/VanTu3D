using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

[InitializeOnLoad]
public static class CourseGate {
    const string Key="roof-frozen-eye";
    static string Stage=>SessionState.GetString(Key,"");
    static int frame;static IEnumerator job;static List<string> sample=new();
    static CourseGate(){EditorApplication.update+=Tick;}
    static void Start(string stage,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,stage);EditorApplication.EnterPlaymode();}
    public static void Old(){Start("base",CourseViews.Base);}public static void New(){Start("new",CourseViews.Main);}
    static void Tick(){
        if(!Application.isPlaying||Stage==""||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;job=Run(app);}
            if(!job.MoveNext())End(0);
        }catch(Exception ex){sample.Add(ex.ToString());End(1);}
    }
    static void End(int result){File.WriteAllLines(Path.Combine(CourseViews.Root,"Reports/cut-"+Stage+".csv"),sample);SessionState.EraseString(Key);EditorApplication.Exit(result);}
    static IEnumerator Run(UXApp app){
        for(int i=0;i<10;i++)yield return null;
        app.enabled=false;var cam=new GameObject("Diagnostic camera").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;
        var old=UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None);var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();
        foreach(var l in old)l.enabled=false;if(vis)vis.enabled=false;
        var shadow=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();if(shadow)shadow.eye=cam;
        var zones=new List<string>{"view,object,distance_m,active,triangles,mesh_bytes"};
        foreach(var (name,pos,aim,lens,port) in CourseViews.Stations){
            cam.transform.position=pos;cam.transform.LookAt(aim);
            foreach(var l in old){var d=l.Apply(pos);var m=l.shell.sharedMesh;zones.Add(FormattableString.Invariant($"{name},{l.name},{d:F2},{l.shell.enabled},{m.GetIndexCount(0)/3},{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m)}"));}
            if(vis){vis.Inspect(pos);foreach(var mr in vis.patches){var m=mr.GetComponent<MeshFilter>().sharedMesh;zones.Add(FormattableString.Invariant($"{name},{mr.name},{Mathf.Sqrt(mr.bounds.SqrDistance(pos)):F2},{mr.enabled},{m.GetIndexCount(0)/3},{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m)}"));}}
            for(int i=0;i<5;i++)yield return null;
            CourseViews.Capture(cam,name,Stage,lens,false);if(port)CourseViews.Capture(cam,name,Stage,lens,true);
        }
        File.WriteAllLines(Path.Combine(CourseViews.Root,"Reports/"+Stage+"-zones.csv"),zones);
        sample.Add("tier,step,enabled,active_vertices,old_weight,virtual_eye");
        foreach(var (tier,eye,aim,lens) in new (string,Vector3,Vector3,float)[]{("LOWER",new(-29.6f,16,8.5f),new(-27.8f,15.8f,16.2f),35),("MIDDLE",new(-20.4f,23.5f,12),new(-18,22,20.6f),40),("UPPER",new(-12.9f,32.1f,17.1f),new(-10.2f,27.6f,28.6f),41)}){
            cam.transform.position=eye;cam.transform.LookAt(aim);
            var chosen=old.Where(o=>o.name.Contains(tier)).Select(o=>(Renderer)o.shell).ToList();if(vis)chosen.AddRange(vis.patches.Where(m=>m.name.StartsWith(tier)));var bounds=chosen[0].bounds;foreach(var o in chosen)bounds.Encapsulate(o.bounds);
            foreach(var (tag,d) in new[]{("near",4f),("mid",23f),("pre",34.95f),("off",35.05f)}){
                var p=new Vector3(Mathf.Clamp(aim.x,bounds.min.x,bounds.max.x),Mathf.Clamp(aim.y,bounds.min.y,bounds.max.y),bounds.min.z-d);
                float w=-1;foreach(var l in old){l.Apply(p);if(!l.name.Contains(tier))l.shell.enabled=false;else w=l.shell.GetBlendShapeWeight(0);}
                if(vis){vis.Inspect(p);foreach(var m in vis.patches)if(!m.name.StartsWith(tier))m.enabled=false;}
                for(int i=0;i<5;i++)yield return null;
                var on=chosen.Where(o=>o.enabled).ToArray();int vertices=on.Sum(o=>o is SkinnedMeshRenderer skin?skin.sharedMesh.vertexCount:o.GetComponent<MeshFilter>().sharedMesh.vertexCount);
                if(tag=="off"&&on.Length!=0||tag=="near"&&on.Length==0)throw new Exception("Unexpected cutoff state "+tier+" "+tag);
                sample.Add(FormattableString.Invariant($"{tier},{tag},{on.Length},{vertices},{w},{p.x:F2}/{p.y:F2}/{p.z:F2}"));
                CourseViews.Capture(cam,tier+"_"+tag,Stage,lens,false);
            }
        }
    }
}
