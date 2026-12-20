using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VanTu.UX00R02B;

namespace VanTu.MP1 {
 [DefaultExecutionOrder(100)] public sealed class MP1Journey:MonoBehaviour {
  // Keep retired water/step clip fields for serialized compatibility; neither is played.
  const int Closed=-2,MapList=-1;
  public UXApp app;public AudioClip wind,water,bird,step,discovery,bellSound;
  public JourneyState State{get;private set;}public JourneyStore Store{get;private set;}public int Nearest{get;private set;}=-1;
  public bool PanelOpen=>panel!=Closed;public bool Initialized=>State!=null;
  public readonly Dictionary<string,Button> Buttons=new();public readonly List<Rect> HitRects=new();
  TempleExperience experience;
  MP1MapReader map;
  bool lastMap,mapSelection,nearbySelection;
  Canvas canvas;RectTransform root;int panel=Closed,layout=-1,lastNear=-3;string locale="";bool lastVisible,arrivalCard,lastEntrance;
  AudioSource breeze,bellVoice,birdVoice;float nextBird;int bellCount;bool focused=true,paused;
  internal bool AudioFocus=>focused&&!paused; // Read-only development diagnosis; does not alter the audio gate.
  Vector3[] birdPerches;
  int Language=>app.Prefs.locale=="en"?1:app.Prefs.locale=="zh-Hans"?2:0;
  string T(string vi,string en,string zh)=>Language==1?en:Language==2?zh:vi;
  public string Title(int index)=>JourneyPlaces.All[index].title[Language];
  void Start(){
   if(!app)app=GetComponent<UXApp>();
   experience=GetComponent<TempleExperience>();
   map=GetComponent<MP1MapReader>();
   string path=Path.Combine(Application.persistentDataPath,"MP1","journey.json");
#if UNITY_EDITOR
   string test=Environment.GetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH");if(!string.IsNullOrEmpty(test))path=test;
#endif
   var landscapes=new[]{GameObject.Find("MP1 | layered landscape"),GameObject.Find("MP1 | north garden continuation")};
   birdPerches=BirdPerches.Concat(landscapes.Where(g=>g).SelectMany(g=>g.GetComponentsInChildren<CapsuleCollider>()).Where(c=>c.name.StartsWith("World shade ")||c.name.StartsWith("North shade ")).Select(c=>c.transform.position+Vector3.up*(4.5f*c.transform.lossyScale.y))).ToArray();
   Store=new JourneyStore(path);State=Store.Load();app.ExtraUIHitTest=HitTest;app.InteractionCooldown=4.5f;
   var go=new GameObject("MP1 exploration",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=app.view;canvas.planeDistance=.25f;canvas.sortingOrder=50;root=go.GetComponent<RectTransform>();
   breeze=Audio("Garden breeze",wind,true);breeze.volume=0;breeze.Play();bellVoice=Audio("Bell response",bellSound,false);bellVoice.volume=.22f;Spatial(bellVoice,3,36);birdVoice=Audio("Garden birds",null,false);birdVoice.volume=.12f;Spatial(birdVoice,4,35);nextBird=Time.unscaledTime+12;Rebuild();
   if(app.bell){
    var tongue=app.bell.GetComponentInChildren<GalleryBellTongue>();
    bellVoice.transform.position=tongue&&tongue.strike?tongue.strike.transform.position:app.bell.position;
   }
  }
  AudioSource Audio(string name,AudioClip clip,bool loop){var g=new GameObject(name);g.transform.SetParent(transform,false);var a=g.AddComponent<AudioSource>();a.clip=clip;a.loop=loop;a.playOnAwake=false;a.spatialBlend=0;a.volume=.15f;return a;}
  static void Spatial(AudioSource source,float near,float far){source.spatialBlend=1;source.minDistance=near;source.maxDistance=far;source.rolloffMode=AudioRolloffMode.Linear;source.dopplerLevel=0;source.spread=45;}
  static readonly Vector3[] BirdPerches={new(-68,4,-4),new(48.1f,4.5f,-45.76f),new(44.1f,4,-42.6f),new(-67,4,-52)};
  public bool HitTest(Vector2 p)=>canvas&&!app.EntryGate&&!app.SettingsOpen&&canvas.gameObject.activeInHierarchy&&(PanelOpen||HitRects.Any(r=>r.Contains(p)));
  bool IsPublished(JourneyPoint place)=>place.published&&(place.kind!=ContentKind.Worship||experience&&experience.HasProductionSanctuary);
  bool AtEntrance=>experience&&TempleExperience.AtVisitEntrance(app.actor.transform.position);
  bool MapAvailable=>map&&map.CanRead;
  public void RefreshNearest(){Nearest=-1;float best=4.1f;var pos=app.actor.transform.position;
   for(int i=0;i<JourneyPlaces.All.Length;i++){var place=JourneyPlaces.All[i];if(!IsPublished(place))continue;var delta=place.position-pos;float d=new Vector2(delta.x,delta.z).magnitude;if(d<best&&Mathf.Abs(delta.y)<1.1f){best=d;Nearest=i;}}
   if(Nearest<0&&experience&&TempleExperience.AtVisitEntrance(pos))Nearest=JourneyPlaces.Index("gate");
  }
  void Update(){if(!Initialized||!app.Ready)return;RefreshNearest();
   if((app.EntryGate||app.SettingsOpen||app.ActivityOpen)&&PanelOpen)Close();
   bool visible=!app.EntryGate&&!app.SettingsOpen&&!app.ActivityOpen&&(app.Prefs.hud||PanelOpen);
   if(canvas)canvas.gameObject.SetActive(visible);
   if(layout!=app.LayoutGeneration||locale!=app.Prefs.locale||lastNear!=Nearest||lastVisible!=visible||lastEntrance!=AtEntrance||
      !PanelOpen&&lastMap!=MapAvailable)Rebuild();
   Sound();
  }
  void Sound(){
   var pos=app.actor.transform.position;
   bool play=State.sound&&AudioFocus&&!app.EntryGate;
   float dt=Time.unscaledDeltaTime;
   // Let the courtyard recede over the hall thresholds, even while the camera is outside.
   float edge=Mathf.Min(24-Mathf.Abs(pos.x),pos.z-25,50-pos.z);
   float enclosure=pos.y>3 ? Mathf.SmoothStep(0,1,Mathf.Clamp01(edge/4)) : 0;
   breeze.volume=Mathf.MoveTowards(breeze.volume,play?Mathf.Lerp(.07f,.015f,enclosure):0,dt*.15f);
   float birdGain=play ? .12f*(1-enclosure) : 0;
   birdVoice.volume=Mathf.MoveTowards(birdVoice.volume,birdGain,dt*.30f);
   if(birdGain==0&&birdVoice.volume==0&&birdVoice.isPlaying)birdVoice.Stop();
   if(!play){bellCount=app.InteractionCount;return;}
   // Owner review 08/11: omit footsteps during free temple visits.
   if(Time.unscaledTime>nextBird&&enclosure<.5f){nextBird=Time.unscaledTime+UnityEngine.Random.Range(14,26);var nearby=birdPerches.Where(p=>(p-app.view.transform.position).sqrMagnitude<32*32).ToArray();if(nearby.Length>0){birdVoice.transform.position=nearby[UnityEngine.Random.Range(0,nearby.Length)];birdVoice.pitch=UnityEngine.Random.Range(.96f,1.04f);birdVoice.PlayOneShot(bird);}}
   if(app.InteractionCount!=bellCount){bellCount=app.InteractionCount;bellVoice.Play();}
  }
  void OnApplicationFocus(bool value){focused=value;if(!value&&breeze){bellVoice.Stop();birdVoice.Stop();breeze.volume=0;}}
  void OnApplicationPause(bool value){paused=value;if(value){Save();if(breeze){bellVoice.Stop();birdVoice.Stop();breeze.volume=0;}}}
  void OnDestroy(){if(app){app.ExtraUIHitTest=null;app.InteractionCooldown=0;if(app.Ready&&app.ExplorationOpen)app.SetExplorationGate(false);}if(canvas)Destroy(canvas.gameObject);}
  void Save(){if(State!=null)Store.Save(State);}
  // Keep historical Editor helper signatures; retired checklist has no runtime UI or mutations.
  public void OpenJournal(){}
  public void Choose(int index){}
  public bool Record()=>false;
  public void OpenNearby(){RefreshNearest();if(Nearest<0||!State.guide||app.EntryGate||app.SettingsOpen||app.ActivityOpen||PanelOpen)return;
   arrivalCard=AtEntrance;nearbySelection=true;panel=Nearest;app.SetExplorationGate(true);Rebuild();}
  public void OpenMapPoint(int index){if(index<0||index>=JourneyPlaces.All.Length||!IsPublished(JourneyPlaces.All[index])||app.EntryGate||app.SettingsOpen||app.ActivityOpen||PanelOpen)return;panel=index;app.SetExplorationGate(true);Rebuild();}
  void OpenMap(){
   if(PanelOpen||!MapAvailable)return;
   panel=MapList;app.SetExplorationGate(true);Rebuild();
  }
  public void Close(){panel=Closed;arrivalCard=mapSelection=nearbySelection=false;app.SetExplorationGate(false);Rebuild();}
  public void Back(){
   if(!mapSelection){Close();return;}
   mapSelection=false;panel=MapList;Rebuild();
  }
  void StartLocalActivity(TempleExperience.Spot spot){
   if(!PanelOpen||panel<0||!nearbySelection||!experience||experience.InformationActivity(JourneyPlaces.All[panel].id)!=spot)return;
   Close();
   experience.BeginFromInformation(spot);
  }
  public string SoundSettingLabel=>T("Âm thanh môi trường","Ambient sound","环境声音")+": "+(State.sound?T("Bật","On","开"):T("Tắt","Off","关"));
  public string GuideSettingLabel=>T("Thông tin khi ở gần","Nearby information","附近地点提示")+": "+(State.guide?T("Bật","On","开"):T("Tắt","Off","关"));
  public void ToggleSound(){State.sound=!State.sound;if(!State.sound){bellVoice.Stop();birdVoice.Stop();breeze.volume=0;}Save();Rebuild();}
  public void ToggleGuide(){State.guide=!State.guide;Save();if(!State.guide&&PanelOpen)Close();else Rebuild();}
  RectTransform Rect(Transform parent,string name,UnityEngine.Rect r){var go=new GameObject(name,typeof(RectTransform));var rt=go.GetComponent<RectTransform>();rt.SetParent(parent,false);AdaptiveHud.Place(rt,r);return rt;}
  Image Box(Transform parent,UnityEngine.Rect r,Color color,bool hit=false){var rt=Rect(parent,"Surface",r);var im=rt.gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=hit;return im;}
  Text Text(Transform parent,UnityEngine.Rect r,string text,float size,TextAnchor align=TextAnchor.MiddleLeft){var rt=Rect(parent,"Text",r);var t=rt.gameObject.AddComponent<Text>();t.font=app.UIFont;t.fontSize=Mathf.RoundToInt(size);t.color=new Color(.94f,.92f,.85f);t.alignment=align;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;t.text=text;return t;}
  Button Button(Transform parent,UnityEngine.Rect r,string id,string label,Action callback,float size){var im=Box(parent,r,new Color(.18f,.31f,.26f,.97f),true);var button=im.gameObject.AddComponent<Button>();button.targetGraphic=im;button.onClick.AddListener(()=>callback());Text(im.transform,new UnityEngine.Rect(8,0,r.width-16,r.height),label,size,TextAnchor.MiddleCenter);Buttons[id]=button;return button;}
  void Rounded(Image im,float radius,float scale){im.sprite=UITheme.RoundSprite();im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=24/Mathf.Max(.1f,radius*scale);}
  string ArrivalControls(){
   string gesture=app.IsPortrait?
    T("Kéo ở phần dưới để đi, kéo phía trên để xoay góc nhìn.",
      "Drag near the bottom to walk and above it to look around.",
      "拖动屏幕下部行走，拖动上部转动视角。"):
    app.Prefs.layout==ControlLayout.Right?
    T("Kéo bên phải để đi, kéo bên trái để xoay góc nhìn.",
      "Drag on the right to walk and on the left to look around.",
      "拖动右侧行走，拖动左侧转动视角。"):
    T("Kéo bên trái để đi, kéo bên phải để xoay góc nhìn.",
      "Drag on the left to walk and on the right to look around.",
      "拖动左侧行走，拖动右侧转动视角。");
   return gesture+" "+T("Chụm hoặc tách hai ngón để thu phóng.","Pinch with two fingers to zoom.","双指捏合或张开可缩放。");
  }
  public void Rebuild(){if(!canvas)return;lastVisible=!app.EntryGate&&!app.SettingsOpen&&!app.ActivityOpen&&(app.Prefs.hud||PanelOpen);layout=app.LayoutGeneration;locale=app.Prefs.locale;lastNear=Nearest;lastEntrance=AtEntrance;lastMap=MapAvailable;Buttons.Clear();HitRects.Clear();
   foreach(Transform child in root){child.gameObject.SetActive(false);Destroy(child.gameObject);}
   float s=Mathf.Min(UITheme.ScaleFor(app),app.Usable.width/220f,app.Usable.height/180f);var a=app.Usable;
   if(!PanelOpen){
    if(!app.Prefs.hud||app.EntryGate||app.SettingsOpen||app.ActivityOpen)return;
    if(lastMap){
     var bounds=new UnityEngine.Rect(a.x,a.yMax-104*s,Mathf.Min(a.width,165*s),44*s);
     var mapButton=Button(root,bounds,"read-map",T("Đọc sơ đồ","Read map","查看导览图"),OpenMap,13*s);
     var surface=mapButton.GetComponent<Image>();surface.color=UITheme.Glass;Rounded(surface,16,s);HitRects.Add(bounds);
     return;
    }
    if(!State.guide||Nearest<0)return;
    string label="i · "+(lastEntrance?
      T("Bắt đầu tham quan","Start exploring","开始游览"):Title(Nearest));
    var measure=Text(root,new UnityEngine.Rect(0,0,1000,44*s),label,13*s);float width=Mathf.Min(a.width,measure.preferredWidth+28*s);Destroy(measure.gameObject);
    var near=new UnityEngine.Rect(a.x,a.yMax-104*s,width,44*s);
    var button=Button(root,near,"info",label,OpenNearby,13*s);var visual=button.GetComponent<Image>();visual.color=UITheme.Glass;Rounded(visual,16,s);HitRects.Add(near);
    return;
   }
   // Transparent dismiss surface consumes the closing tap without darkening the 3D scene.
   var dismiss=Box(root,new UnityEngine.Rect(0,0,app.Width,app.Height),Color.clear,true).gameObject.AddComponent<Button>();dismiss.onClick.AddListener(Close);Buttons["dismiss"]=dismiss;
   if(panel==MapList){BuildMap(a,s);return;}
   float widthSheet=Mathf.Min(a.width,620*s),pad=18*s;
   var sheet=Box(root,new UnityEngine.Rect(a.center.x-widthSheet/2,a.yMin,widthSheet,1),UITheme.Sheet,true);Rounded(sheet,18,s);sheet.name="Place information sheet";
   float headingWidth=widthSheet-pad-(mapSelection?104:62)*s;
   var heading=Text(sheet.transform,new UnityEngine.Rect(pad,0,headingWidth,1),
    arrivalCard?T("Tham quan Vân Tự","Visiting Vân Tự","游览云寺"):Title(panel),18*s);heading.fontStyle=FontStyle.Bold;
   float titleHeight=Mathf.Max(44*s,heading.preferredHeight+8*s);
   var viewport=Rect(sheet.transform,"Information body viewport",new UnityEngine.Rect(pad,pad,widthSheet-2*pad,1));viewport.gameObject.AddComponent<RectMask2D>();
   string description=JourneyPlaces.All[panel].body[Language];
   if(arrivalCard)description=ArrivalControls()+"\n\n"+description;
   var body=Text(viewport,new UnityEngine.Rect(0,0,widthSheet-2*pad,1),description,15*s,TextAnchor.UpperLeft);body.name="Place information text";
   var activity=nearbySelection&&experience?experience.InformationActivity(JourneyPlaces.All[panel].id):null;
   float bodyHeight=body.preferredHeight+3*s;
   float actionHeight=activity!=null?52*s:0;
   float maxHeight=a.height*(activity!=null?.50f:.46f);
   float height=Mathf.Min(maxHeight,titleHeight+bodyHeight+2*pad+actionHeight);
   float visibleBody=Mathf.Max(1,height-titleHeight-2*pad-actionHeight);
   AdaptiveHud.Place(sheet.rectTransform,new UnityEngine.Rect(a.center.x-widthSheet/2,a.yMin,widthSheet,height));
   AdaptiveHud.Place(heading.rectTransform,new UnityEngine.Rect(pad,height-pad-titleHeight,headingWidth,titleHeight));
   AdaptiveHud.Place(viewport,new UnityEngine.Rect(pad,pad+actionHeight,widthSheet-2*pad,visibleBody));
   var content=body.rectTransform;content.anchorMin=content.anchorMax=content.pivot=new Vector2(0,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=new Vector2(widthSheet-2*pad,bodyHeight);
   if(bodyHeight>visibleBody+.5f){var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;body.raycastTarget=true;}
   if(activity!=null){
    var action=Button(sheet.transform,new UnityEngine.Rect(pad,pad,widthSheet-2*pad,44*s),"local-activity",
     activity.label[Language],()=>StartLocalActivity(activity),14*s);
    Rounded(action.GetComponent<Image>(),10,s);
   }
   var close=Button(sheet.transform,new UnityEngine.Rect(widthSheet-pad-44*s,height-pad-titleHeight+(titleHeight-44*s)/2,44*s,44*s),"close","×",Close,24*s);close.GetComponent<Image>().color=Color.clear;
   if(mapSelection)Button(sheet.transform,new UnityEngine.Rect(widthSheet-pad-88*s,height-pad-titleHeight+(titleHeight-44*s)/2,44*s,44*s),
    "map-back","‹",Back,24*s).GetComponent<Image>().color=Color.clear;
  }
  void BuildMap(UnityEngine.Rect safe,float scale){
   var places=JourneyPlaces.All.Select((place,index)=>(place,index))
    .Where(item=>item.place.mapMarker&&IsPublished(item.place)).ToArray();
   int rows=(places.Length+1)/2;
   float s=Mathf.Min(scale,safe.height*.46f/(56+46*rows));
   float width=Mathf.Min(safe.width,500*s),height=(56+46*rows)*s;
   var sheet=Box(root,new UnityEngine.Rect(safe.center.x-width/2,safe.yMin,width,height),UITheme.Sheet,true);
   sheet.name="Physical map place sheet";
   Rounded(sheet,18,s);
   var heading=Text(sheet.transform,new UnityEngine.Rect(12*s,height-48*s,width-64*s,44*s),
    T("Sơ đồ tham quan","Temple map","寺院导览图"),18*s);
   heading.fontStyle=FontStyle.Bold;
   Button(sheet.transform,new UnityEngine.Rect(width-51*s,height-48*s,44*s,44*s),"close","×",Close,24*s)
    .GetComponent<Image>().color=Color.clear;
   float cell=(width-32*s)/2;
   for(int i=0;i<places.Length;i++){
    int index=places[i].index;
    var bounds=new UnityEngine.Rect((12+(i%2)*8)*s+(i%2)*cell,(10+(rows-1-i/2)*46)*s,cell,40*s);
    var button=Button(sheet.transform,bounds,"map-"+places[i].place.id,Title(index),()=>{mapSelection=true;panel=index;Rebuild();},14*s);
    Rounded(button.GetComponent<Image>(),10,s);
   }
  }
 }
}
