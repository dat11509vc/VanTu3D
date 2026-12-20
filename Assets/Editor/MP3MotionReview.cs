using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    public static void BetaMotionReview()=>Review("motion");

    public static void EnableBetaFootIK()
    {
        foreach(string body in new[]{"male","female"})
        {
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(
                "Assets/GableApproach/Visitors/MP1Visitor_"+body+".controller");
            if(!controller||controller.layers.Length!=1)throw new Exception("Unexpected visitor controller");
            var layers=controller.layers;
            layers[0].iKPass=true;
            controller.layers=layers;
            EditorUtility.SetDirty(controller);
        }
        AssetDatabase.SaveAssets();
    }

    static IEnumerator ReviewBetaMotion(UXApp app,MP1Journey journey,string profile)
    {
        app.ReloadSettingsFrom(profile+".settings");
        app.TestMode=true;
        app.OverrideViewport(1440,810,new Rect(32,22,1376,760));
        var visitor=app.actor.GetComponentInChildren<VisitorAppearance>();
        var animator=visitor.GetComponent<Animator>();
        var left=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        var right=animator.GetBoneTransform(HumanBodyBones.RightFoot);
        if(!left||!right||animator.applyRootMotion)throw new Exception("Expected in-place humanoid");
        var target=RenderTexture.GetTemporary(1440,810,24);
        app.view.targetTexture=target;
        void SaveFrame(string name)
        {
            var previous=RenderTexture.active;
            RenderTexture.active=target;
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                image.Apply();
                File.WriteAllBytes(Evidence+"Views/mp3-motion-"+name+".png",image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;
                UnityEngine.Object.Destroy(image);
            }
        }
        string label=(Environment.GetEnvironmentVariable("VT_MP3_MOTION_CASE")??"before")+"-"+visitor.bodyId;
        bool transitionReview=label.StartsWith("transition-");
        bool stairPauseReview=label.StartsWith("transition-stair-");
        bool suite=label.StartsWith("transition-suite-");
        var rows=new List<string>{"case,time,dt,x,y,z,yaw,state,next,phase,rate,lx,ly,lz,rx,ry,rz"};
        var checks=new List<string>();
        int State(string name)=>Animator.StringToHash(name);
        int up=State("Stair Ascend"),down=State("Stair Descend");
        float start=Time.unscaledTime;
        void Sample(string name)
        {
            var p=app.actor.transform.position;
            var state=animator.GetCurrentAnimatorStateInfo(0);
            var next=animator.IsInTransition(0)?animator.GetNextAnimatorStateInfo(0).shortNameHash:0;
            rows.Add(Inv($"{name},{Time.unscaledTime-start:F4},{Time.unscaledDeltaTime:F5},{p.x:F5},{p.y:F5},{p.z:F5},{app.actor.transform.eulerAngles.y:F3},{state.shortNameHash},{next},{state.normalizedTime:F5},{animator.speed:F3},{left.position.x:F5},{left.position.y:F5},{left.position.z:F5},{right.position.x:F5},{right.position.y:F5},{right.position.z:F5}"));
        }
        var flatCases=stairPauseReview?Array.Empty<(string,float,float)>():
            new[]{("slow",3.2f,.42f),("walk",3.2f,1f),("run",6.4f,1f)};
        foreach(var (name,speed,intent) in flatCases)
        {
            app.Router.Value=Vector2.zero;
            app.Motor.HardStop();
            Place(app,new Vector3(0,.05f,-112));
            app.actor.transform.rotation=Quaternion.identity;
            app.Follow.Yaw=0;app.Follow.Pitch=13;
            for(int i=0;i<22;i++)yield return null;
            float t=Time.unscaledTime;
            app.Prefs.movementSpeed=speed;
            app.Router.Value=Vector2.up*intent;
            while(Time.unscaledTime-t<3.2f){yield return null;Sample(name);}
            if(app.actor.transform.position.z< -108.8f)throw new Exception("Forward input didn't traverse flat route");
            if(name=="walk"||name=="run")SaveFrame(label+"-"+name);
            if(name=="walk")
            {
                t=Time.unscaledTime;
                app.Router.Value=Vector2.right;
                while(Time.unscaledTime-t<.85f){yield return null;Sample("turn");}
            }
            app.Router.Value=Vector2.zero;
            t=Time.unscaledTime;
            bool stopFrame=false;
            while(Time.unscaledTime-t<(transitionReview?.9f:.65f))
            {
                yield return null;
                Sample("stop");
                if(transitionReview&&name=="run"&&!stopFrame&&Time.unscaledTime-t>=.29f)
                {
                    SaveFrame(label+"-run-stop");
                    stopFrame=true;
                }
            }
        }

        if(transitionReview&&!stairPauseReview)
        {
            app.Motor.HardStop();
            Place(app,new Vector3(0,.05f,-112));
            app.actor.transform.rotation=Quaternion.identity;
            for(int i=0;i<22;i++)yield return null;
            app.Prefs.movementSpeed=3.2f;
            app.Router.Value=Vector2.up;
            float t=Time.unscaledTime;
            while(Time.unscaledTime-t<1.1f){yield return null;Sample("restart-entry");}
            app.Router.Value=Vector2.zero;
            t=Time.unscaledTime;
            while(Time.unscaledTime-t<.21f){yield return null;Sample("restart-pause");}
            var paused=app.actor.transform.position;
            app.Router.Value=Vector2.down;
            t=Time.unscaledTime;
            while(Time.unscaledTime-t<1.0f){yield return null;Sample("restart-reverse");}
            if(app.actor.transform.position.z>paused.z-2.4f)
                throw new Exception("Reversing after a short stop did not resume movement");
            app.Router.Value=Vector2.zero;
        }

        if(suite)
        {
            var flow=ReviewInterruptions(app,journey,profile,Sample,checks,label.Contains("-after-"));
            while(flow.MoveNext())yield return flow.Current;
        }

        var stairs=app.actor.GetComponent<R32Stairs>();
        if(!stairs||!stairs.proxy||stairs.method!=R32Stairs.Method.Proxy)
            throw new Exception("Approved stair proxy missing");
        var b=stairs.proxy.bounds;
        app.Motor.HardStop();
        Place(app,new Vector3(0,b.min.y+.05f,b.min.z-1.3f));
        app.actor.transform.rotation=Quaternion.identity;
        stairs.Select(stairs.method);
        app.Prefs.movementSpeed=3.2f;
        bool ascended=false,descended=false;
        app.Router.Value=Vector2.up;
        float end=Time.unscaledTime+20;
        bool ascentFrame=false;
        bool pausedOnStairs=false;
        while(app.actor.transform.position.z<b.max.z+.6f&&Time.unscaledTime<end)
        {
            yield return null;
            Sample("up");
            var state=animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            if(state==up){ascended=true;if(!ascentFrame&&app.actor.transform.position.y>b.min.y+.8f){
                SaveFrame(label+"-up");ascentFrame=true;}}
            if(stairPauseReview&&!pausedOnStairs&&state==up&&app.actor.transform.position.y>b.min.y+.65f)
            {
                pausedOnStairs=true;
                var before=app.actor.transform.position;
                app.Router.Value=Vector2.zero;
                float t=Time.unscaledTime;
                while(Time.unscaledTime-t<.36f){yield return null;Sample("stair-stop");}
                var stopped=app.actor.transform.position;
                while(Time.unscaledTime-t<.7f){yield return null;Sample("stair-stop");}
                if((stopped-app.actor.transform.position).sqrMagnitude>.025f*.025f||
                    stopped.y<before.y-.02f||stopped.z>before.z+.5f)
                    throw new Exception("Actor did not stay in place after stopping on the stair");
                app.Router.Value=Vector2.up;
            }
        }
        if(!ascended||app.actor.transform.position.y<b.max.y-.3f)throw new Exception("Ascent failed");
        if(stairPauseReview&&!pausedOnStairs)throw new Exception("No stair stop exercised");
        end=Time.unscaledTime+20;
        bool descentFrame=false;
        app.Router.Value=Vector2.down;
        while(app.actor.transform.position.z>b.min.z-1&&Time.unscaledTime<end)
        {
            yield return null;
            Sample("down");
            if(animator.GetCurrentAnimatorStateInfo(0).shortNameHash==down){
                descended=true;
                if(!descentFrame&&app.actor.transform.position.y<b.max.y-.8f){
                    SaveFrame(label+"-down");descentFrame=true;}}
        }
        app.Router.Value=Vector2.zero;
        if(!descended||app.actor.transform.position.y>b.min.y+.3f)throw new Exception("Descent failed");
        checks.Add(stairPauseReview?"Main stair up, stop, resume and down exercised with UXApp.":
            "Flat low speed, full walk, run, turn, stop and main stair up/down exercised with UXApp.");
        checks.Add($"Animation hashes: locomotion={State("Locomotion")} up={up} down={down} start={State("Start")} stop={State("Stop")} left={State("Turn Left")} right={State("Turn Right")}.");
        if(transitionReview)
        {
            if(!stairPauseReview)checks.Add("Short stop and reverse input resumed movement without changing the approved controller.");
            app.view.targetTexture=null;
            RenderTexture.ReleaseTemporary(target);
            File.WriteAllLines(Evidence+"mp3-motion-"+label+".csv",rows);
            File.WriteAllLines(Evidence+"mp3-motion-"+label+"-checks.txt",checks);
            yield break;
        }

        var locales=new[]{("vi","Cài đặt"),("en","Settings"),("zh-Hans","设置")};
        foreach(bool portrait in new[]{false,true})
        foreach(var (locale,heading) in locales)
        {
            int width=portrait?810:1440,height=portrait?1440:810;
            var safe=new Rect(31,25,width-62,height-75);
            app.OverrideViewport(width,height,safe);
            app.ChangeLocale(locale);
            app.OpenSettings();
            yield return null;
            if(!app.Hud.Texts.Any(t=>t.gameObject.activeInHierarchy&&t.text.Contains(heading)))
                throw new Exception("Settings localization missing "+locale);
            app.CloseSettings();
            if(app.SettingsOpen||app.Router.Value!=Vector2.zero)
                throw new Exception("Settings failed to release control");
        }
        checks.Add("Settings heading and control release checked in vi/en/zh-Hans, both viewport shapes with asymmetric Safe Area.");
        if(label.StartsWith("beta"))
        {
            journey.State.sound=true;
            var wind=journey.GetComponentsInChildren<AudioSource>().Single(a=>a.name=="Garden breeze");
            journey.SendMessage("OnApplicationPause",true);
            journey.SendMessage("OnApplicationFocus",true);
            for(int i=0;i<8;i++)yield return null;
            if(wind.volume>0)throw new Exception("Focus event restarted paused audio");
            journey.SendMessage("OnApplicationFocus",false);
            journey.SendMessage("OnApplicationPause",false);
            for(int i=0;i<8;i++)yield return null;
            if(wind.volume>0)throw new Exception("Resume bypassed focus audio gate");
            journey.SendMessage("OnApplicationFocus",true);
            for(int i=0;i<30;i++)yield return null;
            if(wind.volume<=.03f)throw new Exception("Foreground audio failed to resume");
            checks.Add("Simulated focus/pause orders remain muted until both gates allow playback.");
        }
        app.view.targetTexture=null;
        RenderTexture.ReleaseTemporary(target);
        File.WriteAllLines(Evidence+"mp3-motion-"+label+".csv",rows);
        File.WriteAllLines(Evidence+"mp3-motion-"+label+"-checks.txt",checks);
    }

    static IEnumerator ReviewInterruptions(UXApp app,MP1Journey journey,string profile,
        Action<string> sample,List<string> checks,bool requireStorageFix)
    {
        var router=app.Router;
        int finger=200;
        IEnumerator Hold(string name,float seconds)
        {
            float start=Time.unscaledTime;
            while(Time.unscaledTime-start<seconds){yield return null;sample(name);}
        }
        void Require(bool condition,string message)
        {
            if(!condition)throw new Exception(message);
            checks.Add(message);
        }

        app.Motor.HardStop();
        Place(app,new Vector3(0,.05f,-112));
        app.actor.transform.rotation=Quaternion.identity;
        app.Follow.Yaw=0;
        var warmup=Hold("hard-turn-warmup",.32f);
        while(warmup.MoveNext())yield return null;
        app.Prefs.movementSpeed=6.4f;
        app.Router.Value=Vector2.up;
        var phase=Hold("hard-turn-entry",1.3f);
        while(phase.MoveNext())yield return null;
        app.Router.Value=Vector2.down;
        phase=Hold("hard-turn-reverse",1.0f);
        while(phase.MoveNext())yield return null;
        app.Router.Value=Vector2.zero;

        foreach(bool portrait in new[]{false,true})
        {
            int width=portrait?810:1440,height=portrait?1440:810;
            app.OverrideViewport(width,height,new Rect(31,25,width-62,height-75));
            string shape=portrait?"portrait":"landscape";
            foreach(string interrupt in new[]{"settings","card","pinch"})
            {
                app.Motor.HardStop();
                Place(app,new Vector3(0,.05f,-112));
                var origin=app.MoveRegion.center;
                int first=++finger;
                var drag=origin+Vector2.up*router.Radius;
                router.Begin(first,origin);
                router.Drag(first,drag);
                router.Flush();
                if(router.Value.y<.95f)throw new Exception("Movement fixture failed "+shape);
                var move=Hold(shape+"-"+interrupt+"-entry",.6f);
                while(move.MoveNext())yield return move.Current;
                int second=++finger;
                if(interrupt=="settings")app.OpenSettings();
                else if(interrupt=="card")journey.OpenMapPoint(0);
                else
                {
                    var other=drag+Vector2.right*(.18f*Mathf.Min(width,height));
                    router.Begin(second,other);
                    router.Drag(first,drag-Vector2.right*30);
                    router.Drag(second,other+Vector2.right*30);
                    router.Flush();
                    if(!router.Pinching)throw new Exception("Pinch did not take over "+shape);
                    router.End(second,other+Vector2.right*30);
                }
                var position=app.actor.transform.position;
                var stopped=Hold(shape+"-"+interrupt+"-stop",.65f);
                while(stopped.MoveNext())yield return stopped.Current;
                if(interrupt=="settings")app.CloseSettings();
                else if(interrupt=="card")journey.Close();
                router.Drag(first,drag);
                router.Flush();
                Require(router.Value==Vector2.zero&&(app.actor.transform.position-position).sqrMagnitude<.0004f,
                    shape+" "+interrupt+" stops movement and holds the old contact inert.");
                router.End(first,drag,true);
                int fresh=++finger;
                router.Begin(fresh,origin);
                router.Drag(fresh,drag);
                var restart=Hold(shape+"-"+interrupt+"-resume",.36f);
                while(restart.MoveNext())yield return restart.Current;
                Require((app.actor.transform.position-position).sqrMagnitude>.18f,
                    shape+" "+interrupt+" accepts a fresh contact.");
                router.End(fresh,drag,true);
            }
        }

        string futurePath=profile+".future-settings";
        const string future="{\"version\":2,\"locale\":\"en\",\"futureField\":\"retain\"}";
        File.WriteAllText(futurePath,future);
        app.ReloadSettingsFrom(futurePath);
        app.SendMessage("OnApplicationPause",true);
        bool preserved=File.ReadAllText(futurePath)==future;
        checks.Add("Future Settings preserved on pause: "+preserved);

        string lockPath=profile+".lock-settings";
        app.ReloadSettingsFrom(lockPath);
        app.ChangeLocale("vi");
        string previous=File.ReadAllText(lockPath);
        bool writeHandled;
        bool localized;
        using(var locked=new FileStream(lockPath+".tmp",FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None))
        {
            try{app.ChangeLocale("en");writeHandled=true;}
            catch(IOException){writeHandled=false;}
            catch(UnauthorizedAccessException){writeHandled=false;}
            app.OpenSettings();
            yield return null;
            localized=app.Hud.Texts.Any(text=>text.gameObject.activeInHierarchy&&text.text=="Settings");
            app.CloseSettings();
        }
        bool unchanged=File.ReadAllText(lockPath)==previous;
        app.ChangeLocale("zh-Hans");
        bool retry=new SettingsStore(lockPath).Load().locale=="zh-Hans";
        checks.Add($"Settings file lock handled={writeHandled} UI usable={localized} old bytes intact={unchanged} retry={retry}");
        if(requireStorageFix&&(!preserved||!writeHandled||!localized||!unchanged||!retry))
            throw new Exception("Settings data protection and retry");
        app.SendMessage("OnApplicationPause",false);
    }
}
