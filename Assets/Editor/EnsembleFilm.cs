using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static class EnsembleFilm {
    const string Key="ensemble-walk-film";
    static string Tag=>SessionState.GetString(Key,"");static IEnumerator run;static int frame;static double deadline;
    static EnsembleFilm(){EditorApplication.update+=Update;}
    public static void Old(){Start("mp1",Ensemble.Main);}public static void New(){Start("study",Ensemble.Main);}
    static void Start(string t,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,t);EditorApplication.EnterPlaymode();}
    static void Update(){
        if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(run==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;run=Go(app);deadline=EditorApplication.timeSinceStartup+120;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Trial timed out");if(!run.MoveNext())End(0);
        }catch(Exception e){Debug.LogException(e);End(5);}
    }
    static void End(int result){SessionState.EraseString(Key);EditorApplication.Exit(result);}
    static IEnumerator Go(UXApp app){
        string path=Path.GetFullPath(Path.Combine(Ensemble.Root,"../../../.utmp/EnsembleFilm",Tag));Directory.CreateDirectory(path);
        UnityEngine.Object.FindAnyObjectByType<BellComparison>().SetDetailed(Tag=="study");app.enabled=false;QualitySettings.renderPipeline=app.proofPipeline;var actor=app.actor;actor.enabled=false;actor.transform.position=new Vector3(-80f,.04f,-56f);actor.enabled=true;Physics.SyncTransforms();
        foreach(var mr in actor.GetComponentsInChildren<Renderer>())mr.enabled=false;var motor=new LocalMotor(actor);motor.Speed=4.8f;
        var cam=new GameObject("Eye approaching the bell").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;cam.fieldOfView=58;cam.aspect=16f/9;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
        var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var rows=new List<string>{"frame,x,y,z"};var rt=new RenderTexture(704,396,24);rt.Create();var im=new Texture2D(704,396,TextureFormat.RGB24,false);cam.targetTexture=rt;
        for(int i=0;i<70;i++)motor.Tick(1f/60);
        var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;
        var roof=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled && new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"}.Contains(m.name) && m.sharedMaterials.Any(v=>AssetDatabase.GetAssetPath(v)=="Assets/RoofCourses/Ceramic.mat")).ToDictionary(m=>m,m=>m.sharedMaterials);
        if(roof.Count!=3)throw new Exception("roof masks missing");var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.color=Color.magenta;
        var coverage=new List<string>{"frame,x,z,roof_pixels,unobstructed"};
        var swap=UnityEngine.Object.FindAnyObjectByType<BellComparison>();
        Renderer[] occluders=swap.Detailed?swap.pavilion.GetComponentsInChildren<Renderer>():swap.previousShell;
        for(int i=0;i<135;i++){
            for(int k=0;k<4;k++){
                var p=actor.transform.position;var target=new Vector2(-64,-56);
                var delta=target-new Vector2(p.x,p.z);motor.SetIntent(delta.magnitude<.065f?Vector2.zero:delta.normalized*.44f,0);motor.Tick(1f/60);
            }
            var pos=actor.transform.position;cam.transform.position=pos+Vector3.up*1.65f;
            cam.transform.LookAt(new Vector3(0,12,30));
            courses.Inspect(cam.transform.position);yield return null;
            var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,704,396),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(Path.Combine(path,i.ToString("000")+".jpg"),im.EncodeToJPG(94));
            
            if(i%6==0){
                foreach(var pair in roof)pair.Key.sharedMaterials=Enumerable.Repeat(mark,pair.Value.Length).ToArray();
                int Count(){RenderPipeline.SubmitRenderRequest(cam,req);var prevRT=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,704,396),0,0);im.Apply();RenderTexture.active=prevRT;return im.GetPixels32().Count(c=>c.r>150&&c.b>150&&c.g<85);}
                int visible=Count();foreach(var m in occluders)m.enabled=false;int open=Count();foreach(var m in occluders)m.enabled=true;
                foreach(var pair in roof)pair.Key.sharedMaterials=pair.Value;
                coverage.Add(FormattableString.Invariant($"{i},{pos.x:F3},{pos.z:F3},{visible},{open}"));
            }
            rows.Add(FormattableString.Invariant($"{i},{pos.x:F3},{pos.y:F3},{pos.z:F3}"));
        }
        if(actor.transform.position.x < -64.25f)throw new Exception("Traversal incomplete "+actor.transform.position);
        File.WriteAllLines(Path.Combine(Ensemble.Root,"Reports/sweep-"+Tag+".csv"),coverage);
        File.WriteAllLines(Path.Combine(Ensemble.Root,"Reports/track-"+Tag+".csv"),rows);cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(rt);
    }
}


