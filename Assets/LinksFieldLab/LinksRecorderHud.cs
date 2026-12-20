using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VanTu.UX00R02B;

public sealed class LinksRecorderHud:MonoBehaviour{
    public TextAsset words;
    UXApp app;LinksWalkRecorder rec;Button start,report,copy,close;Text output;
    RectTransform panel;bool expanded;string last="",copied="";
    readonly Dictionary<string,string[]> entries=new();
    void Start(){
        app=FindAnyObjectByType<UXApp>();rec=GetComponent<LinksWalkRecorder>();
        foreach(var row in words.text.TrimStart('\uFEFF').Split('\n')){var cells=row.TrimEnd('\r').Split('|');if(cells.Length==4)entries[cells[0]]=cells;}
        start=Make("Field timer",app.Hud.Root,()=>{expanded=false;copied="";if(rec.Running)rec.Finish("manual-stop");else rec.Begin();});
        report=Make("Field results",app.Hud.Root,()=>{expanded=!expanded;copied="";last="";});
        var box=new GameObject("Local field summary",typeof(RectTransform),typeof(Image));panel=(RectTransform)box.transform;panel.SetParent(app.Hud.Root,false);panel.GetComponent<Image>().color=new Color(.085f,.13f,.108f,.98f);
        output=Label(panel,"Readout");output.alignment=TextAnchor.UpperLeft;output.resizeTextForBestFit=true;output.resizeTextMinSize=8;output.resizeTextMaxSize=26;
        copy=Make("Copy field report",panel,()=>{if(rec.LastResult!=null){GUIUtility.systemCopyBuffer=rec.LastResult;copied=rec.LastResult;last="";}});close=Make("Close field report",panel,()=>{expanded=false;last="";});Layout();
    }
    static Text Label(Transform parent,string name){
        var o=new GameObject(name,typeof(RectTransform),typeof(Text));o.transform.SetParent(parent,false);var t=o.GetComponent<Text>();t.raycastTarget=false;t.color=new Color(.96f,.95f,.88f);t.alignment=TextAnchor.MiddleCenter;
        var rt=t.rectTransform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=Vector2.zero;rt.offsetMax=Vector2.zero;return t;
    }
    Button Make(string name,Transform parent,UnityEngine.Events.UnityAction click){
        var o=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));o.transform.SetParent(parent,false);var g=o.GetComponent<Image>();g.color=new Color(.13f,.22f,.18f,.96f);var b=o.GetComponent<Button>();b.targetGraphic=g;b.onClick.AddListener(click);var t=Label(b.transform,"Label");t.font=app.UIFont;return b;
    }
    static void Place(RectTransform rt,float x,float y,float w,float h){
        rt.anchorMin=rt.anchorMax=Vector2.zero;rt.pivot=new Vector2(.5f,1);rt.anchoredPosition=new(x,y);rt.sizeDelta=new(w,h);
    }
    string Tr(string key){int i=app.Prefs.locale=="en"?2:app.Prefs.locale=="zh-Hans"?3:1;return entries[key][i];}
    void LateUpdate(){if(start)Layout();}
    void Layout(){
        bool on=app.Prefs.hud&&!app.SettingsOpen;if(!on)expanded=false;
        int sec=rec.Remaining;var rect=app.Usable;
        // Reflow on actual safe-area/layout changes, and refresh timer text only once per second.
        if(last==rec.State&&lastGen==app.LayoutGeneration&&lastLocale==app.Prefs.locale&&lastExpanded==expanded&&lastOn==on&&(!rec.Running||lastSec==sec))return;
        last=rec.State;lastGen=app.LayoutGeneration;lastLocale=app.Prefs.locale;lastExpanded=expanded;lastOn=on;lastSec=sec;
        bool ready=rec.LastResult!=null&&!rec.Running;start.gameObject.SetActive(on);report.gameObject.SetActive(on&&ready);panel.gameObject.SetActive(on&&expanded&&ready);
        float s=app.Scale;float width=Mathf.Min(rect.width*.44f,104*s),h=42*s,cy=rect.yMax-(rect.width<380*s?48*s:0);
        Place((RectTransform)start.transform,rect.center.x-(ready?width*.51f:0),cy,width,h);Place((RectTransform)report.transform,rect.center.x+width*.51f,cy,width,h);
        Set(start,rec.Running?Tr("stop")+" "+sec:rec.State=="write-error"?Tr("retry"):Tr("start"),s);Set(report,Tr("result"),s);
        if(!expanded||!ready)return;
        float w=Mathf.Min(rect.width,440*s),height=Mathf.Min(cy-rect.yMin-h-8*s,315*s);Place(panel,rect.center.x,cy-h-3*s,w,height);
        output.font=app.UIFont;output.text=rec.LastResult;output.rectTransform.offsetMin=new(10*s,h+8*s);output.rectTransform.offsetMax=new(-10*s,-8*s);
        Place((RectTransform)copy.transform,w*.30f,h+4*s,w*.51f,h);Place((RectTransform)close.transform,w*.76f,h+4*s,w*.39f,h);
        Set(copy,copied==rec.LastResult?Tr("copied"):Tr("copy"),s);Set(close,Tr("close"),s);
    }
    int lastGen=-1,lastSec=-1;string lastLocale;bool lastExpanded,lastOn;
    static void Set(Button b,string label,float s){var t=b.GetComponentInChildren<Text>(true);t.fontSize=Mathf.RoundToInt(14*s);t.text=label;}
}
