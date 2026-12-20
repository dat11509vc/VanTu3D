#if ARCHIVED_R33_PROOF
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
using Phase=UnityEngine.InputSystem.TouchPhase;

[InitializeOnLoad]
public static partial class R33Editor {
    static readonly List<string> checks=new();
    static Touchscreen screen;static int stage,next;static double until;
    static Vector2 pos;static Vector3 actorStart;
    static R33Editor(){EditorApplication.update+=Poll;}
    public static void Test(){EditorSceneManager.OpenScene(Scene);SessionState.SetBool("R33.run",true);EditorApplication.EnterPlaymode();}
    static void Check(string name,bool ok,string evidence=""){checks.Add((ok?"OK ":"FAIL ")+name+" "+evidence);}
    static void Send(int id,Vector2 position,Phase phase){InputSystem.QueueStateEvent(screen,new TouchState{touchId=id,position=position,phase=phase});}
    static Vector2 Button(UXApp a,string id){var rt=(RectTransform)a.Hud.Buttons[id].transform;return RectTransformUtility.WorldToScreenPoint(a.view,rt.TransformPoint(rt.rect.center));}
    static void Poll(){
        if(!SessionState.GetBool("R33.run",false)||!EditorApplication.isPlaying||Time.frameCount<next)return;
        var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;
        try{
            switch(stage){
                case 0:
                    var cfg=UnityEngine.Object.Instantiate(InputSystem.settings);
                    cfg.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    cfg.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;cfg.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;InputSystem.settings=cfg;
                    screen=InputSystem.AddDevice<Touchscreen>();Application.runInBackground=true;
                    a.ReloadSettingsFrom(Path.Combine(Application.temporaryCachePath,"r33-"+Guid.NewGuid()+".json"));
                    actorStart=a.actor.transform.position;pos=a.MoveRegion.center;Send(88,pos,Phase.Began);break;
                case 1:Send(88,pos+Vector2.up*a.Router.Radius,Phase.Moved);until=EditorApplication.timeSinceStartup+.4;break;
                case 2:
                    if(EditorApplication.timeSinceStartup<until)return;
                    Check("live-default-speed",Mathf.Abs(a.Motor.Velocity.magnitude-4.8f)<.01f&&a.Router.MoveId==88,"speed="+a.Motor.Velocity.magnitude);
                    Send(77,pos+Vector2.right*a.Router.Radius*.6f,Phase.Began);break;
                case 3:Send(77,pos+Vector2.right*a.Router.Radius*1.2f,Phase.Moved);break;
                case 4:Check("long-held-moving-thumb-not-stolen-by-second-finger",a.Router.MoveId==88&&!a.Router.Pinching);Send(88,pos,Phase.Ended);Send(77,pos,Phase.Ended);break;
                case 5:pos=Button(a,"settings");Send(8,pos,Phase.Began);break;
                case 6:Send(8,pos,Phase.Ended);break;
                case 7:Check("exclusive-settings-touch-via-input-module",a.SettingsOpen&&a.Router.MoveId<0&&!a.Router.Pinching);a.CloseSettings();break;
                case 8:Canvas.ForceUpdateCanvases();pos=Button(a,"observe");Send(18,pos,Phase.Began);break;
                case 9:Send(18,pos,Phase.Ended);break;
                case 10:Check("exclusive-observe-touch-via-input-module",a.Observe);if(a.Observe)a.ToggleObserve();
                    Details(a);break;
            }
            stage++;next=Time.frameCount+7;
        }catch(Exception ex){File.WriteAllText(Path.Combine(Root,"Reports/error.txt"),ex.ToString());SessionState.SetBool("R33.run",false);EditorApplication.Exit(2);}
    }
    static void Details(UXApp a){
        var report=new Results();a.TestMode=true;
        foreach(bool portrait in new[]{false,true}){
            int w=portrait?648:1152,h=portrait?1152:648;a.OverrideViewport(w,h,new Rect(0,0,w,h));
            foreach(float speed in new[]{3.2f,6.4f}){
                a.ChangeSensitivity(true,speed);((LocalMotor)a.Motor).Speed=speed;
                foreach(string route in new[]{"up","down","diagonal","reverse","slow-up","slow-down","portal"})report.routes.Add(Walk(a,R32Stairs.Method.Proxy,route));
            }
        }
        File.WriteAllText(Path.Combine(Root,"Reports/routes.json"),JsonUtility.ToJson(report));
        a.TestMode=false;
        foreach(bool portrait in new[]{false,true})foreach(Hand hand in new[]{Hand.Right,Hand.Left})Gestures(a,portrait,hand);
        a.OpenSettings();
        foreach(string locale in new[]{"vi","en","zh-Hans"}){
            a.ChangeLocale(locale);
            var slider=a.Hud.SettingsScroll.content.GetComponentsInChildren<UnityEngine.UI.Slider>().Single(s=>Mathf.Abs(s.maxValue-6.4f)<.01f);
            slider.value=3.2f;slider.value=4.8f;Check("localized-speed-control "+locale,Mathf.Abs(slider.minValue-3.2f)<.001f&&Mathf.Abs(a.Store.Load().movementSpeed-4.8f)<.001f,a.L.T("movement_speed"));
        }
        a.ChangeLocale("vi");a.CloseSettings();CameraProof(a);
        File.WriteAllLines(Path.Combine(Root,"Reports/checks.txt"),checks);
        SessionState.SetBool("R33.run",false);InputSystem.RemoveDevice(screen);EditorApplication.Exit(checks.Any(x=>x.StartsWith("FAIL"))?3:0);
    }
    static void Gestures(UXApp a,bool portrait,Hand hand){
        int w=portrait?648:1152,h=portrait?1152:648;float edge=Mathf.Min(w,h);
        a.OverrideViewport(w,h,new Rect(0,0,w,h));a.ChangeHand(hand);a.CloseSettings();if(a.Observe)a.ToggleObserve();
        string tag=(portrait?"9:16/":"16:9/")+hand+"/";
        Place(a,new Vector3(0,.05f,-21),R32Stairs.Method.Proxy,0);var router=a.Router;
        void Pump(){InputSystem.Update();a.PumpInput();Tick(a,router.Value);}
        void Wait(int n){for(int i=0;i<n;i++)Tick(a,router.Value);}
        void Finger(int id,Vector2 p,Phase ph){Send(id,p,ph);Pump();}
        var center=a.MoveRegion.center;var look=new Vector2(w*(hand==Hand.Right?.22f:.78f),h*.56f);
        float yaw=a.Follow.Yaw,g0=a.Follow.ZoomGoal;
        // Both touches start in Move, only a small distance apart. Movement began before transfer.
        Vector2 l=center-Vector2.right*12,r=center+Vector2.right*12;
        Finger(38,l,Phase.Began);Finger(38,l+Vector2.up*router.Radius*.35f,Phase.Moved);l+=Vector2.up*router.Radius*.35f;
        Finger(7,r,Phase.Began);Check(tag+"candidate-keeps-original-owner",router.MoveId==38&&!router.Pinching);
        Send(38,l-Vector2.right*35,Phase.Moved);Send(7,r+Vector2.right*35,Phase.Moved);Pump();
        Check(tag+"near-stick-spread-transfers-and-stops",router.Pinching&&router.MoveId<0&&router.LookId<0&&router.Value==Vector2.zero&&a.Motor.Velocity==Vector3.zero&&a.Follow.ZoomGoal<g0);
        var afterTransfer=a.actor.transform.position;
        for(int j=0;j<4;j++){float d=j%2==0?6:55;float old=a.Follow.ZoomGoal;Send(7,r+Vector2.right*d,Phase.Moved);Send(38,l-Vector2.right*d,Phase.Moved);Pump();
            Check(tag+"reversal-"+j,j%2==0?a.Follow.ZoomGoal>old:a.Follow.ZoomGoal<old);}
        int first=hand==Hand.Right?7:38,other=first==7?38:7;
        Finger(first,first==7?r+Vector2.right*55:l-Vector2.right*55,Phase.Ended);
        float goal=a.Follow.ZoomGoal;Finger(other,center+Vector2.up*60,Phase.Moved);Wait(15);
        Check(tag+"survivor-inert",!router.Pinching&&router.Role(other)==PointerRole.Ignored&&goal==a.Follow.ZoomGoal&&yaw==a.Follow.Yaw&&Vector3.Distance(afterTransfer,a.actor.transform.position)<.001f);
        Finger(other,center,Phase.Ended);
        // Straddle the receiving rectangle, first with the inner pointer, then with the outer.
        var border=new Vector2(hand==Hand.Right?a.MoveRegion.xMin:a.MoveRegion.xMax,a.MoveRegion.center.y);
        var inward=Vector2.right*(hand==Hand.Right?1:-1);
        var inside=border+inward*(8*a.Scale);var outside=border-inward*(8*a.Scale);
        for(int order=0;order<2;order++){
            Finger(order==0?63:64,order==0?inside:outside,Phase.Began);
            Finger(order==0?64:63,order==0?outside:inside,Phase.Began);
            Send(63,inside+inward*32,Phase.Moved);Send(64,outside-inward*32,Phase.Moved);Pump();
            Check(tag+"straddle-stick-boundary-order-"+order,router.Pinching&&router.MoveId<0&&router.LookId<0&&a.Motor.Velocity==Vector3.zero);
            Finger(64,outside-inward*32,Phase.Ended);Finger(63,inside+inward*32,Phase.Ended);
        }
        Finger(55,outside,Phase.Began);Finger(55,inside+inward*35,Phase.Moved);
        Check(tag+"look-crosses-boundary-without-becoming-move",router.LookId==55&&router.MoveId<0);
        Finger(55,inside+inward*35,Phase.Ended);yaw=a.Follow.Yaw;
        if(!portrait){
            Finger(31,center,Phase.Began);Finger(31,center+Vector2.up*router.Radius,Phase.Moved);Finger(19,look,Phase.Began);
            Finger(19,look+Vector2.right*65,Phase.Moved);Wait(20);
            Check(tag+"separate-move-and-orbit",router.MoveId==31&&router.LookId==19&&!router.Pinching&&a.Follow.Yaw>yaw+5&&router.Value.y>.95f);
            Finger(19,look+Vector2.right*65,Phase.Ended);Finger(31,center+Vector2.up*router.Radius,Phase.Ended);Wait(25);
        }
        a.ToggleObserve();var c=new Vector2(w*.5f,h*.53f);var stand=a.actor.transform.position;
        Finger(44,c-Vector2.right*8,Phase.Began);Finger(52,c+Vector2.right*8,Phase.Began);
        for(int i=1;i<=15;i++){float d=8+edge*.39f*i/15;Send(52,c+Vector2.right*d,Phase.Moved);Send(44,c-Vector2.right*d,Phase.Moved);Pump();}
        Wait(150);Check(tag+"spread-to-eye",a.Follow.ActualDistance<.02f&&a.Follow.AvatarHidden&&Vector3.Distance(stand,a.actor.transform.position)<.002f);
        for(int i=14;i>=0;i--){float d=8+edge*.39f*i/15;Send(44,c-Vector2.right*d,Phase.Moved);Send(52,c+Vector2.right*d,Phase.Moved);Pump();}
        Wait(180);Check(tag+"close-to-far",a.Follow.ZoomGoal>13.98f&&a.Follow.ActualDistance>13.9f,"radius="+a.Follow.ActualDistance);
        a.OverrideViewport(h,w,new Rect(0,0,h,w));Finger(52,c+Vector2.right*70,Phase.Moved);Check(tag+"rotation-cancels-pair",router.MoveId<0&&router.LookId<0&&!router.Pinching);
        Finger(44,c,Phase.Ended);Finger(52,c,Phase.Ended);a.ToggleObserve();
        a.OverrideViewport(w,h,new Rect(0,0,w,h));center=a.MoveRegion.center;
        foreach(float cap in new[]{3.2f,4.8f,6.4f}){
            Place(a,new Vector3(0,.05f,-28),R32Stairs.Method.Proxy,0);a.ChangeSensitivity(true,cap);((LocalMotor)a.Motor).Speed=a.Prefs.movementSpeed;
            Finger(15,center,Phase.Began);Finger(15,center+Vector2.up*router.Radius*.14f,Phase.Moved);Wait(36);
            float slight=a.Motor.Velocity.magnitude;Finger(15,center+Vector2.up*router.Radius*1.1f,Phase.Moved);Wait(45);
            Check(tag+"analog-"+cap,slight>0&&slight<cap*.04f&&Mathf.Abs(cap-a.Motor.Velocity.magnitude)<.001f,"small="+slight+" full="+a.Motor.Velocity.magnitude+" persisted="+a.Store.Load().movementSpeed);
            Finger(15,center+Vector2.up*router.Radius*1.1f,Phase.Ended);Wait(40);
        }
    }
    static void CameraProof(UXApp a){
        a.OverrideViewport(1152,648,new Rect(0,0,1152,648));a.TestMode=true;
        void Set(Vector3 p,float yaw,float pitch,float radius){
            Place(a,p,R32Stairs.Method.Proxy,yaw);a.Follow.Pitch=pitch;
            a.Follow.Pinch((a.Follow.ZoomGoal-radius)*648/(14*1.7f),648);
            for(int i=0;i<200;i++)Tick(a,Vector2.zero);
        }
        Set(new Vector3(0,.05f,-25),0,13,14);float oldFov=a.view.fieldOfView;
        a.Follow.Pitch=-65;float min=10,maxDrop=0;
        for(int i=0;i<250;i++){var old=a.Follow.ActualDistance;Tick(a,Vector2.zero);min=Mathf.Min(min,a.view.transform.position.y+.01f);maxDrop=Mathf.Max(maxDrop,old-a.Follow.ActualDistance);}
        float radius=a.Follow.ActualDistance;
        Check("yard-look-up",a.view.transform.forward.y>.89f&&min>.1f&&radius<2&&a.view.fieldOfView==oldFov,"clear="+min+" distance="+radius+" largest boom contraction/tick="+maxDrop);
        Shot(a,"sky");Set(new Vector3(0,.05f,-3),0,-38,14);Shot(a,"sky_roof");a.Follow.Yaw+=90;a.Follow.Pitch=13;for(int i=0;i<220;i++)Tick(a,Vector2.zero);
        Check("ground-release",Mathf.Abs(a.Follow.ActualDistance-14)<.01f&&Mathf.Abs(Mathf.DeltaAngle(a.Follow.ViewYaw,90))<1);
        Set(new Vector3(0,3.67f,19.0f),0,3,8.7f);
        for(int i=0;i<250 && a.actor.transform.position.z<32;i++)Tick(a,Vector2.up);
        Check("walk-from-porch-through-open-door",a.actor.transform.position.z>=32,"z="+a.actor.transform.position.z);
        Set(new Vector3(0,3.67f,32),0,-65,14);
        Check("raised-hall-floor-look-up",a.view.transform.position.y>3.70f&&a.Follow.ActualDistance<2&&a.view.transform.forward.y>.89f,"camera y="+a.view.transform.position.y+" radius="+a.Follow.ActualDistance);
        // Inside the rear wall: the orbit spans both sides of the stone at z=49.5.
        foreach(float z in new[]{46.0f,49.0f,51.0f}){
            Set(new Vector3(0,3.65f,z),180,5,8.7f);
            float north=a.view.transform.position.z;a.Follow.Yaw=360;for(int i=0;i<150;i++)Tick(a,Vector2.zero);
            float south=a.view.transform.position.z;
            Check("unrestricted-wall-orbit pivot-z="+z,north>49.71f&&south<49.29f&&Mathf.Abs(a.Follow.ActualDistance-8.7f)<.01f,"ends="+north+"/"+south);
            if(z==46){a.Follow.Yaw=215;for(int i=0;i<100;i++)Tick(a,Vector2.zero);Shot(a,"interior_cross_wall");
                a.Follow.Yaw=0;for(int i=0;i<100;i++)Tick(a,Vector2.zero);Shot(a,"interior");}
        }
        Set(new Vector3(0,3.65f,47),0,5,8.7f);
        for(int i=0;i<150;i++)Tick(a,Vector2.up);
        Check("character-stops-at-rear-wall",a.actor.transform.position.z>48.7f&&a.actor.transform.position.z<49.29f,"z="+a.actor.transform.position.z);
        Set(new Vector3(0,3.67f,32f),180,-4,0);Shot(a,"interior_eye");
        Set(new Vector3(4.55f,3.68f,18.2f),90,65,14);
        var eye=a.actor.transform.position+Vector3.up*1.48f;
        var roof=GameObject.Find("Camera | RoofLow__Tile").GetComponent<MeshCollider>();
        var line=eye-a.view.transform.position;
        Check("roof-does-not-limit-camera",roof.Raycast(new Ray(a.view.transform.position,line.normalized),out var roofHit,line.magnitude)&&a.Follow.ActualDistance>13.99f,"boom="+a.Follow.ActualDistance);
        Set(new Vector3(4.55f,3.68f,18.2f),90,0,14);
        var before=a.Follow.ActualDistance;a.Follow.Pinch(800,648);for(int i=0;i<170;i++)Tick(a,Vector2.zero);
        Check("near-post-first-person",before>13.9f&&a.Follow.ActualDistance<.001f&&a.Follow.AvatarHidden&&Mathf.Abs(a.view.transform.position.y-a.actor.transform.position.y-1.65f)<.001f);
        a.Follow.Pinch(-800,648);for(int i=0;i<170;i++)Tick(a,Vector2.zero);Check("near-post-restore",a.Follow.ActualDistance>13.9f&&!a.Follow.AvatarHidden);
    }
}

#endif
