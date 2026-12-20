#if ARCHIVED_R33_PROOF
// Queue touches before real player updates and leave UXApp and the UI input module enabled.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using VanTu.UX00R02B;
using Phase=UnityEngine.InputSystem.TouchPhase;
public static partial class R32Editor {
    static Touchscreen panel;
    static int nextFrame,stage;
    static double deadline;
    static Vector2 startPoint,touchPoint;
    static Vector3 actorStart;
    static float headingStart;
    static readonly List<string> live=new();
    public static void Live(){EditorSceneManager.OpenScene(Scene);SessionState.SetBool("R32.live",true);EditorApplication.EnterPlaymode();}
    static void Record(string item,bool passed,string detail=""){live.Add((passed?"OK ":"FAIL ")+item+" "+detail);}
    static void Send(int id,Vector2 point,Phase phase){InputSystem.QueueStateEvent(panel,new TouchState{touchId=id,position=point,phase=phase});}
    static Vector2 Button(UXApp a,string id){
        var rt=(RectTransform)a.Hud.Buttons[id].transform;
        return RectTransformUtility.WorldToScreenPoint(a.view,rt.TransformPoint(rt.rect.center));
    }
    static void LivePoll(){
        if(!SessionState.GetBool("R32.live",false)||!EditorApplication.isPlaying)return;
        var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;
        if(Time.frameCount<nextFrame && (deadline==0 || EditorApplication.timeSinceStartup<deadline))return;
        try{
            if(stage==0){
                // Batch Editor has no focused Game view. Route this virtual touchscreen to the
                // player exactly as a focused Game view would. Use a transient settings copy.
                var cfg=UnityEngine.Object.Instantiate(InputSystem.settings);
                cfg.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                cfg.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                cfg.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;InputSystem.settings=cfg;
                Application.runInBackground=true;deadline=EditorApplication.timeSinceStartup+120;panel=InputSystem.AddDevice<Touchscreen>();a.TestMode=false;a.CloseSettings();if(a.Observe)a.ToggleObserve();actorStart=a.actor.transform.position;startPoint=a.MoveRegion.center;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Live input player loop timeout");
            switch(stage){
                case 0:Send(51,startPoint,Phase.Began);break;
                case 1:Record("touch-began-on-joystick",a.Router.MoveId==51,"mask="+a.Router.Role(51)+" phase="+panel.primaryTouch.phase.ReadValue()+" at="+panel.primaryTouch.position.ReadValue()+" focus="+Application.isFocused+" screenPoint="+startPoint+" inUI="+a.Hud.HitTest(startPoint)+" cancelled="+a.Router.LastCancellation);Send(51,startPoint+Vector2.up*a.Router.Radius,Phase.Moved);break;
                case 2:Record("actual-Update-drives-motor",Vector3.Distance(actorStart,a.actor.transform.position)>.018f&&a.Router.Value.y>.8f);Send(51,startPoint+Vector2.up*a.Router.Radius,Phase.Ended);break;
                case 3:Record("release-observed",a.Router.MoveId<0);touchPoint=Button(a,"observe");Send(8,touchPoint,Phase.Began);break;
                case 4:Send(8,touchPoint,Phase.Ended);break;
                case 5:Record("HUD-observe-via-UI-module",a.Observe,"actual screen="+Screen.width+"x"+Screen.height+" inputModule="+EventSystem.current.currentInputModule.GetType().Name);headingStart=a.Follow.Yaw;startPoint=new Vector2(Screen.width*.38f,Screen.height*.54f);Send(8,startPoint,Phase.Began);break;
                case 6:Send(8,startPoint+Vector2.right*50,Phase.Moved);break;
                case 7:Record("orbit-through-Update",Mathf.Abs(a.Follow.Yaw-headingStart)>2);Send(8,startPoint+Vector2.right*50,Phase.Ended);break;
                case 8:touchPoint=Button(a,"settings");Send(6,touchPoint,Phase.Began);break;
                case 9:Send(6,touchPoint,Phase.Ended);break;
                case 10:Record("HUD-settings-via-UI-module",a.SettingsOpen);Send(51,startPoint,Phase.Began);break;
                case 11:Record("open-sheet-rejects-world",a.Router.Role(51)==PointerRole.Ignored);Send(51,startPoint,Phase.Canceled);break;
                case 12:
                    a.CloseSettings();a.TestMode=true;OwnershipTransitions(a);GeometryCamera(a);
                    File.WriteAllLines(Path.Combine(Root,"Reports/live.txt"),live);
                    InputSystem.RemoveDevice(panel);SessionState.SetBool("R32.live",false);EditorApplication.Exit(0);return;
            }
            stage++;nextFrame=Time.frameCount+7;
        }catch(Exception e){File.WriteAllText(Path.Combine(Root,"Reports/live-error.txt"),e.ToString());EditorApplication.Exit(4);}
    }
    static void OwnershipTransitions(UXApp a){
        a.OverrideViewport(1152,648,new Rect(0,0,1152,648));a.ChangeHand(Hand.Right);if(a.Observe)a.ToggleObserve();
        Place(a,new Vector3(0,.06f,-18),R32Stairs.Method.Proxy,0);
        void Pump(){InputSystem.Update();a.PumpInput();Tick(a,a.Router.Value);}
        var m=a.MoveRegion.center;var look=new Vector2(230,310);
        Send(73,m,Phase.Began);Pump();Send(73,m+Vector2.up*a.Router.Radius,Phase.Moved);Pump();
        for(int i=0;i<26;i++)Tick(a,a.Router.Value);
        float minimum=1,maxChange=0;Vector3 previous=a.Motor.Velocity.normalized;
        for(int turn=0;turn<2;turn++){
            Send(61,look,Phase.Began);Pump();
            for(int k=1;k<=28;k++){
                Send(61,look+Vector2.right*(648*90f/155*k/28),Phase.Moved);Pump();
                var actual=a.Motor.Velocity.normalized;var forward=Quaternion.Euler(0,a.Follow.ViewYaw,0)*Vector3.forward;
                minimum=Mathf.Min(minimum,Vector3.Dot(actual,forward));maxChange=Mathf.Max(maxChange,Vector3.Angle(previous,actual));previous=actual;
            }
            Send(61,look+Vector2.right*(648*90f/155),Phase.Ended);Pump();
            for(int k=0;k<36;k++)Tick(a,a.Router.Value);previous=a.Motor.Velocity.normalized;
        }
        Record("during-two-held-quarter-turns",minimum>.97f && maxChange<9,"minimum dot="+minimum+" max change (deg/tick)="+maxChange);
        Send(12,look,Phase.Began);Send(19,look+Vector2.right*165,Phase.Began);Pump();
        float yaw=a.Follow.Yaw;Send(12,look+Vector2.right*55,Phase.Moved);Send(19,look+Vector2.right*100,Phase.Moved);Pump();
        Record("three-finger-landscape-independent-Move",a.Router.Pinching&&a.Router.MoveId==73&&a.Router.Value.y>.9f&&Mathf.Abs(a.Follow.Yaw-yaw)<.001f);
        a.OverrideViewport(648,1152,new Rect(0,0,648,1152));
        Send(12,look,Phase.Moved);Send(73,m,Phase.Moved);Pump();
        Record("rotate-during-pinch-and-joystick",!a.Router.Pinching&&a.Router.MoveId<0&&a.Router.LookId<0&&a.Motor.Velocity==Vector3.zero);
        Send(12,look,Phase.Ended);Send(19,look,Phase.Ended);Send(73,m,Phase.Ended);Pump();
        Send(22,look,Phase.Began);Pump();a.ToggleObserve();Send(22,look+Vector2.right*80,Phase.Moved);Pump();
        Record("switch-mode-with-held-pointer",a.Router.LookId<0&&a.Router.MoveId<0&&!a.Router.Pinching);
        Send(22,look,Phase.Ended);Pump();
    }
    static void GeometryCamera(UXApp a){
        // Known collision surfaces from the art import. Probe a broad face in isolation from actor locomotion.
        foreach(string name in new[]{"Camera | RoofLow__Tile","Camera | Hall__Plaster","Site datum surface"}){
            var o=GameObject.Find(name);if(!o){Record("fixture "+name,false,"missing");continue;}
            var collider=o.GetComponent<MeshCollider>();var m=collider.sharedMesh;var p=m.vertices;var ix=m.triangles;
            float score=-1;Vector3 normal=Vector3.zero,face=Vector3.zero;
            for(int i=0;i<ix.Length;i+=3){
                var a0=o.transform.TransformPoint(p[ix[i]]);var b=o.transform.TransformPoint(p[ix[i+1]]);var c=o.transform.TransformPoint(p[ix[i+2]]);
                var cross=Vector3.Cross(b-a0,c-a0);
                if(name.Contains("Plaster")&&Mathf.Abs(cross.normalized.y)>.1f)continue;
                if(!name.Contains("Plaster")&&cross.normalized.y<.2f)continue;
                if(cross.sqrMagnitude<=score)continue;
                normal=cross.normalized;face=(a0+b+c)/3;score=cross.sqrMagnitude;
            }
            if(score<=0){Record("fixture "+name,false,"no valid face");continue;}
            var eye=face+normal*1.8f;var cc=a.actor;cc.enabled=false;cc.transform.position=eye-Vector3.up*1.65f;cc.enabled=true;Physics.SyncTransforms();
            var cam=new FollowCamera(a.view,cc.transform);
            var rot=Quaternion.LookRotation(normal,Mathf.Abs(normal.y)>.97f?Vector3.forward:Vector3.up).eulerAngles;
            cam.Yaw=rot.y;cam.Pitch=Mathf.Clamp(Mathf.DeltaAngle(0,rot.x),-65,65);
            cam.Pinch(-1000,420);cam.Tick(dt,false,true,Vector3.zero);cam.Pinch(1000,420);
            float minSide=float.MaxValue,maxJump=0;int embedded=0;
            for(int i=0;i<240;i++){
                var prev=a.view.transform.position;cam.Tick(dt,false,true,Vector3.zero);var here=a.view.transform.position;
                maxJump=Mathf.Max(maxJump,(here-prev).magnitude);minSide=Mathf.Min(minSide,Vector3.Dot(here-face,normal));
                if(Physics.CheckSphere(here,.06f,cc.GetComponent<R32ViewSettings>().obstacles,QueryTriggerInteraction.Ignore))embedded++;
            }
            Record("camera boom toward "+name,minSide>.04f&&embedded==0&&maxJump<.5f,"signed min="+minSide+" m, samples penetrating geometry="+embedded+" max tick="+maxJump);
        }
    }
}

#endif
