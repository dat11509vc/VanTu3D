using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase=UnityEngine.InputSystem.TouchPhase;
namespace VanTu.UX00R02B {
 public sealed class UXApp:MonoBehaviour {
  public CharacterController actor;public Camera view;public Transform bell;public TextAsset[] locales;public RenderPipelineAsset proofPipeline;
  public Preferences Prefs;public SettingsStore Store;public Localizer L;public IAvatarMotor Motor;public FollowCamera Follow;public PointerRouter Router;public AdaptiveHud Hud;
  public Rect Usable,Safe,MoveRegion;public float Scale;public int Width,Height;public bool IsPortrait,Observe,SettingsOpen,TestMode;public int InteractionCount;public string FontFamily;public Font UIFont;public int LayoutGeneration,MissingGlyphCount;public bool Ready;
  int fixtureW,fixtureH;Rect fixtureSafe;bool hasFixture;float bellPulse;RenderPipelineAsset previousPipeline;int previousFPS;Rect lastSafe;int lastW,lastH;ScreenOrientation lastOrientation;
  bool interactionAvailable, entryGate;
  readonly HashSet<int> activeTouchIds=new();
  readonly VanTu.MP1.TempleAndroidBack androidBack=new();
  public bool EntryGate=>entryGate;
  public bool ExplorationOpen{get;private set;}
  public bool ActivityOpen{get;private set;}
  public void SetActivityGate(bool open){
   if(ActivityOpen==open)return;
   CancelWorldInput("temple_activity");Motor.HardStop();ActivityOpen=open;
   Hud.Root.gameObject.SetActive(!(entryGate||ExplorationOpen||ActivityOpen));
  }
  public Func<Vector2,bool> ExtraUIHitTest;
  public event Func<Vector2,bool> ExtraWorldTap;
  public void SetExplorationGate(bool open){CancelWorldInput("exploration_panel");ExplorationOpen=open;Motor.HardStop();Hud.Root.gameObject.SetActive(!(entryGate||open));}
  public float InteractionDistance=>actor&&bell?Vector2.Distance(new Vector2(actor.transform.position.x,actor.transform.position.z),new Vector2(bell.position.x,bell.position.z)):float.PositiveInfinity;
    public bool NearBell=>interactionAvailable;
    // Optional per-scene resonance interval. One accepted strike drives both animation
    // and audio; legacy scenes retain immediate interaction with the default zero.
    public float InteractionCooldown{get;set;}
    float nextInteraction;
    public bool InteractionReady=>NearBell&&Time.unscaledTime>=nextInteraction;
  public void RefreshInteraction(){bool valid=bell&&bell.gameObject.activeInHierarchy;float distance=InteractionDistance;interactionAvailable=valid&&(interactionAvailable?distance<=2.55f:distance<=2.2f);}

