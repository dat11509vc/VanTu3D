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
[InitializeOnLoad] public static class SiteFieldVisit {
    const string Key="g1-v14-field-run";static string Tag=>SessionState.GetString(Key,"");static IEnumerator task;static int frame;static double end;
    static SiteFieldVisit(){EditorApplication.update+=Tick;}
    static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
    public static void Run()=>Start("record",SiteFieldEditor.Main);public static void Restore()=>Start("restore",SiteFieldEditor.Main);
    static void Done(int rc){SessionState.EraseString(Key);EditorApplication.Exit(rc);}
    static void Tick(){if(Tag==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+140;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}
        catch(Exception ex){Debug.LogException(ex);Done(5);}}
    static IEnumerator Go(UXApp app){
        for(int j=0;j<15;j++)yield return null;
        var rec=UnityEngine.Object.FindAnyObjectByType<SiteWalkRecorder>();var rows=new List<string>();void Check(bool ok,string msg){if(!ok)throw new Exception(msg);rows.Add(msg);}
        UnityEngine.UI.Button Button(string name)=>app.Hud.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(o=>o.name==name);
        string Label(string name)=>Button(name).GetComponentInChildren<UnityEngine.UI.Text>().text;
        if(Tag=="restore"){Check(rec.LastResult!=null&&rec.LastResult.Contains("RECORDED"),"Previous result restored after restarting Play Mode");File.WriteAllLines(Path.Combine(SiteFieldEditor.Root,"Reports/restore.txt"),rows);yield break;}
        Check(GameObject.Find("G1 | Tam quan MP1")!=null,"approved G1 present in diagnostic scene");var timer=Button("Field timer");var pt=RectTransformUtility.WorldToScreenPoint(app.view,timer.transform.TransformPoint(timer.GetComponent<RectTransform>().rect.center));
        Check(app.Hud.HitTest(pt),"timer claims its touch target");app.Router.Begin(72,pt);Check(app.Router.Role(72)==PointerRole.UI&&app.Router.MoveId!=72&&app.Router.LookId!=72,"timer is excluded from navigation");app.Router.End(72,pt,true);app.TestMode=true;
        string prior=app.Prefs.locale;
        foreach(var (locale,expected) in new[]{("vi","Đo 60 s"),("en","Record 60 s"),("zh-Hans","记录 60 秒")}){app.Prefs.locale=locale;yield return null;yield return null;Check(Label("Field timer")==expected,"label "+locale);}
        app.Prefs.locale=prior;timer.onClick.Invoke();yield return null;yield return null;Check(rec.Running,"record button starts timer");
        app.OpenSettings();yield return null;yield return null;Check(!rec.Running&&rec.LastResult.Contains("INCOMPLETE / settings-open"),"opening settings saves partial report");app.CloseSettings();yield return null;yield return null;
        timer.onClick.Invoke();yield return null;int id=98;var origin=app.MoveRegion.center;Check(!app.Hud.HitTest(origin),"joystick start free");
        app.Follow.Yaw=0;app.Router.Begin(id,origin);app.Router.Drag(id,origin+Vector2.up*app.Router.Radius);app.Router.Flush();Check(app.Router.MoveId==id,"accepted live pointer routing");bool reached=false;
        while(rec.Running){if(!reached&&app.actor.transform.position.z>=24){reached=true;app.Router.Drag(id,origin+Vector2.down*app.Router.Radius);app.Router.Flush();}yield return null;}
        app.Router.End(id,origin,true);Check(rec.State=="recorded"&&rec.LastResult.Contains("RECORDED / window-ended"),"complete sixty-second window");
        Check(reached,"native motor reached hall entrance");Check(File.Exists(Path.Combine(rec.LastFolder,"frames.csv")),"raw frames persisted");
        Button("Field results").onClick.Invoke();yield return null;yield return null;Check(Button("Copy field report").isActiveAndEnabled,"summary and copy control visible");Button("Close field report").onClick.Invoke();
        File.WriteAllLines(Path.Combine(SiteFieldEditor.Root,"Reports/visit.txt"),rows);
    }
}
