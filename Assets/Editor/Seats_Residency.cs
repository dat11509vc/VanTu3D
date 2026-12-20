using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class SeatResidency {
    const string Key="v11-residency";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static SeatResidency(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Run()=>Start("v11",SeatEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static long Buffers(Mesh m){
        long stride=0;for(int j=0;j<m.vertexBufferCount;j++)stride+=m.GetVertexBufferStride(j);
        long indices=0;for(int j=0;j<m.subMeshCount;j++)indices+=m.GetIndexCount(j);
        return (long)m.vertexCount*stride+indices*(m.indexFormat==IndexFormat.UInt32?4:2);
    }
    static string Cell(string s)=>"\""+s.Replace("\"","\"\"")+"\"";
    static IEnumerator Go(UXApp app){
        for(int j=0;j<16;j++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;
        var observer=app.view;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();var deputy=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stone.eye=pond.observer=deputy.observer=observer.transform;
        var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();
        var table=new List<string>{"station,unique_mesh_assets,calculated_vertex_index_bytes,editor_mesh_runtime_bytes,distinct_render_textures,editor_texture_runtime_bytes,mesh_bytes_no_enabled_renderer,stone_loaded,east_loaded,lotus_loaded"};
        var assets=new List<string>{"station,kind,asset,owner,instances,enabled_refs,vertex_index_bytes,editor_runtime_bytes,readable"};
        foreach(var (station,eye,aim,hasStone,hasEast,hasPond) in new (string,Vector3,Vector3,bool,bool,bool)[]{("gate",new(0,1.65f,-144),new(0,14,30),false,false,false),("east",new(53,1.65f,-36),new(54,6,-22),false,true,false),("door",new(0,5.28f,23.5f),new(0,7,38),true,false,false),("water",new(-45,1.65f,-81),new(-61,1,-79),false,false,true),("return",new(0,1.65f,-144),new(0,14,30),false,false,false)}){
            observer.transform.position=eye;observer.transform.LookAt(aim);vis.Inspect(eye);
            for(int j=0;j<10;j++)yield return null;
            while(stone.Busy||stone.Detailed!=hasStone||pond.Bound!=hasPond||deputy.Bound!=hasEast||UnityEngine.SceneManagement.SceneManager.sceneCount!=1+(hasEast?1:0)+(hasPond?1:0))yield return null;
            for(int j=0;j<10;j++)yield return null;
            var visible=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(m=>m&&m.gameObject.scene.IsValid()&&m.gameObject.scene.isLoaded).ToList();
            var meshes=visible.Where(o=>o.GetComponent<MeshFilter>()?.sharedMesh).GroupBy(o=>o.GetComponent<MeshFilter>().sharedMesh).ToList();
            var textures=visible.SelectMany(o=>o.sharedMaterials.Where(m=>m).SelectMany(m=>m.GetTexturePropertyNames().Select(n=>m.GetTexture(n))).Where(t=>t).Distinct().Select(t=>(o,t))).GroupBy(p=>p.t).ToList();
            long total=0,native=0,unused=0,tex=0;
            foreach(var g in meshes){var mesh=g.Key;long bytes=Buffers(mesh),resident=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh);int on=g.Count(o=>o.enabled&&o.gameObject.activeInHierarchy);total+=bytes;native+=resident;if(on==0)unused+=bytes;
                assets.Add($"{station},mesh,{Cell(AssetDatabase.GetAssetPath(mesh)+" | "+mesh.name)},{Cell(g.First().name)},{g.Count()},{on},{bytes},{resident},{mesh.isReadable}");}
            foreach(var g in textures){long bytes=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(g.Key);tex+=bytes;
                assets.Add($"{station},texture,{Cell(AssetDatabase.GetAssetPath(g.Key)+" | "+g.Key.name)},{Cell(g.First().o.name)},{g.Count()},{g.Count(a=>a.o.enabled&&a.o.gameObject.activeInHierarchy)},0,{bytes},");}
            table.Add($"{station},{meshes.Count},{total},{native},{textures.Count},{tex},{unused},{stone.Detailed},{deputy.Bound},{pond.Bound}");
        }
        File.WriteAllLines(Path.Combine(SeatEditor.Root,"Reports/scene-residency.csv"),table);File.WriteAllLines(Path.Combine(SeatEditor.Root,"Reports/scene-assets.csv"),assets);
    }
}
