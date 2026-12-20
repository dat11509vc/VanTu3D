using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
using Phase=UnityEngine.InputSystem.TouchPhase;
[InitializeOnLoad] public static partial class R34Editor {
    static UXApp app;static Touchscreen device;static RenderTexture viewport;
    static readonly Stack<IEnumerator> stack=new();
    static readonly List<string> log=new(),checks=new();static int wake;
    static string scenario;static double deadline;
    static R34Editor(){EditorApplication.update+=UpdateTest;}
    public static void Test(){EditorSceneManager.OpenScene(Scene);SessionState.SetBool("r34-test",true);EditorApplication.EnterPlaymode();}
    static void Check(string label,bool ok,string value=""){checks.Add((ok?"OK ":"FAIL ")+label+" "+value);}
    static void Trace(int id,Vector2 p,string phase){
        var r=app.Router;
        log.Add(FormattableString.Invariant($"{Time.unscaledTime:F4}\t{Time.frameCount}\t{scenario}\t{phase}\t{id}\t{p.x:F1}\t{p.y:F1}\t{r.Role(id)}\t{r.PairState}\t{r.Value.x:F3}\t{r.Value.y:F3}\t{app.Follow.Yaw:F2}\t{app.Follow.ZoomGoal:F3}\t{app.Motor.Velocity.magnitude:F3}"));
    }
    static void UpdateTest(){
        if(!SessionState.GetBool("r34-test",false)||!Application.isPlaying)return;
        try{
            if(!app){
                app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready){app=null;return;}
                var config=UnityEngine.Object.Instantiate(InputSystem.settings);
                config.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                config.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;config.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;InputSystem.settings=config;
                Application.runInBackground=true;device=InputSystem.AddDevice<Touchscreen>();app.TestMode=false;
                app.ReloadSettingsFrom(Path.Combine(Application.temporaryCachePath,"r34-"+Guid.NewGuid()+".json"));
                app.Router.Traced+=Trace;
                log.Add("time_s\tframe\tcase\tphase\ttouchId\tx_px\ty_px\towner\tpair\tmoveX\tmoveY\tyawGoal\tzoomGoal\tspeed");
                UiWitness.Record=(pid,tid,p,what)=>Trace(tid,p,what+" eventPointer="+pid);
                deadline=EditorApplication.timeSinceStartup+220;stack.Push(All());
            }
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("PlayerLoop timeout");
            if(Time.frameCount<wake)return;
            while(stack.Count>0){
                var current=stack.Peek();if(!current.MoveNext()){stack.Pop();continue;}
                if(current.Current is IEnumerator child){stack.Push(child);continue;}
                wake=Time.frameCount+(current.Current is int n?n:2);return;
            }
            Finish();
        }catch(Exception e){checks.Add("FAIL exception "+e);Finish();}
    }
    static void Finish(){
        File.WriteAllLines(Path.Combine(Root,"Reports/playerloop.tsv"),log);
        File.WriteAllLines(Path.Combine(Root,"Reports/checks.txt"),checks);
        SessionState.SetBool("r34-test",false);EditorApplication.Exit(checks.Any(c=>c.StartsWith("FAIL"))?3:0);
    }
    static void Inject(int id,Vector2 p,Phase phase){
        Trace(id,p,"queue-"+phase);InputSystem.QueueStateEvent(device,new TouchState{touchId=id,position=p,phase=phase});
    }
    static IEnumerator Tap(Vector2 p,int id=81){Inject(id,p,Phase.Began);yield return 4;Inject(id,p,Phase.Ended);yield return 5;}
    static IEnumerator Swipe(Vector2 a,Vector2 b,int id=84){
        Inject(id,a,Phase.Began);yield return 3;
        for(int i=1;i<=5;i++){Inject(id,Vector2.Lerp(a,b,i/5f),Phase.Moved);yield return 2;}
        Inject(id,b,Phase.Ended);yield return 5;
    }
    static Vector2 Point(RectTransform rt)=>RectTransformUtility.WorldToScreenPoint(app.view,rt.TransformPoint(rt.rect.center));
    static Vector2 Button(string id){
        var b=app.Hud.Buttons[id];if(!b.GetComponent<UiWitness>())b.gameObject.AddComponent<UiWitness>();
        return Point((RectTransform)b.transform);
    }
    static void Size(bool portrait){
        int w=portrait?648:1152,h=portrait?1152:648;
        var prev=viewport;viewport=new RenderTexture(w,h,24);viewport.Create();app.view.targetTexture=viewport;
        app.OverrideViewport(w,h,new Rect(portrait?14:52,18,w-(portrait?24:70),h-32));
        Canvas.ForceUpdateCanvases();if(prev){prev.Release();UnityEngine.Object.DestroyImmediate(prev);}
    }
    static void Image(string key){
        Canvas.ForceUpdateCanvases();var cam=app.view;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=viewport};RenderPipeline.SubmitRenderRequest(cam,req);
        var old=RenderTexture.active;RenderTexture.active=viewport;var img=new Texture2D(viewport.width,viewport.height,TextureFormat.RGB24,false);
        img.ReadPixels(new Rect(0,0,viewport.width,viewport.height),0,0);img.Apply();File.WriteAllBytes(Path.Combine(Root,"Renders/"+key+".png"),img.EncodeToPNG());
        RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(img);
    }
    static IEnumerator All(){
        Check("normal PlayerLoop",!app.TestMode&&EventSystem.current.currentInputModule.GetType().Name=="InputSystemUIInputModule",EventSystem.current.currentInputModule.GetType().Name);
        Check("new install left",app.Prefs.layout==ControlLayout.Left);
        Size(false);yield return 5;
        foreach(var layout in new[]{ControlLayout.Left,ControlLayout.Right}){
            scenario="choose-"+layout;yield return Tap(Button("settings"));
            Check(scenario+" open",app.SettingsOpen);
            yield return Tap(Button(layout==ControlLayout.Left?"layout_left":"layout_right"));
            Check(scenario+" saved",app.Prefs.layout==layout&&app.Store.Load().layout==layout);
            Check(scenario+" centered",Vector2.Distance(app.Hud.SettingsPanelRect.center,app.Safe.center)<.01f,app.Hud.SettingsPanelRect+" safe="+app.Safe);
            Image("settings_land_"+layout);
            if(layout==ControlLayout.Left)yield return Sliders();
            yield return Tap(Button("close_icon"));yield return Landscape(layout);
        }
        // Load the saved configuration through the same local SettingsStore used on startup.
        string path=app.Store.PathName;app.ReloadSettingsFrom(path);Check("restore right",app.Prefs.layout==ControlLayout.Right);
        Size(true);yield return 5;yield return Portrait();
        Size(false);yield return 6;Check("layout after rotation",app.Prefs.layout==ControlLayout.Right&&app.MoveRegion.xMin>=app.Usable.center.x-.1f);
        var center=app.Usable.center;Inject(72,center-Vector2.right*30,Phase.Began);Inject(13,center+Vector2.right*30,Phase.Began);yield return 3;
        Inject(72,center-Vector2.right*62,Phase.Moved);Inject(13,center+Vector2.right*62,Phase.Moved);yield return 3;
        Check("modal pinch precondition",app.Router.Pinching);yield return Tap(Button("settings"));
        Check("open popup cancels pinch",app.SettingsOpen&&!app.Router.Pinching);
        yield return Tap(Button("close_icon"));var oldGoal=app.Follow.ZoomGoal;
        Inject(72,center-Vector2.right*90,Phase.Moved);Inject(13,center+Vector2.right*90,Phase.Moved);yield return 4;
        Check("old pinch quarantined after close",!app.Router.Pinching&&app.Router.MoveId<0&&app.Router.LookId<0&&oldGoal==app.Follow.ZoomGoal);
        Inject(13,center,Phase.Ended);Inject(72,center,Phase.Ended);yield return 4;
        yield return Regression();
    }
    static IEnumerator Sliders(){
        scenario="settings-safety-"+(app.IsPortrait?"portrait":"landscape");
        var sc=app.Hud.SettingsScroll;sc.StopMovement();sc.verticalNormalizedPosition=0;yield return 4;
        var widgets=sc.content.GetComponentsInChildren<ThumbDrag>();Check(scenario+" two",widgets.Length==2);
        foreach(var d in widgets)if(!d.GetComponent<UiWitness>())d.gameObject.AddComponent<UiWitness>();
        var speed=widgets.Single(d=>d.min>3);var gain=widgets.Single(d=>d.min<1);
        Vector2 S()=>Point((RectTransform)speed.transform);Vector2 G()=>Point((RectTransform)gain.transform);
        var oldSpeed=app.Prefs.movementSpeed;var oldGain=app.Prefs.lookSensitivity;
        var label=speed.rail.parent.GetComponentsInChildren<Text>().First();
        yield return Tap(Point(label.rectTransform));
        Vector2 m=(S()+G())/2;yield return Tap(m);
        yield return Tap(new Vector2(app.Hud.SettingsPanelRect.xMin+4,app.Hud.SettingsPanelRect.center.y));
        Vector2 track=RectTransformUtility.WorldToScreenPoint(app.view,speed.rail.TransformPoint(new Vector3(speed.rail.rect.width*.12f,2)));
        yield return Tap(track);yield return Swipe(track,track+Vector2.up*26);
        yield return Tap(S());
        Check(scenario+" labels-gap-edge-track-scroll-thumb-tap",app.Prefs.movementSpeed==oldSpeed&&app.Prefs.lookSensitivity==oldGain);
        sc.StopMovement();sc.verticalNormalizedPosition=0;yield return 4;
        float dx=speed.rail.rect.width*.22f*(oldSpeed<4.9f?1:-1);
        yield return Swipe(S(),S()+Vector2.right*dx);
        Check(scenario+" intentional speed only",Mathf.Abs(app.Prefs.movementSpeed-oldSpeed)>.25f&&app.Prefs.lookSensitivity==oldGain,"actual="+app.Prefs.movementSpeed);
        float changed=app.Prefs.movementSpeed;
        yield return Swipe(G(),G()+Vector2.right*gain.rail.rect.width*.19f);
        Check(scenario+" intentional gain only",Mathf.Abs(app.Prefs.lookSensitivity-oldGain)>.08f&&changed==app.Prefs.movementSpeed&&app.Store.Load().lookSensitivity==app.Prefs.lookSensitivity,"actual="+app.Prefs.lookSensitivity);
        var current=app.Prefs.lookSensitivity;yield return Swipe(G(),G()+Vector2.down*32);
        Check(scenario+" vertical-on-thumb",app.Prefs.lookSensitivity==current&&app.Prefs.movementSpeed==changed);
    }
    static IEnumerator Pair(Vector2 a,Vector2 b,bool moveFirst,bool reverseLift,string label){
        scenario=label;var router=app.Router;
        int A=moveFirst?72:13,B=moveFirst?13:72;
        Inject(A,a,Phase.Began);yield return 3;Inject(B,b,Phase.Began);yield return 3;
        var unit=(b-a).normalized;float old=app.Follow.ZoomGoal;
        for(int i=1;i<=4;i++){Inject(A,a-unit*(i*8),Phase.Moved);Inject(B,b+unit*(i*8),Phase.Moved);yield return 2;}
        Check(label+" spread",router.Pinching&&router.MoveId<0&&router.LookId<0&&router.Value==Vector2.zero&&app.Motor.Velocity==Vector3.zero&&app.Follow.ZoomGoal<old,"goal="+app.Follow.ZoomGoal);
        float near=app.Follow.ZoomGoal;
        Inject(A,a+unit*4,Phase.Moved);Inject(B,b-unit*4,Phase.Moved);yield return 4;
        Check(label+" close",app.Follow.ZoomGoal>near);
        int end=reverseLift?B:A,remain=reverseLift?A:B;Vector2 point=reverseLift?a:b;
        Inject(end,reverseLift?b:a,Phase.Ended);yield return 3;float yaw=app.Follow.Yaw;
        Inject(remain,point+Vector2.up*20,Phase.Moved);yield return 3;
        Check(label+" survivor inert",!router.Pinching&&router.Role(remain)==PointerRole.Ignored&&router.Value==Vector2.zero&&app.Follow.Yaw==yaw);
        Inject(remain,point+Vector2.up*20,Phase.Ended);yield return 3;
    }
    static IEnumerator Landscape(ControlLayout layout){
        string tag="land-"+layout;float sign=layout==ControlLayout.Left?1:-1;
        var m=app.MoveRegion.center;var l=m+Vector2.right*(app.Usable.width/2*sign);var middle=app.Usable.center;
        yield return Pair(middle-Vector2.right*30,middle+Vector2.right*30,true,false,tag+"-center");
        yield return Pair(m-Vector2.right*20,m+Vector2.right*20,true,true,tag+"-inside-Move");
        yield return Pair(middle+Vector2.right*sign*14,middle-Vector2.right*sign*14,false,false,tag+"-boundary");
        scenario=tag+"-dual-to-pinch";var a=m+Vector2.up*app.Router.Radius;Inject(72,m,Phase.Began);yield return 3;Inject(72,a,Phase.Moved);yield return 25;
        Inject(13,l,Phase.Began);yield return 3;float yaw=app.Follow.Yaw;
        var b=l+Vector2.up*46+Vector2.right*sign*32;Inject(13,b,Phase.Moved);yield return 5;
        Check(scenario+" deliberate dual",app.Router.MoveId==72&&app.Router.LookId==13&&!app.Router.Pinching&&app.Follow.Yaw!=yaw&&app.Router.Value.y>.9f);Image("layout_"+layout);
        var axis=(b-a).normalized;
        for(int i=1;i<=5;i++){Inject(72,a-axis*(i*8),Phase.Moved);yield return 1;Inject(13,b+axis*(i*8),Phase.Moved);yield return 2;}
        Check(scenario+" delayed bilateral",app.Router.Pinching&&app.Motor.Velocity==Vector3.zero&&app.Router.Value==Vector2.zero);
        Inject(72,a-axis*40,Phase.Ended);Inject(13,b+axis*40,Phase.Ended);yield return 4;
        scenario=tag+"-modal-held";Inject(50,m,Phase.Began);yield return 3;Inject(50,a,Phase.Moved);yield return 4;
        yield return Tap(Button("settings"));
        Check(scenario+" modal stops motor",app.SettingsOpen&&app.Router.MoveId<0&&app.Motor.Velocity==Vector3.zero);
        Inject(50,a+Vector2.right*30,Phase.Moved);yield return 3;yield return Tap(Button("close_icon"));
        Inject(50,a+Vector2.right*45,Phase.Moved);yield return 4;
        Check(scenario+" held after close",!app.SettingsOpen&&app.Router.MoveId<0&&app.Router.LookId<0&&app.Motor.Velocity==Vector3.zero);
        Inject(50,a,Phase.Ended);yield return 3;
    }
    static IEnumerator Portrait(){
        scenario="portrait-zone";var band=app.MoveRegion;
        Check("portrait full width",Mathf.Abs(band.width-app.Usable.width)<.01f&&Mathf.Abs(band.height/app.Safe.height-.29f)<.001f,band+" safe="+app.Safe+" usable="+app.Usable);
        Image("portrait_idle");
        foreach(var f in new[]{.002f,.5f,.998f}){
            var p=new Vector2(band.xMin+f*band.width,band.center.y);Inject(70,p,Phase.Began);yield return 3;
            var next=p+Vector2.right*(f>.5?-1:1)*app.Router.Radius;Inject(70,next,Phase.Moved);yield return 4;
            var joy=GameObject.Find("Floating joystick visual");bool inside=joy!=null;
            if(joy)foreach(RectTransform child in joy.transform){var rect=app.Hud.Bounds(child);inside&=app.Safe.Contains(rect.min)&&app.Safe.Contains(rect.max);}
            Check("portrait thumb "+f,app.Router.MoveId==70&&Vector2.Distance(app.Router.Origin,p)<.1f&&inside);
            Image(f<.2?"zone_left":f>.8?"zone_right":"zone_center");Inject(70,next,Phase.Ended);yield return 3;
        }
        yield return Pair(band.center-Vector2.right*30,band.center+Vector2.right*30,true,false,"portrait-band-pinch");
        var look=new Vector2(band.center.x,app.Safe.center.y+60);yield return Pair(look-Vector2.right*28,look+Vector2.right*28,true,true,"portrait-look-pinch");
        Inject(25,band.center,Phase.Began);yield return 3;yield return Tap(Button("observe"));
        Check("portrait mode cancels held stick",app.Observe&&app.Router.MoveId<0&&app.Motor.Velocity==Vector3.zero);
        Inject(25,band.center,Phase.Ended);yield return 3;yield return Tap(Button("observe"));
        yield return Tap(Button("settings"));Check("portrait layout absent",app.SettingsOpen&&!app.Hud.Buttons.ContainsKey("layout_left")&&!app.Hud.Texts.Any(t=>t.text==app.L.T("control_layout")));Image("settings_portrait");
        yield return Sliders();
        UITheme.TestDensity=2.05f;app.Hud.Reflow();yield return 6;
        var scroll=app.Hud.SettingsScroll;scroll.StopMovement();scroll.verticalNormalizedPosition=0;yield return 4;
        var thumb=scroll.content.GetComponentsInChildren<ThumbDrag>().Single(d=>d.min<1);
        var at=Point((RectTransform)thumb.transform);float speed0=app.Prefs.movementSpeed,gain0=app.Prefs.lookSensitivity;
        yield return Swipe(at,at+Vector2.down*78);
        Check("dense portrait real scroll from thumb",scroll.verticalNormalizedPosition>.03f&&speed0==app.Prefs.movementSpeed&&gain0==app.Prefs.lookSensitivity,"scroll="+scroll.verticalNormalizedPosition);
        UITheme.TestDensity=0;app.Hud.Reflow();yield return 4;
        foreach(var locale in new[]{"en","zh-Hans","vi"}){
            app.ChangeLocale(locale);yield return 3;
            Check("portrait hidden layout "+locale,!app.Hud.Buttons.ContainsKey("layout_left")&&!app.Hud.Texts.Any(t=>t.text==app.L.T("control_layout")));
        }
        yield return Tap(Button("close_icon"));
        var c=band.center;Inject(10,c-Vector2.right*22,Phase.Began);Inject(20,c+Vector2.right*22,Phase.Began);yield return 3;
        Inject(10,c-Vector2.right*60,Phase.Moved);Inject(20,c+Vector2.right*60,Phase.Moved);yield return 4;
        Check("rotation precondition pinch",app.Router.Pinching);Size(false);yield return 3;
        Inject(10,c,Phase.Moved);Inject(20,c+Vector2.up*40,Phase.Moved);yield return 4;
        Check("rotate held pair safe",!app.Router.Pinching&&app.Router.MoveId<0&&app.Router.LookId<0&&app.Router.Value==Vector2.zero&&app.Motor.Velocity==Vector3.zero);
        Inject(10,c,Phase.Ended);Inject(20,c,Phase.Ended);yield return 3;
    }
    static IEnumerator Regression(){
        scenario="regression";var cc=app.actor;cc.enabled=false;cc.transform.position=new Vector3(0,.05f,-2);cc.enabled=true;
        cc.GetComponent<R32Stairs>().Select(R32Stairs.Method.Proxy);Physics.SyncTransforms();app.Router.Cancel("test-placement");
        app.Follow=new FollowCamera(app.view,cc.transform);app.ChangeSensitivity(true,6.4f);yield return 8;
        var m=app.MoveRegion.center;Inject(42,m,Phase.Began);yield return 3;Inject(42,m+Vector2.up*app.Router.Radius,Phase.Moved);
        float max=0;int lost=0;double end=EditorApplication.timeSinceStartup+18;
        while(cc.transform.position.z<17 && EditorApplication.timeSinceStartup<end){
            if(cc.transform.position.z>1 && cc.transform.position.z<15){
                max=Mathf.Max(max,app.Motor.Velocity.magnitude);if(!cc.isGrounded)lost++;
            }
            yield return 1;
        }
        Check("PlayerLoop up three flights",cc.transform.position.z>=17&&max<=3.201f&&lost==0,"z="+cc.transform.position.z+" stairSpeed="+max+" ungrounded="+lost);
        Inject(42,m+Vector2.up*app.Router.Radius,Phase.Ended);yield return 20;
        Inject(42,m,Phase.Began);yield return 3;Inject(42,m-Vector2.up*app.Router.Radius,Phase.Moved);
        end=EditorApplication.timeSinceStartup+18;while(cc.transform.position.z>-.5f&&EditorApplication.timeSinceStartup<end)yield return 1;
        Check("PlayerLoop back to court",cc.transform.position.z<=-.5f);Inject(42,m,Phase.Ended);yield return 20;
        cc.enabled=false;cc.transform.position=new Vector3(0,3.66f,46);cc.enabled=true;
        cc.GetComponent<R32Stairs>().Select(R32Stairs.Method.Proxy);Physics.SyncTransforms();app.Follow=new FollowCamera(app.view,cc.transform){Yaw=180,Pitch=5};yield return 60;
        float outside=app.view.transform.position.z;
        app.Follow.Yaw=360;yield return 120;
        Check("R33 orbit across rear wall",outside>49.71f && app.view.transform.position.z<49.29f,"camera z="+outside+"/"+app.view.transform.position.z);
    }
}