  void Awake(){previousPipeline=QualitySettings.renderPipeline;previousFPS=Application.targetFrameRate;QualitySettings.renderPipeline=proofPipeline;Application.targetFrameRate=60;Store=new SettingsStore(Path.Combine(Application.persistentDataPath,"UX00","settings.json"));Prefs=Store.Load();L=new Localizer(locales){Locale=Prefs.locale};UIFont=SystemFonts.Create();FontFamily=string.Join(", ",UIFont.fontNames);AuditGlyphs();Motor=new LocalMotor(actor);Follow=new FollowCamera(view,actor.transform);Router=new PointerRouter(this);DeviceTrace.AttachIfRequested(this);Hud=new AdaptiveHud(this);ApplyOrientation();RefreshViewport(true);Ready=true;}
  void OnEnable(){EnhancedTouchSupport.Enable();if(TryGetComponent<VanTu.MP1.TempleExperience>(out _))androidBack.Enable();}
  void OnDisable(){androidBack.Disable();Router?.Cancel("disabled");EnhancedTouchSupport.Disable();QualitySettings.renderPipeline=previousPipeline;Application.targetFrameRate=previousFPS;}
  void OnApplicationFocus(bool focus){if(!focus)Router?.Cancel("focus_lost");}
  void OnApplicationPause(bool pause){if(pause){Router?.Cancel("pause");if(Store!=null&&Prefs!=null)Store.Save(Prefs);}}
  void Update(){if(!Ready)return;RefreshViewport(false);
   if(!TestMode){
    bool systemBack=androidBack.Consume();
    if((systemBack||Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)&&TryBack())return;
   }
   if(entryGate||ExplorationOpen)return;
   float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
   if(ActivityOpen){Follow.Tick(dt,IsPortrait,Observe,Vector3.zero);return;}
   if(!TestMode)PumpInput();((LocalMotor)Motor).Speed=Prefs.movementSpeed;Motor.SetIntent(SettingsOpen?Vector2.zero:Router.Value,Follow.ViewYaw);Motor.Tick(dt);Follow.Tick(dt,IsPortrait,Observe,Motor.Velocity);bellPulse=Mathf.MoveTowards(bellPulse,0,Time.unscaledDeltaTime*2);bell.localScale=Vector3.one*(1+bellPulse*.08f);RefreshInteraction();Hud.RefreshDynamic();}
  public bool TryBack(){
   if(entryGate)return TryGetComponent<VanTu.MP1.CharacterCreation>(out var creation)&&creation.TryBack();
   if(ExplorationOpen&&TryGetComponent<VanTu.MP1.MP1Journey>(out var journey)){journey.Back();return true;}
   if(ActivityOpen&&TryGetComponent<VanTu.MP1.TempleExperience>(out var experience)){experience.Back();return true;}
   if(!SettingsOpen)return false;
   CloseSettings();return true;
  }
  public void SetEntryGate(bool open){
   if(entryGate==open)return;
   CancelWorldInput(open?"character_creation_open":"character_creation_complete");
   entryGate=open;
   Motor.HardStop();
   Hud.Root.gameObject.SetActive(!(open||ExplorationOpen));
  }
  public void PumpInput(){
    var touches=Touch.activeTouches;
    activeTouchIds.Clear();
    foreach(var t in touches){
        activeTouchIds.Add(t.touchId);
        if(t.phase==Phase.Began)Router.Begin(t.touchId,t.screenPosition);
    }
    foreach(var t in touches)
        if(t.phase!=Phase.Began && t.phase!=Phase.Canceled)Router.Drag(t.touchId,t.screenPosition);
    if(touches.Count==0 && Mouse.current!=null){
        var mouse=Mouse.current;var p=mouse.position.ReadValue();
        if(mouse.leftButton.wasPressedThisFrame)Router.Begin(-1,p);
        if(mouse.leftButton.isPressed)Router.Drag(-1,p);
        if(mouse.leftButton.wasReleasedThisFrame)Router.End(-1,p);
    }
    Router.Flush();
    foreach(var t in touches)
        if(t.phase==Phase.Ended || t.phase==Phase.Canceled)Router.End(t.touchId,t.screenPosition,t.phase==Phase.Canceled);
    Router.CancelMissing(activeTouchIds);
  }

