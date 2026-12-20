using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace VanTu.UX00R02B {
 public sealed class AdaptiveHud {
  float S=>app.SettingsOpen?Mathf.Min(UITheme.ScaleFor(app),app.Safe.height/(app.IsPortrait?435:324),app.Safe.width/(app.IsPortrait?298:410)):UITheme.ScaleFor(app);readonly UXApp app;readonly Canvas canvas;readonly RectTransform portrait,landscape,modal,utility,joystick;
  readonly Image stickBase,stickKnob;readonly List<Rect> uiRects=new();
  public readonly Dictionary<string,Button> Buttons=new();public readonly List<Text> Texts=new();readonly List<Rect> touchRects=new();public List<Rect> TouchRects{get{var result=new List<Rect>(touchRects);foreach(var rt in anchoredButtons)if(rt&&rt.gameObject.activeInHierarchy)result.Add(Bounds(rt));return result;}}
  public Rect DockRect,SettingsPanelRect;public RectTransform TopCluster,SafeActionFrame;readonly List<RectTransform> anchoredButtons=new();public RectTransform Root=>canvas.GetComponent<RectTransform>();
  public string SettingsPage="home";public ScrollRect SettingsScroll;public bool InteractionVisible=>contextDesired;
  public bool ContextAcceptsInput=>contextDesired&&contextAlpha>.12f;public float ContextAlpha=>contextAlpha;
  public bool JoystickVisible=>joystick.gameObject.activeInHierarchy;
  Button interact;CanvasGroup contextGroup;RectTransform contextVisual;Rect interactionRect;bool contextDesired,contextHit;float contextAlpha,lastAnimationTime;
  public AdaptiveHud(UXApp owner){app=owner;var go=new GameObject("R02 original adaptive UI",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=app.view;canvas.planeDistance=.3f;canvas.sortingOrder=30;canvas.pixelPerfect=true;
   portrait=Group("Portrait thumb composition");landscape=Group("Landscape dual-hand composition");modal=Group("Adaptive settings");utility=Group("HUD recovery");joystick=Group("Floating joystick visual");
   stickBase=ImageAt(joystick,new Rect(0,0,1,1),new Color(.45f,.72f,.63f,.14f),false,38);stickKnob=ImageAt(joystick,new Rect(0,0,1,1),new Color(.75f,.84f,.71f,.78f),false,20);
  }
  RectTransform Group(string name){var g=new GameObject(name,typeof(RectTransform));var r=g.GetComponent<RectTransform>();r.SetParent(Root,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
  void Clear(RectTransform group){foreach(Transform c in group){c.gameObject.SetActive(false);UnityEngine.Object.Destroy(c.gameObject);}}
  RectTransform RectAt(Transform parent,string name,Rect r){var go=new GameObject(name,typeof(RectTransform));var rt=go.GetComponent<RectTransform>();rt.SetParent(parent,false);Place(rt,r);return rt;}
  public static void Place(RectTransform rt,Rect r){rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.zero;rt.anchoredPosition=r.position;rt.sizeDelta=r.size;}
  Image ImageAt(Transform parent,Rect r,Color color,bool hit=false,float radius=0){var rt=RectAt(parent,"Original UI surface",r);var image=rt.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=hit;if(radius>0){image.sprite=UITheme.RoundSprite();image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=24/Mathf.Max(.1f,radius*S);}return image;}
  void Icon(Transform parent,Rect r,UIIcon icon,Color color){var im=ImageAt(parent,r,color);im.sprite=VectorIcons.Get(icon);im.preserveAspect=true;}
  Text Label(Transform p,Rect r,string text,int size=14,Color? color=null,TextAnchor align=TextAnchor.MiddleLeft,bool bold=false){var rt=RectAt(p,"Localized UI text",r);var t=rt.gameObject.AddComponent<Text>();t.font=app.UIFont;t.fontSize=Mathf.RoundToInt(size*S);t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;t.color=color??UITheme.Ink;t.alignment=align;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;t.text=text;Texts.Add(t);return t;}
  Button Register(Transform parent,Rect r,string id,Action action){var im=ImageAt(parent,r,Color.clear,true);var b=im.gameObject.AddComponent<Button>();b.onClick.AddListener(()=>action());b.gameObject.name=app.L.T(id);Buttons[id]=b;uiRects.Add(r);touchRects.Add(r);return b;}
  void Feedback(Button button,Image visual){button.targetGraphic=visual;var c=button.colors;c.normalColor=Color.white;c.highlightedColor=new Color(1.12f,1.12f,1.12f,1);c.pressedColor=new Color(.67f,.86f,.77f,1);c.selectedColor=Color.white;c.disabledColor=new Color(.65f,.65f,.65f,.35f);c.fadeDuration=.09f;button.colors=c;
   var rt=visual.rectTransform;var position=rt.anchoredPosition;rt.pivot=Vector2.one*.5f;rt.anchoredPosition=position+rt.sizeDelta*.5f;button.gameObject.AddComponent<UIFeedback>().Visual=rt;
  }
  Button IconButton(Transform parent,Rect rect,string id,UIIcon glyph,Action action,bool selected=false){float s=S;var b=Register(parent,rect,id,action);var visual=ImageAt(b.transform,new Rect((rect.width-44*s)/2,(rect.height-44*s)/2,44*s,44*s),selected?new Color(.57f,.76f,.64f,.60f):new Color(.59f,.69f,.62f,.24f),false,22);ImageAt(visual.transform,new Rect(1*s,1*s,42*s,42*s),selected?new Color(.12f,.25f,.21f,.96f):UITheme.Glass,false,21);Icon(visual.transform,new Rect(11*s,11*s,22*s,22*s),glyph,selected?UITheme.Brass:UITheme.Ink);Feedback(b,visual);return b;}
  Button Pill(Transform parent,Rect r,string id,string label,Action action,bool selected=false){float s=S;var b=Register(parent,r,id,action);var visual=ImageAt(b.transform,new Rect(0,2*s,r.width,r.height-4*s),selected?new Color(.36f,.61f,.52f,.40f):new Color(.30f,.38f,.33f,.16f),false,13);Label(visual.transform,new Rect(5*s,0,r.width-10*s,r.height-4*s),label,13,selected?UITheme.Ink:UITheme.Muted,TextAnchor.MiddleCenter,selected);Feedback(b,visual);return b;}
  public Rect Bounds(RectTransform rt){var corners=new Vector3[4];rt.GetWorldCorners(corners);var lo=(Vector2)Root.InverseTransformPoint(corners[0])-Root.rect.min;var hi=(Vector2)Root.InverseTransformPoint(corners[2])-Root.rect.min;return Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);}
  public bool HitTest(Vector2 p){if(app.ExtraUIHitTest?.Invoke(p)==true)return true;foreach(var rt in anchoredButtons)if(rt&&rt.gameObject.activeInHierarchy&&Bounds(rt).Contains(p))return true;if(ContextAcceptsInput&&interactionRect.Contains(p))return true;foreach(var rect in uiRects)if(rect.Contains(p))return true;if(!app.TestMode&&EventSystem.current){var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=p},hits);return hits.Count>0;}return false;}
  public void Reflow(){TopCluster=null;SafeActionFrame=null;anchoredButtons.Clear();interact=null;contextGroup=null;contextDesired=contextHit=false;contextAlpha=0;lastAnimationTime=Time.unscaledTime;SettingsScroll=null;
   Clear(portrait);Clear(landscape);Clear(modal);Clear(utility);Buttons.Clear();Texts.Clear();touchRects.Clear();uiRects.Clear();
   portrait.gameObject.SetActive(app.IsPortrait&&app.Prefs.hud&&!app.SettingsOpen);landscape.gameObject.SetActive(!app.IsPortrait&&app.Prefs.hud&&!app.SettingsOpen);modal.gameObject.SetActive(app.SettingsOpen);utility.gameObject.SetActive(!app.Prefs.hud&&!app.SettingsOpen);
   if(app.Prefs.hud&&!app.SettingsOpen){if(app.IsPortrait)BuildPortrait();else BuildLandscape();}
   else if(!app.SettingsOpen){float s=S;var a=app.Usable;IconButton(utility,new Rect(app.IsPortrait||app.Prefs.layout==ControlLayout.Right?a.xMax-48*s:a.x,a.y,48*s,48*s),"show_hud",UIIcon.Eye,app.ToggleHud);}
   if(app.SettingsOpen)BuildSettings();RefreshDynamic();Canvas.ForceUpdateCanvases();
  }
  void Brand(Transform parent,float x){float s=S;var a=app.Usable;ImageAt(parent,new Rect(x,a.yMax-29*s,3*s,18*s),UITheme.Brass,false,1.5f);Label(parent,new Rect(x+12*s,a.yMax-35*s,122*s,30*s),app.L.T("project"),15,UITheme.Ink,TextAnchor.MiddleLeft,true);}
  void TopRightActions(Transform parent){float s=S,hit=UITheme.Touch*s,gap=UITheme.Gap*s;var a=app.Usable;
   SafeActionFrame=RectAt(parent,"HUD safe action frame",a);SafeActionFrame.anchorMin=new Vector2(a.xMin/app.Width,a.yMin/app.Height);SafeActionFrame.anchorMax=new Vector2(a.xMax/app.Width,a.yMax/app.Height);SafeActionFrame.offsetMin=SafeActionFrame.offsetMax=Vector2.zero;
   bool vertical=a.width<2*hit+gap+16*s;float w=vertical?hit:2*hit+gap,h=vertical?2*hit+gap:hit;
   TopCluster=RectAt(SafeActionFrame,"HUD top-right actions",new Rect(0,0,w,h));TopCluster.anchorMin=TopCluster.anchorMax=Vector2.one;TopCluster.pivot=Vector2.one;TopCluster.anchoredPosition=Vector2.zero;
   var moveRect=vertical?new Rect(0,hit+gap,hit,hit):new Rect(0,0,hit,hit);var settingsRect=vertical?new Rect(0,0,hit,hit):new Rect(hit+gap,0,hit,hit);
   var observe=IconButton(TopCluster,moveRect,"observe",app.Observe?UIIcon.Eye:UIIcon.Walk,app.ToggleObserve,app.Observe);AnchorAction(observe,moveRect,w,h,"HUD.Observe");
   var settings=IconButton(TopCluster,settingsRect,"settings",UIIcon.Gear,app.OpenSettings);AnchorAction(settings,settingsRect,w,h,"HUD.Settings");
  }
  void AnchorAction(Button button,Rect rect,float parentW,float parentH,string identity){uiRects.RemoveAt(uiRects.Count-1);touchRects.RemoveAt(touchRects.Count-1);button.gameObject.name=identity;var rt=button.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one;rt.anchoredPosition=new Vector2(rect.xMax-parentW,rect.yMax-parentH);rt.sizeDelta=rect.size;anchoredButtons.Add(rt);}
  void BuildPortrait(){float s=S;var a=app.Usable;if(a.width>260*s)Brand(portrait,a.x+4*s);TopRightActions(portrait);
   float y=Mathf.Min(a.yMax-74*s,app.MoveRegion.yMax+10*s);float x=a.xMax-104*s;BuildContext(portrait,new Rect(x,y,104*s,72*s));}
  void BuildLandscape(){float s=S;var a=app.Usable;if(a.width>260*s)Brand(landscape,a.x+4*s);TopRightActions(landscape);float x=app.Prefs.layout==ControlLayout.Right?a.x:a.xMax-104*s;BuildContext(landscape,new Rect(x,a.y+12*s,104*s,72*s));}
  void BuildContext(Transform parent,Rect r){float s=S;interactionRect=DockRect=r;interact=Register(parent,r,"interact",app.Interact);uiRects.RemoveAt(uiRects.Count-1);touchRects.RemoveAt(touchRects.Count-1);contextGroup=interact.gameObject.AddComponent<CanvasGroup>();contextGroup.alpha=0;contextGroup.blocksRaycasts=false;contextGroup.interactable=false;
   contextVisual=RectAt(interact.transform,"Animated context presentation",new Rect(0,0,r.width,r.height));contextVisual.pivot=Vector2.one*.5f;contextVisual.anchoredPosition=r.size*.5f;
   var disc=ImageAt(contextVisual,new Rect((r.width-46*s)/2,23*s,46*s,46*s),new Color(.65f,.56f,.35f,.40f),false,23);ImageAt(disc.transform,new Rect(s,s,44*s,44*s),UITheme.Glass,false,22);Icon(disc.transform,new Rect(11*s,11*s,24*s,24*s),UIIcon.Bell,UITheme.Brass);
   var label=Label(contextVisual,new Rect(0,0,r.width,23*s),app.L.T("interact"),12,UITheme.Ink,TextAnchor.MiddleCenter);label.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.65f);Feedback(interact,disc);interact.gameObject.SetActive(false);
  }
  void Section(Transform parent,float width,float top,string key,UIIcon icon){float s=S;Icon(parent,new Rect(0,top-23*s,18*s,18*s),icon,UITheme.Brass);Label(parent,new Rect(28*s,top-28*s,width-28*s,27*s),app.L.T(key),14,UITheme.Ink,TextAnchor.MiddleLeft,true);}
  void Segments(Transform parent,float y,float width,string[] ids,string[] keys,Action<int> action,int selected){float s=S,gap=4*s,w=(width-gap*(keys.Length-1))/keys.Length;ImageAt(parent,new Rect(0,y,width,48*s),new Color(.01f,.04f,.035f,.28f),false,15);for(int i=0;i<keys.Length;i++){int index=i;Pill(parent,new Rect(i*(w+gap),y,w,48*s),ids[i],app.L.T(keys[i]),()=>action(index),i==selected);}}
  void Adjustment(Transform parent,float x,float top,float width,string key,bool move){
   float s=S,initial=move?app.Prefs.movementSpeed:app.Prefs.lookSensitivity;
   float min=move?3.2f:.5f,max=move?6.4f:2f;
   var row=RectAt(parent,key,new Rect(x,top-81*s,width,81*s));
   Label(row,new Rect(0,51*s,width-70*s,27*s),app.L.T(key),14,UITheme.Ink,TextAnchor.MiddleLeft,true);
   var number=Label(row,new Rect(width-70*s,51*s,70*s,27*s),"",13,UITheme.Jade,TextAnchor.MiddleRight,true);
   var rail=RectAt(row,"Rail "+key,new Rect(21*s,22*s,width-42*s,4*s));
   ImageAt(rail,new Rect(0,0,rail.sizeDelta.x,4*s),UITheme.Line,false,2);
   var fill=ImageAt(rail,new Rect(0,0,1,4*s),UITheme.Jade,false,2);
   var handle=ImageAt(rail,new Rect(0,-20*s,44*s,44*s),Color.clear,true);handle.name="Thumb "+key;
   ImageAt(handle.transform,new Rect(10*s,10*s,24*s,24*s),UITheme.Jade,false,12);
   ImageAt(handle.transform,new Rect(15*s,15*s,14*s,14*s),UITheme.Glass,false,7);
   var drag=handle.gameObject.AddComponent<ThumbDrag>();drag.rail=rail;drag.scroll=SettingsScroll;
   drag.min=min;drag.max=max;drag.value=initial;drag.slop=5*s;
   drag.Preview=v=>{
       float dx=rail.sizeDelta.x*Mathf.InverseLerp(min,max,v);
       handle.rectTransform.anchoredPosition=new Vector2(dx-22*s,-20*s);fill.rectTransform.sizeDelta=new Vector2(dx,4*s);
       number.text=app.L.T(move?"speed_only":"gain_only",v);
   };
   drag.Commit=v=>app.ChangeSensitivity(move,v);drag.Preview(initial);
  }
  void BuildSettings(){
   float s=S;var safe=app.Safe;bool p=app.IsPortrait;
   uiRects.Clear();touchRects.Clear();
   ImageAt(modal,new Rect(0,0,app.Width,app.Height),new Color(.01f,.025f,.022f,.45f),true);
   uiRects.Add(new Rect(0,0,app.Width,app.Height));
   float w=p?app.Usable.width:Mathf.Min(656*s,safe.width-24*s);
   float h=p?Mathf.Min(556*s,app.Usable.height*.84f):Mathf.Min(370*s,safe.height-24*s);
   float x=safe.center.x-w/2,y=p?app.Usable.yMin:safe.center.y-h/2;
   SettingsPanelRect=new Rect(x,y,w,h);
   ImageAt(modal,SettingsPanelRect,new Color(.31f,.43f,.37f,.98f),true,p?24:20);
   var panel=ImageAt(modal,new Rect(x+s,y+s,w-2*s,h-2*s),UITheme.Sheet,true,p?24:20).rectTransform;panel.name="Settings sheet";
   float pad=20*s,inner=w-2*pad-2*s;
   Label(panel,new Rect(pad,h-56*s,w-90*s,40*s),app.L.T("settings"),23,UITheme.Ink,TextAnchor.MiddleLeft,true);
   IconButton(panel,new Rect(w-61*s,h-61*s,48*s,48*s),"close_icon",UIIcon.Close,app.CloseSettings);
   ImageAt(panel,new Rect(pad,h-65*s,inner,s),UITheme.Line);
   float viewportH=h-128*s;
   var viewport=RectAt(panel,"Settings viewport",new Rect(pad,58*s,inner,viewportH));
   viewport.gameObject.AddComponent<RectMask2D>();ImageAt(viewport,new Rect(0,0,inner,viewportH),Color.clear,true);
   bool wide=!p && inner>=460*s;
   var info=app.GetComponent<VanTu.MP1.MP1Journey>();bool hasInfo=info&&info.Initialized;float extra=hasInfo?104*s:0;
   var creation=app.GetComponent<VanTu.MP1.CharacterCreation>();
   bool canEdit=creation&&creation.CanEdit;
   float profileRow=canEdit?50*s:0;
   float total=(wide?234*s:(p?392:469)*s)+extra+profileRow;
   var content=RectAt(viewport,"Settings choices",new Rect(0,0,inner,total));content.anchorMin=content.anchorMax=new Vector2(0,1);content.pivot=new Vector2(0,1);content.anchoredPosition=Vector2.zero;
   SettingsScroll=viewport.gameObject.AddComponent<ScrollRect>();SettingsScroll.viewport=viewport;SettingsScroll.content=content;
   SettingsScroll.horizontal=false;SettingsScroll.vertical=true;SettingsScroll.movementType=ScrollRect.MovementType.Clamped;
   float col=wide?(inner-34*s)/2:inner;
   void Choice(float top,string key,UIIcon icon,string[] ids,string[] labels,Action<int> select,int selected){
       Icon(content,new Rect(0,top-21*s,16*s,16*s),icon,UITheme.Brass);
       Label(content,new Rect(23*s,top-25*s,col-23*s,25*s),app.L.T(key),14,UITheme.Ink,TextAnchor.MiddleLeft,true);
       Segments(content,top-73*s,col,ids,labels,select,selected);
   }
   float t=total;
   Choice(t,"language",UIIcon.Globe,new[]{"locale_vi","locale_en","locale_zh"},new[]{"language_vi","language_en","language_zh"},i=>app.ChangeLocale(new[]{"vi","en","zh-Hans"}[i]),Array.IndexOf(new[]{"vi","en","zh-Hans"},app.Prefs.locale));t-=78*s;
   if(!p){Choice(t,"control_layout",UIIcon.Sliders,new[]{"layout_left","layout_right"},new[]{"left","right"},i=>app.ChangeLayout((ControlLayout)i),(int)app.Prefs.layout);t-=78*s;}
   Choice(t,"orientation",UIIcon.Rotate,new[]{"rotation_auto","rotation_portrait","rotation_landscape"},new[]{"auto","portrait","landscape"},i=>app.ChangeRotation((RotationMode)i),(int)app.Prefs.rotation);
   float controlsTop=wide?total:t-81*s;float xx=wide?col+34*s:0;
   if(wide)ImageAt(content,new Rect(col+16*s,8*s,s,total-16*s),UITheme.Line);
   Adjustment(content,xx,controlsTop,col,"movement_speed",true);
   Adjustment(content,xx,controlsTop-98*s,col,"look_sensitivity",false);
   Pill(content,new Rect(xx,(wide?4*s:2*s)+extra+profileRow,col,44*s),"hide_hud",app.L.T(app.Prefs.hud?"hide_hud":"show_hud"),app.ToggleHud);
   if(hasInfo){
    void ToggleInfo(Action action){float position=SettingsScroll.verticalNormalizedPosition;action();Reflow();SettingsScroll.verticalNormalizedPosition=position;}
    Pill(content,new Rect(0,54*s+profileRow,inner,44*s),"ambient_sound",info.SoundSettingLabel,()=>ToggleInfo(info.ToggleSound),info.State.sound);
    Pill(content,new Rect(0,4*s+profileRow,inner,44*s),"nearby_info",info.GuideSettingLabel,()=>ToggleInfo(info.ToggleGuide),info.State.guide);
   }
   if(canEdit){
    string edit=app.Prefs.locale=="en"?"Edit visitor":app.Prefs.locale=="zh-Hans"?"编辑角色":"Chỉnh nhân vật";
    Pill(content,new Rect(0,4*s,inner,44*s),"edit_visitor",edit,creation.OpenEditor);
   }
   ImageAt(panel,new Rect(pad,54*s,inner,s),UITheme.Line);
   Label(panel,new Rect(pad,10*s,inner-110*s,34*s),app.L.T("saved_locally"),11,UITheme.Muted);
   Pill(panel,new Rect(w-pad-92*s,5*s,92*s,44*s),"close",app.L.T("close"),app.CloseSettings,true);
   SettingsScroll.verticalNormalizedPosition=1;
  }

  public void RefreshDynamic(){float now=Time.unscaledTime,dt=Mathf.Clamp(now-lastAnimationTime,0,.05f);lastAnimationTime=now;contextDesired=interact&&app.NearBell&&!app.SettingsOpen&&app.Prefs.hud;
   if(interact){contextAlpha=Mathf.MoveTowards(contextAlpha,contextDesired?1:0,dt/(contextDesired?.16f:.12f));bool visible=contextDesired||contextAlpha>.001f;interact.gameObject.SetActive(visible);contextGroup.alpha=contextAlpha;contextGroup.blocksRaycasts=ContextAcceptsInput;contextGroup.interactable=interact.interactable=ContextAcceptsInput&&app.InteractionReady;contextVisual.localScale=Vector3.one*Mathf.Lerp(.93f,1,contextAlpha);if(contextHit!=ContextAcceptsInput){if(ContextAcceptsInput)touchRects.Add(interactionRect);else touchRects.Remove(interactionRect);contextHit=ContextAcceptsInput;}}
   bool stick=app.Router.MoveId!=-999&&app.Prefs.hud&&!app.SettingsOpen;joystick.gameObject.SetActive(stick);if(stick){var origin=app.Router.Origin;var safe=app.Safe;
       float r=Mathf.Min(app.Router.Radius,Mathf.Min(Mathf.Min(origin.x-safe.xMin,safe.xMax-origin.x),Mathf.Min(origin.y-safe.yMin,safe.yMax-origin.y))-1);
       r=Mathf.Max(1,r);stickBase.pixelsPerUnitMultiplier=24/Mathf.Max(.1f,r);Place(stickBase.rectTransform,new Rect(app.Router.Origin-Vector2.one*r,Vector2.one*r*2));float k=r*.33f;stickKnob.pixelsPerUnitMultiplier=24/Mathf.Max(.1f,k);Place(stickKnob.rectTransform,new Rect(origin+(app.Router.Knob-origin)*((r-k)/app.Router.Radius)-Vector2.one*k,Vector2.one*k*2));}joystick.SetAsFirstSibling();
  }
 }
}
