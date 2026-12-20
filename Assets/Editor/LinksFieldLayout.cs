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
[InitializeOnLoad] public static class LinksFieldLayout {
    const string Key="east-v15-field-layout";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static LinksFieldLayout(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Run()=>Start("record",LinksFieldEditor.Main);public static void Restore()=>Start("restore",LinksFieldEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static IEnumerator Go(UXApp app){
        for(int j=0;j<16;j++)yield return null;
        var rec=UnityEngine.Object.FindAnyObjectByType<LinksWalkRecorder>();if(rec.LastResult==null)throw new Exception("need a completed Editor capture");
        var rows=new List<string>{"orientation,locale,timer_overlaps_navigation,results_overlaps_navigation,panel_inside_safe"};
        var cam=app.view;var dir=Path.Combine(LinksFieldEditor.Root,"Views");Directory.CreateDirectory(dir);
        UnityEngine.UI.Button B(string name)=>app.Hud.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name==name);
        foreach(bool portrait in new[]{false,true}){
            int w=portrait?540:960,h=portrait?960:540;var rt=new RenderTexture(w,h,24);rt.Create();cam.targetTexture=rt;
            var safe=new Rect(10,22,w-20,h-50);app.OverrideViewport(w,h,safe);
            foreach(var loc in new[]{"vi","en","zh-Hans"}){
                app.Prefs.locale=loc;app.L.Locale=loc;app.Hud.Reflow();
                yield return null;yield return null;Canvas.ForceUpdateCanvases();var timer=app.Hud.Bounds((RectTransform)B("Field timer").transform);var result=app.Hud.Bounds((RectTransform)B("Field results").transform);
                int conflicts(Rect bounds)=>app.Hud.TouchRects.Count(x=>x.Overlaps(bounds));
                B("Field results").onClick.Invoke();yield return null;yield return null;Canvas.ForceUpdateCanvases();
                var panel=app.Hud.Bounds((RectTransform)B("Copy field report").transform.parent);
                bool inside=safe.Contains(panel.min)&&safe.Contains(panel.max-Vector2.one*.001f);
                rows.Add($"{(portrait?"P":"L")},{loc},{conflicts(timer)},{conflicts(result)},{inside}");
                if(loc=="vi"){
                    var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);var prior=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(w,h,TextureFormat.RGB24,false);
                    image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();File.WriteAllBytes(Path.Combine(dir,"summary-"+(portrait?"P":"L")+".png"),image.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.Destroy(image);
                }
                B("Close field report").onClick.Invoke();yield return null;
            }
            cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(rt);
        }File.WriteAllLines(Path.Combine(LinksFieldEditor.Root,"Reports/layout.csv"),rows);
    }
}