  public void RefreshViewport(bool force){int w=hasFixture?fixtureW:Screen.width,h=hasFixture?fixtureH:Screen.height;Rect safe=hasFixture?fixtureSafe:Screen.safeArea;var orientation=Screen.orientation;if(!force&&w==lastW&&h==lastH&&safe==lastSafe&&orientation==lastOrientation)return;lastOrientation=orientation;lastW=w;lastH=h;lastSafe=safe;Width=w;Height=h;Safe=safe;Scale=Mathf.Min(w,h)/420f;IsPortrait=h>=w;float physicalGuard=Screen.dpi>0?24*Screen.dpi/160:0;float side=Mathf.Max(20*Scale,physicalGuard),bottom=Mathf.Max(24*Scale,physicalGuard),top=8*Scale;Usable=new Rect(safe.x+side,safe.y+bottom,Mathf.Max(1,safe.width-2*side),Mathf.Max(1,safe.height-bottom-top));CancelWorldInput("viewport_changed");Router.Radius=38*Scale;LayoutGeneration++;
   if(IsPortrait)MoveRegion=new Rect(Usable.xMin,Usable.yMin,Usable.width,Mathf.Min(Usable.height,Safe.height*.29f));
   else {float half=Usable.width*.5f;MoveRegion=new Rect(Prefs.layout==ControlLayout.Left?Usable.xMin:Usable.center.x,Usable.yMin,half,Usable.height);}
   view.aspect=(float)w/h;Hud.Reflow();}
  public void OverrideViewport(int w,int h,Rect safe){hasFixture=true;fixtureW=w;fixtureH=h;fixtureSafe=safe;RefreshViewport(true);}
  public void ReloadSettingsFrom(string path){Router.Cancel("settings_reload");Store=new SettingsStore(path);Prefs=Store.Load();L.Locale=Prefs.locale;AuditGlyphs();ApplyOrientation();RefreshViewport(true);}
  public void ChangeLocale(string locale){Router.Cancel("locale");Prefs.locale=locale;L.Locale=locale;AuditGlyphs();Save();Hud.Reflow();}
  public void ChangeLayout(ControlLayout layout){Router.Cancel("layout");Prefs.layout=layout;Save();RefreshViewport(true);}
  public void ChangeRotation(RotationMode mode){Router.Cancel("orientation_setting");Prefs.rotation=mode;ApplyOrientation();Save();Hud.Reflow();}
  public void ChangeSensitivity(bool move,float value){Router.Cancel("sensitivity");if(move)Prefs.movementSpeed=Mathf.Clamp(value,3.2f,6.4f);else Prefs.lookSensitivity=value;Save();}
  void CancelWorldInput(string reason){
       Router.Cancel(reason);
       if(EnhancedTouchSupport.enabled)foreach(var t in Touch.activeTouches)
           if(t.phase!=Phase.Ended && t.phase!=Phase.Canceled)Router.BlockHeld(t.touchId);
       if(Mouse.current!=null && Mouse.current.leftButton.isPressed)Router.BlockHeld(-1);
  }
  public void ToggleObserve(){CancelWorldInput("observe_mode");Observe=!Observe;Hud.Reflow();}
  public void OpenSettings(){if(ActivityOpen)return;CancelWorldInput("settings_open");SettingsOpen=true;Hud.SettingsPage="home";Hud.Reflow();}
  public void CloseSettings(){CancelWorldInput("settings_close");SettingsOpen=false;Hud.Reflow();}
  public void ToggleHud(){Router.Cancel("hud");Prefs.hud=!Prefs.hud;Save();Hud.Reflow();}
  public void ApplyOrientation(){if(Prefs.rotation==RotationMode.Auto){Screen.autorotateToPortrait=true;Screen.autorotateToPortraitUpsideDown=false;Screen.autorotateToLandscapeLeft=true;Screen.autorotateToLandscapeRight=true;Screen.orientation=ScreenOrientation.AutoRotation;}else Screen.orientation=Prefs.rotation==RotationMode.Portrait?ScreenOrientation.Portrait:ScreenOrientation.LandscapeLeft;}
  public void AuditGlyphs(){if(UIFont==null||L==null)return;var all=string.Join("",L.Tables[L.Locale].Values);UIFont.RequestCharactersInTexture(all,24,FontStyle.Normal);var unique=new HashSet<char>(all);MissingGlyphCount=0;foreach(char c in unique)if(!char.IsWhiteSpace(c)&&!UIFont.HasCharacter(c))MissingGlyphCount++;}
  public void Save()=>Store.Save(Prefs);
    public void Interact(){Router.Cancel("interaction");RefreshInteraction();if(entryGate||SettingsOpen||ExplorationOpen||!InteractionReady)return;nextInteraction=Time.unscaledTime+Mathf.Max(0,InteractionCooldown);InteractionCount++;bellPulse=1;Hud.RefreshDynamic();}
  public void TryWorldTap(Vector2 p){if(!Ready||entryGate||SettingsOpen||ExplorationOpen)return;if(ExtraWorldTap!=null)foreach(Func<Vector2,bool> handler in ExtraWorldTap.GetInvocationList())if(handler(p))return;if(!NearBell)return;var ray=view.ScreenPointToRay(p);if(Physics.Raycast(ray,out var hit,30)&&hit.transform.IsChildOf(bell))Interact();}
    public void ResetTestWorld(){Router.Cancel("test_reset");actor.enabled=false;actor.transform.SetPositionAndRotation(new Vector3(0,.05f,0),Quaternion.identity);actor.enabled=true;Follow.Yaw=0;Follow.Pitch=19;Observe=false;SettingsOpen=false;InteractionCount=0;nextInteraction=0;interactionAvailable=false;RefreshInteraction();Hud.Reflow();}
 }
}
