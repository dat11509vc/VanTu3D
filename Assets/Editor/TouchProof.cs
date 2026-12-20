#if ARCHIVED_R33_PROOF
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VanTu.UX00R02B;
using Phase=UnityEngine.InputSystem.TouchPhase;

public static partial class R32Editor {
    static void TouchProof(UXApp a,Results log){
        var screen=InputSystem.AddDevice<Touchscreen>();a.TestMode=false;
        var router=a.Router;
        void Event(int id,Vector2 pos,Phase phase){
            InputSystem.QueueStateEvent(screen,new TouchState{touchId=id,position=pos,phase=phase});
        }
        void Pump(){InputSystem.Update();a.PumpInput();Tick(a,router.Value);}
        void Finger(int id,Vector2 p,Phase phase){Event(id,p,phase);Pump();}
        void Wait(int n){for(int i=0;i<n;i++)Tick(a,router.Value);}
        void Check(string name,bool ok,string detail=""){log.checks.Add((ok?"OK ":"FAIL ")+name+" "+detail);}
        foreach(bool vertical in new[]{false,true})foreach(var hand in new[]{Hand.Left,Hand.Right}){
            int w=vertical?648:1152,h=vertical?1152:648;string tag=(vertical?"portrait":"landscape")+"/"+hand+"/";
            a.OverrideViewport(w,h,new Rect(0,0,w,h));a.ChangeHand(hand);
            if(a.Observe)a.ToggleObserve();a.CloseSettings();
            Place(a,new Vector3(0,.06f,-19),R32Stairs.Method.Proxy,0);float shortEdge=Mathf.Min(w,h);
            var move=a.MoveRegion.center;var forward=move+Vector2.up*router.Radius*1.5f;
            var look=new Vector2((hand==Hand.Left?.76f:.24f)*w,.56f*h);
            Finger(41,move,Phase.Began);Finger(41,forward,Phase.Moved);Wait(20);
            Check(tag+"fixed-origin",router.Role(41)==PointerRole.Move&&(router.Origin-move).magnitude<.1f&&router.Value.y>.9f);
            for(int quarter=1;quarter<=2;quarter++){
                if(vertical)a.Follow.Orbit(new Vector2(shortEdge*90/155,0),1,a.Scale);
                else{
                    Finger(17,look,Phase.Began);
                    for(int i=1;i<=12;i++)Finger(17,look+Vector2.right*(shortEdge*90/155*i/12),Phase.Moved);
                    Finger(17,look+Vector2.right*(shortEdge*90/155),Phase.Ended);
                }
                Wait(80);var v=a.Motor.Velocity.normalized;var heading=Quaternion.Euler(0,a.Follow.ViewYaw,0)*Vector3.forward;
                Check(tag+"held-up-turn-"+(90*quarter),Vector3.Dot(v,heading)>.97f && Mathf.Abs(Mathf.DeltaAngle(quarter*90,a.Follow.ViewYaw))<2 &&
                    (router.Origin-move).sqrMagnitude<.01f,"yaw="+a.Follow.ViewYaw.ToString("F2")+" dot="+Vector3.Dot(v,heading).ToString("F3"));
            }
            Finger(41,forward,Phase.Ended);Wait(40);Check(tag+"release",router.Value==Vector2.zero&&a.Motor.Velocity==Vector3.zero);
            foreach(var dir in new[]{Vector2.down,Vector2.left,Vector2.right}){
                Finger(31,move,Phase.Began);Finger(31,move+dir*router.Radius,Phase.Moved);Wait(30);
                var target=Quaternion.Euler(0,a.Follow.ViewYaw,0)*new Vector3(dir.x,0,dir.y);
                Check(tag+"direction "+dir,Vector3.Dot(target,a.Motor.Velocity.normalized)>.97f);
                Finger(31,move+dir*router.Radius,Phase.Ended);Wait(25);
            }
            float before=a.Follow.ViewYaw;a.Hud.Buttons["observe"].onClick.Invoke();Wait(7);
            Check(tag+"mode-retains-heading",Mathf.Abs(Mathf.DeltaAngle(before,a.Follow.ViewYaw))<.1f);
            var parked=a.actor.transform.position;var c=new Vector2(.5f*w,.54f*h);
            void Pair(float start,float end,int samples,bool reverseIDs){
                int l=reverseIDs?95:12,r=reverseIDs?12:95;
                var left=c-Vector2.right*start/2;var right=c+Vector2.right*start/2;
                Finger(l,left,Phase.Began);Finger(r,right,Phase.Began);
                Check(tag+"owned-pair",router.Pinching&&router.MoveId<0&&router.LookId<0);
                for(int i=1;i<=samples;i++){
                    float size=Mathf.Lerp(start,end,(float)i/samples);left=c-Vector2.right*size/2;right=c+Vector2.right*size/2;
                    Event(r,right,Phase.Moved);Event(l,left,Phase.Moved);Pump();
                }
                Finger(l,left,Phase.Ended);var yaw=a.Follow.Yaw;
                Finger(r,right+Vector2.up*24,Phase.Moved);Check(tag+"survivor-inert",router.Role(r)==PointerRole.Ignored&&Mathf.Abs(a.Follow.Yaw-yaw)<.001f);
                Finger(r,right+Vector2.up*24,Phase.Ended);Wait(125);
            }
            a.Follow.Yaw=0;a.Follow.Pitch=-4;Wait(120);float orbit=a.Follow.Yaw;
            Pair(.76f*shortEdge,.03f*shortEdge,3,false);
            Check(tag+"pinch-close-first-person",a.Follow.ZoomGoal<.01f&&a.Follow.ActualDistance<.06f&&a.Follow.AvatarHidden,"distance="+a.Follow.ActualDistance);
            if(hand==Hand.Right)Shot(a.view,w,h,"near_"+(vertical?"portrait":"landscape"));
            Pair(.03f*shortEdge,.76f*shortEdge,32,true);
            Check(tag+"spread-far",a.Follow.ZoomGoal>13.95f&&a.Follow.ActualDistance>13.9f&&!a.Follow.AvatarHidden,"distance="+a.Follow.ActualDistance);
            if(hand==Hand.Right)Shot(a.view,w,h,"far_"+(vertical?"portrait":"landscape"));
            for(int i=0;i<3;i++)Pair((i%2==0?.64f:.18f)*shortEdge,(i%2==0?.18f:.64f)*shortEdge,4,i%2==0);
            float widest=.62f*shortEdge,narrow=.17f*shortEdge;
            Finger(57,c-Vector2.right*widest/2,Phase.Began);Finger(24,c+Vector2.right*widest/2,Phase.Began);
            bool signs=true;
            for(int k=0;k<6;k++){
                bool closing=k%2==0;float next=closing?narrow:widest,oldGoal=a.Follow.ZoomGoal;
                Event(57,c-Vector2.right*next/2,Phase.Moved);Event(24,c+Vector2.right*next/2,Phase.Moved);Pump();
                signs&=closing?a.Follow.ZoomGoal<oldGoal:a.Follow.ZoomGoal>oldGoal;
            }
            Finger(57,c-Vector2.right*widest/2,Phase.Canceled);Finger(24,c+Vector2.right*widest/2,Phase.Ended);
            Check(tag+"continuous-pinch-reversals",signs&&!router.Pinching);Wait(60);
            Check(tag+"observe-does-not-move-or-pinch-orbit",Vector3.Distance(parked,a.actor.transform.position)<.002f&&Mathf.Abs(a.Follow.Yaw-orbit)<.01f);
            Finger(9,look,Phase.Began);Finger(9,look+Vector2.up*shortEdge*2f,Phase.Moved);Wait(80);Check(tag+"pitch-clamp",Mathf.Abs(a.Follow.Pitch+65)<.01f);
            Finger(9,look+Vector2.up*shortEdge*2f,Phase.Ended);a.Hud.Buttons["observe"].onClick.Invoke();
            Finger(41,move,Phase.Began);Finger(41,forward,Phase.Moved);a.OverrideViewport(h,w,new Rect(0,0,h,w));
            Finger(41,forward+Vector2.right*6,Phase.Moved);Check(tag+"rotation-cancels",router.MoveId<0&&router.Value==Vector2.zero&&a.Motor.Velocity==Vector3.zero);
            Finger(41,forward,Phase.Ended);a.OpenSettings();Finger(33,look,Phase.Began);Check(tag+"settings-blocks-world",router.Role(33)==PointerRole.Ignored);
            Finger(33,look,Phase.Ended);a.CloseSettings();
        }
        a.OverrideViewport(648,1152,new Rect(0,0,648,1152));
        Place(a,new Vector3(4.55f,3.69f,18.0f),R32Stairs.Method.Proxy,0);
        float maxJump=0;int overlaps=0,occluded=0;var settings=a.actor.GetComponent<R32ViewSettings>();
        for(int i=0;i<540;i++){
            a.Follow.Yaw+=1.4f;a.Follow.Pitch=48*Mathf.Sin(i*.019f);
            var prev=a.view.transform.position;Tick(a,Vector2.zero);
            maxJump=Mathf.Max(maxJump,Vector3.Distance(prev,a.view.transform.position));
            if(Physics.CheckSphere(a.view.transform.position,.065f,settings.obstacles,QueryTriggerInteraction.Ignore))overlaps++;
            if(Physics.Linecast(a.actor.transform.position+Vector3.up*1.5f,a.view.transform.position,settings.obstacles,QueryTriggerInteraction.Ignore))occluded++;
        }
        Check("porch-swept-camera",overlaps==0&&maxJump<.8f,"540 ticks; sphere overlaps="+overlaps+" centre line occlusions="+occluded+" max m/tick="+maxJump);
        Shot(a.view,648,1152,"porch_orbit");
        InputSystem.RemoveDevice(screen);
    }
}

#endif
