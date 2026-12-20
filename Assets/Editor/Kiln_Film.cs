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
[InitializeOnLoad] public static class KilnFilm {
    const string Key="kiln-walk-film";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static KilnFilm(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Old()=>Start("v9",KilnEditor.Base);public static void New()=>Start("v10",KilnEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static void Snap(Camera c,RenderTexture rt,Texture2D im,string path,bool png){
        c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();RenderTexture.active=prev;File.WriteAllBytes(path,png?im.EncodeToPNG():im.EncodeToJPG(95));
    }
    static IEnumerator Go(UXApp app){
        for(int i=0;i<15;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;
        var actor=app.actor;actor.enabled=false;actor.transform.position=new(16,.05f,-34);actor.enabled=true;Physics.SyncTransforms();foreach(var mr in actor.GetComponentsInChildren<Renderer>())mr.enabled=false;
        var motor=new LocalMotor(actor);motor.Speed=4.8f;for(int i=0;i<75;i++)motor.Tick(1f/60);
        var c=new GameObject("Eye crossing ceremonial axis").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;c.aspect=16f/9;c.fieldOfView=2*Mathf.Atan(18f/29/c.aspect)*Mathf.Rad2Deg;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var dir=Path.GetFullPath(Path.Combine(KilnEditor.Root,"../../../.utmp/KilnFilm",Tag));Directory.CreateDirectory(dir);var rows=new List<string>{"frame,x,height,z"};
        var rt=new RenderTexture(768,432,24);rt.Create();var hi=new RenderTexture(1536,864,24);hi.Create();
        var im=new Texture2D(768,432,TextureFormat.RGB24,false);var big=new Texture2D(1536,864,TextureFormat.RGB24,false);
        var originals=new Dictionary<MeshRenderer,Material[]>();var diagnostics=new Dictionary<MeshRenderer,Material[]>();
        foreach(var (name,tier,color) in new[]{("Low","LOWER",Color.magenta),("Mid","MIDDLE",Color.cyan),("Top","UPPER",Color.yellow)}){
            var shell=GameObject.Find("R35 exterior").transform.Find("Roof"+name+"__Tile").GetComponent<MeshRenderer>();
            foreach(var m in vis.patches.Where(a=>a.name.StartsWith(tier)).Append(shell)){originals[m]=m.sharedMaterials;var mats=m.sharedMaterials;var mask=new Material(Shader.Find("Hidden/VTQA/KilnMask"));mask.SetColor("_Tint",color);mask.SetFloat("_Raised",m==shell?0:1);mats[0]=mask;diagnostics[m]=mats;}
        }
        var historic=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Single(m=>m.enabled&&m.name=="RoofLow__Burnt");
        var id=new Material(Shader.Find("Hidden/VTQA/KilnMask"));id.SetColor("_Tint",Color.magenta);originals[historic]=historic.sharedMaterials;diagnostics[historic]=new[]{id};
        for(int i=0;i<120;i++){
            for(int j=0;j<4;j++){motor.SetIntent(new Vector2(-1,.10f).normalized*.58f,0);motor.Tick(1f/60);}
            var pos=actor.transform.position;c.transform.position=pos+Vector3.up*1.65f;c.transform.LookAt(new Vector3(0,14,30));vis.Inspect(c.transform.position);yield return null;
            var file=Path.Combine(dir,i.ToString("000"));Snap(c,rt,im,file+".jpg",false);
            if(i%20==0){Snap(c,rt,im,file+"-normal.png",true);Snap(c,hi,big,file+"-super.png",true);foreach(var p in diagnostics)p.Key.sharedMaterials=p.Value;Snap(c,rt,im,file+"-mask.png",true);foreach(var p in originals)p.Key.sharedMaterials=p.Value;}
            rows.Add(FormattableString.Invariant($"{i},{pos.x:F3},{pos.y:F3},{pos.z:F3}"));
        }
        if(actor.transform.position.x>=0)throw new Exception("did not cross axis");File.WriteAllLines(Path.Combine(KilnEditor.Root,"Reports/trail-"+Tag+".csv"),rows);c.targetTexture=null;rt.Release();hi.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(big);
    }
}

