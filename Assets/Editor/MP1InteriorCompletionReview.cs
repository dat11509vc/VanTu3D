using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.MP1;
using VanTu.UX00R02B;

[InitializeOnLoad]
public static partial class MP1InteriorCompletion
{
    const string ReviewKey = "mp1.interior-completion.review";
    static IEnumerator review;
    static bool alphaTargeted;
    static bool mp2;
    static bool sanctuaryProduction;
    static bool motionReview;
    static bool lightingReview;
    static int lastFrame = -1;
    static double deadline;

    static MP1InteriorCompletion() => EditorApplication.update += TickReview;

    public static void AlphaTargeted()
    {
        Review("alpha-targeted");
    }

    public static void Review()=>Review("interior");

    static void Review(string mode)
    {
        string profile = Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");
        if(string.IsNullOrEmpty(profile)||File.Exists(profile))throw new Exception("Fresh review fixture required");
        string body=(mode=="motion"||mode=="programme"||mode=="full-temple"||mode=="temple-slice")&&Environment.GetEnvironmentVariable("VT_MP3_BODY")=="male"
            ?CharacterProfile.Male:CharacterProfile.Female;
        if(!CharacterProfile.TryCreate("Khách tham quan",body,"short","linen",out var value))
            throw new Exception("Invalid fixture");
        File.WriteAllText(profile,JsonUtility.ToJson(value));
        Environment.SetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH",profile+".journey");
        EditorSceneManager.OpenScene(Scene);
        SessionState.SetString(ReviewKey,profile);
        SessionState.SetBool(ReviewKey+".alpha",mode=="alpha-targeted");
        SessionState.SetBool(ReviewKey+".mp2",mode=="mp2");
        SessionState.SetBool(ReviewKey+".production",mode=="sanctuary-production");
        SessionState.SetBool(ReviewKey+".motion",mode=="motion");
        SessionState.SetBool(ReviewKey+".lighting",mode=="lighting");
        SessionState.SetBool(ReviewKey+".experience",mode=="experience");
        SessionState.SetBool(ReviewKey+".expansion",mode=="expansion");
        SessionState.SetBool(ReviewKey+".programme",mode=="programme");
        SessionState.SetBool(ReviewKey+".full-temple",mode=="full-temple");
        SessionState.SetBool(ReviewKey+".temple-slice",mode=="temple-slice");
        SessionState.SetBool(ReviewKey+".departure",mode=="departure");
        SessionState.SetBool(ReviewKey+".touch-residency",mode=="touch-residency");
        SessionState.SetBool(ReviewKey+".map-reader",mode=="map-reader");
        SessionState.SetBool(ReviewKey+".ceramic-altar",mode=="ceramic-altar"|| mode=="carved-altar");
        SessionState.SetBool(ReviewKey+".carved-altar",mode=="carved-altar");
        SessionState.SetBool(ReviewKey+".water-ewer",mode=="water-ewer");
        SessionState.SetBool(ReviewKey+".ceramic-lamps",mode=="ceramic-lamps");
        SessionState.SetBool(ReviewKey+".censer-incense",mode=="censer-incense");
        SessionState.SetBool(ReviewKey+".fruit-plate",mode=="fruit-plate");
        SessionState.SetBool(ReviewKey+".original-fruit",mode=="original-fruit");
        SessionState.SetBool(ReviewKey+".golden-buddha",mode=="golden-buddha");
        SessionState.SetBool(ReviewKey+".public-guest-room",mode=="public-guest-room");
        SessionState.SetBool(ReviewKey+".courtyard-incense",mode=="courtyard-incense");
        SessionState.SetBool(ReviewKey+".chant-instruments",mode=="chant-instruments");
        SessionState.SetBool(ReviewKey+".pond-avalokitesvara",mode=="pond-avalokitesvara");
        SessionState.SetBool(ReviewKey+".pond-censer",mode=="pond-censer");
        SessionState.SetBool(ReviewKey+".north-worship-table",mode=="north-worship-table"||mode=="north-worship-figure"||mode=="north-worship-light");
        SessionState.SetBool(ReviewKey+".north-worship-figure",mode=="north-worship-figure");
        SessionState.SetBool(ReviewKey+".north-worship-light",mode=="north-worship-light");
        SessionState.SetBool(ReviewKey+".approved-worship",mode=="approved-worship");
        SessionState.SetBool(ReviewKey+".approved-worship-aisles",mode=="approved-worship-aisles");
        SessionState.SetBool(ReviewKey+".approved-worship-porches",mode=="approved-worship-porches");
        SessionState.SetBool(ReviewKey+".worship-open",mode=="worship-open");
        SessionState.SetBool(ReviewKey+".d2-flower-offering",mode=="d2-flower-offering");
        SessionState.SetBool(ReviewKey+".nt1-table-offerings",mode=="nt1-table-offerings");
        SessionState.SetBool(ReviewKey+".vinh-nghiem-censer", mode=="vinh-nghiem-censer");
        EditorApplication.EnterPlaymode();
    }

    static void TickReview()
    {
        string path = SessionState.GetString(ReviewKey,"");
        if(path==""||!Application.isPlaying||lastFrame==Time.frameCount)return;
        lastFrame=Time.frameCount;
        try
        {
            if(review==null)
            {
                var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
                var journey=UnityEngine.Object.FindAnyObjectByType<MP1Journey>();
                if(!app||!app.Ready||!journey||!journey.Initialized)return;
                alphaTargeted=SessionState.GetBool(ReviewKey+".alpha",false);
                mp2=SessionState.GetBool(ReviewKey+".mp2",false);
                sanctuaryProduction=SessionState.GetBool(ReviewKey+".production",false);
                motionReview=SessionState.GetBool(ReviewKey+".motion",false);
                lightingReview=SessionState.GetBool(ReviewKey+".lighting",false);
                bool expansion=SessionState.GetBool(ReviewKey+".expansion",false);
                review=SessionState.GetBool(ReviewKey+".public-guest-room",false)?ComparePublicGuestRoom(app):
                    SessionState.GetBool(ReviewKey+".golden-buddha",false)?CompareGoldenBuddha(app):
                    SessionState.GetBool(ReviewKey+".original-fruit",false)?CompareOriginalFruit(app):
                    SessionState.GetBool(ReviewKey+".vinh-nghiem-censer",false)?CompareVinhNghiemCenser(app):
                    SessionState.GetBool(ReviewKey+".pond-avalokitesvara",false)?ComparePondAvalokitesvara(app):
                    SessionState.GetBool(ReviewKey+".pond-censer",false)?ComparePondCenser(app):
                    SessionState.GetBool(ReviewKey+".approved-worship",false)?CompareApprovedWorship(app):
                    SessionState.GetBool(ReviewKey+".approved-worship-aisles",false)?ReviewApprovedWorshipAisles(app):
                    SessionState.GetBool(ReviewKey+".approved-worship-porches",false)?ReviewWorshipPorchViews(app):
                    SessionState.GetBool(ReviewKey+".worship-open",false)?ReviewOpenWorship(app):
                    SessionState.GetBool(ReviewKey+".d2-flower-offering",false)?CompareD2FlowerOffering(app):
                    SessionState.GetBool(ReviewKey+".nt1-table-offerings",false)?CompareNT1TableOfferings(app):
                    SessionState.GetBool(ReviewKey+".north-worship-table",false)?CompareNorthWorshipTable(app,
                        SessionState.GetBool(ReviewKey+".north-worship-figure",false),SessionState.GetBool(ReviewKey+".north-worship-light",false)):
                    SessionState.GetBool(ReviewKey+".chant-instruments",false)?CompareChantInstruments(app):
                    SessionState.GetBool(ReviewKey+".courtyard-incense",false)?CompareCourtyardIncense(app):
                    SessionState.GetBool(ReviewKey+".fruit-plate",false)?CompareFruitPlate(app):
                    SessionState.GetBool(ReviewKey+".censer-incense",false)?CompareCenserIncense(app):
                    SessionState.GetBool(ReviewKey+".ceramic-lamps",false)?CompareCeramicLamps(app):
                    SessionState.GetBool(ReviewKey+".water-ewer",false)?CompareWaterEwer(app):
                    SessionState.GetBool(ReviewKey+".ceramic-altar",false)?CompareCeramicAltar(app,path):
                    SessionState.GetBool(ReviewKey+".map-reader",false)?ReviewMapReader(app,journey,path):
                    SessionState.GetBool(ReviewKey+".touch-residency",false)?ReviewTouchResidency(app,journey,path):
                    SessionState.GetBool(ReviewKey+".departure",false)?ReviewDeparture(app,journey,path):
                    SessionState.GetBool(ReviewKey+".temple-slice",false)?ReviewTempleSlice(app,journey,path):SessionState.GetBool(ReviewKey+".full-temple",false)?ReviewFullTemple(app,journey,path):SessionState.GetBool(ReviewKey+".programme",false)?ReviewProgramme(app,journey,path):expansion||SessionState.GetBool(ReviewKey+".experience",false)?ReviewExperience(app,journey,path,expansion):lightingReview?ReviewBetaLighting(app,path):motionReview?ReviewBetaMotion(app,journey,path):sanctuaryProduction?ReviewSanctuaryProduction(app,journey,path):mp2?ReviewSanctuary(app,journey,path):alphaTargeted?AlphaTargetedVisit(app,path):Compare(app,journey,path);
                deadline=EditorApplication.timeSinceStartup+350;
            }
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Interior capture deadline");
            if(review.MoveNext())return;
            (review as IDisposable)?.Dispose();
            SessionState.EraseString(ReviewKey);
            EditorApplication.Exit(0);
        }
        catch(Exception e)
        {
            (review as IDisposable)?.Dispose();
            Debug.LogException(e);
            SessionState.EraseString(ReviewKey);
            EditorApplication.Exit(8);
        }
    }

    static void Place(UXApp app,Vector3 foot)
    {
        app.actor.enabled=false;
        app.actor.transform.position=foot;
        app.actor.enabled=true;
        Physics.SyncTransforms();
    }

    static void Picture(Camera camera,string name,int width,int height)
    {
        var target=RenderTexture.GetTemporary(width,height,24);
        var previous=RenderTexture.active;
        camera.targetTexture=target;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            Canvas.ForceUpdateCanvases();
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
            RenderPipeline.SubmitRenderRequest(camera,request);
            RenderPipeline.SubmitRenderRequest(camera,request);
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,width,height),0,0);
            image.Apply();
            File.WriteAllBytes(Evidence+"Views/"+(lightingReview?"mp3-lighting-":motionReview?"mp3-motion-":sanctuaryProduction?"mp2-production-":mp2?"mp2-":alphaTargeted?"alpha-":"interior-completion-")+name+".png",image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            camera.targetTexture=null;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(image);
        }
    }

    static IEnumerator AlphaTargetedVisit(UXApp app,string profile)
    {
        app.ReloadSettingsFrom(profile+".settings");
        var pipeline=QualitySettings.renderPipeline;
        app.enabled=false;
        QualitySettings.renderPipeline=pipeline;
        var camera=app.view;
        camera.enabled=false;
        ShaderUtil.allowAsyncCompilation=false;
        var proxy=GameObject.Find("NT1 front wall camera bound");
        var facade=proxy.GetComponent<MeshRenderer>().bounds;
        var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
        if(proxy.GetComponent<Collider>()||proxy.GetComponent<Renderer>().enabled)
            throw new Exception("Camera facade bound affects rendering or movement");
        var lines=new List<string>();
        foreach(bool portrait in new[]{false,true})
        {
            int width=portrait?810:1440,height=portrait?1440:810;
            app.OverrideViewport(width,height,new Rect(0,0,width,height));
            Place(app,new Vector3(0,.488f,225.36f-148));
            app.Follow.Yaw=180;
            app.Follow.Pitch=13;
            for(int i=0;i<120;i++)
            {
                app.Follow.Tick(1f/60,portrait,false,Vector3.zero);
                clearance.Resolve(1f/60);
                yield return null;
            }
            float site=camera.transform.position.z+148;
            if(camera.transform.position.z>=facade.min.z-.035f||clearance.ObservedLength<.35f)
                throw new Exception("NT1 camera inside facade or collapsed at "+site);
            lines.Add(FormattableString.Invariant(
                $"NT1 {width}x{height} camera site={site:F3} face={facade.min.z+148:F3} boom={clearance.ObservedLength:F3}"));
            Picture(camera,portrait?"nt1-portrait-after":"nt1-landscape-after",width,height);
            // Verify the settled pose is stable while an orbit clears each end of the porch.
            foreach(float yaw in new[]{135f,90f,45f,0f,-45f,-90f,-135f,-180f})
            {
                app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,yaw);
                for(int i=0;i<30;i++)
                {
                    app.Follow.Tick(1f/60,portrait,false,Vector3.zero);
                    clearance.Resolve(1f/60);
                    if(facade.Contains(camera.transform.position))
                        throw new Exception("NT1 orbit entered facade");
                    yield return null;
                }
            }
        }
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        var views=new (string,Vector3,Vector3)[]
        {
            ("entry",new(0,5.265f,25),new(0,7.4f,48.2f)),
            ("roof",new(0,5.265f,34),new(1.5f,20,43.2f)),
            ("rear",new(-1.1f,5.265f,44),new(.5f,6,49.2f)),
            ("aisle",new(13.9f,5.265f,32.7f),new(14.2f,8.5f,48.1f))
        };
        foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>())canvas.enabled=false;
        foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
        var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();
        if(courses)courses.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();
        if(stone)stone.eye=camera.transform;
        camera.fieldOfView=58;
        foreach(var (name,eye,aim) in views)
        {
            Place(app,eye-Vector3.up*1.65f);
            camera.transform.position=eye;
            camera.transform.LookAt(aim);
            if(courses)courses.Inspect(eye);
            for(int i=0;i<24;i++)yield return null;
            while(stone&&stone.Busy)yield return null;
            var restore=MP1AlphaLighting.RestoreBaselineForCapture();
            try{Picture(camera,name+"-before",1440,810);}
            finally{restore();}
            Picture(camera,name+"-after",1440,810);
        }
        File.WriteAllLines(Evidence+"alpha-targeted-checks.txt",lines);
    }

    static IEnumerator Compare(UXApp app,MP1Journey journey,string profile)
    {
        app.ReloadSettingsFrom(profile+".settings");
        var pipeline=QualitySettings.renderPipeline;
        app.enabled=false;
        QualitySettings.renderPipeline=pipeline;
        var camera=app.view;
        camera.enabled=false;
        var root=GameObject.Find(WorkName);
        if(!root)throw new Exception("Completion missing in saved scene");
        var body=Study("CB1 Body").gameObject;
        var stand=Study("CB1 Stand").gameObject;
        if(body.activeSelf||stand.activeSelf)throw new Exception("Neutral study still visible");
        var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();
        if(courses)courses.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();
        if(stone)stone.eye=camera.transform;
        ShaderUtil.allowAsyncCompilation=false;
        var views=new (string name,Vector3 eye,Vector3 aim)[]
        {
            ("entry",new(0,5.265f,25),new(0,7.4f,48.2f)),
            ("diagonal",new(-6.4f,5.265f,34),new(9.2f,10.5f,45.1f)),
            ("roof",new(0,5.265f,34),new(1.5f,20,43.2f)),
            ("main-bay",new(0,5.265f,39.8f),new(0,6.6f,49.1f)),
            ("east",new(13.9f,5.265f,32.7f),new(14.2f,8.5f,48.1f)),
            ("west",new(-13.9f,5.265f,32.7f),new(-14.2f,8.5f,48.1f)),
            ("rear",new(-1.1f,5.265f,44.0f),new(.5f,5.2f,49.2f)),
            ("wall-east",new(20.1f,5.265f,35.5f),new(23.9f,4.9f,42.4f))
        };
        void ComparePair(string id,int w,int h)
        {
            root.SetActive(false);body.SetActive(true);stand.SetActive(true);
            Picture(camera,"before-"+id,w,h);
            root.SetActive(true);body.SetActive(false);stand.SetActive(false);
            Picture(camera,"after-"+id,w,h);
        }
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach(var canvas in canvases)canvas.enabled=false;
        var avatar=app.actor.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
        foreach(var renderer in avatar)renderer.enabled=false;
        camera.aspect=1440f/810;
        camera.fieldOfView=58;
        foreach(var view in views)
        {
            Place(app,view.eye-Vector3.up*1.65f);
            camera.transform.position=view.eye;
            camera.transform.LookAt(view.aim);
            if(courses)courses.Inspect(view.eye);
            for(int i=0;i<24;i++)yield return null;
            while(stone&&stone.Busy)yield return null;
            ComparePair(view.name,1440,810);
        }
        foreach(var canvas in canvases)canvas.enabled=true;
        foreach(var renderer in avatar)renderer.enabled=true;
        var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
        foreach(bool portrait in new[]{false,true})
        {
            int w=portrait?810:1440,h=portrait?1440:810;
            app.OverrideViewport(w,h,new Rect(0,0,w,h));
            Place(app,new Vector3(0,Floor,39.5f));
            app.Follow.Yaw=0;
            app.Follow.Pitch=-5;
            for(int i=0;i<80;i++)
            {
                app.Follow.Tick(1f/60,portrait,false,Vector3.zero);
                if(clearance)clearance.Resolve(1f/60);
                yield return null;
            }
            if(courses)courses.Inspect(camera.transform.position);
            ComparePair(portrait?"play-portrait":"play-landscape",w,h);
        }

        var voices=journey.GetComponentsInChildren<AudioSource>().Select(s=>s.name).OrderBy(x=>x).ToArray();
        if(!voices.SequenceEqual(new[]{"Bell response","Garden birds","Garden breeze"}))
            throw new Exception("Unexpected MP1 audio: "+string.Join(", ",voices));

        var route=Walk(app);
        while(route.MoveNext())yield return route.Current;
        var platform=root.transform.Find("Rear architectural stone podium").GetComponent<Collider>();
        if(!platform.Raycast(new Ray(new Vector3(0,3.78f,46),Vector3.forward),out var contact,2f))
            throw new Exception("Missing podium front contact");
        if(!platform.Raycast(new Ray(new Vector3(0,5,48),Vector3.down),out var top,2f))
            throw new Exception("Missing podium top contact");
        // Walk straight into the raised edge and ensure the controller stops or climbs above it.
        Place(app,new Vector3(0,Floor,45.5f));
        var motor=new LocalMotor(app.actor){Speed=3.2f};
        for(int i=0;i<80;i++){motor.SetIntent(Vector2.up,0);motor.Tick(1f/60);}
        var position=app.actor.transform.position;
        if(position.z>platform.bounds.min.z+.03f && position.y<top.point.y-.025f)
            throw new Exception("Actor penetrated podium "+position);
        File.WriteAllText(Evidence+"interior-completion-review.txt",
            $"10 paired views from saved MP1Visit. Same pose/lighting for each pair.\n"+
            $"Podium front={contact.point:F3}, top={top.point:F3}, approached with LocalMotor to {position:F3}.\n"+
            $"Runtime sources: {string.Join(", ",voices)}.\n");
    }

    static IEnumerator Walk(UXApp app)
    {
        var actor=app.actor;
        var points=new Vector2[]{new(0,23.6f),new(0,44),new(14,44),new(21,44),
            new(21,33.1f),new(14,33.1f),new(14,43.5f),new(-14,43.5f),
            new(-21,43.5f),new(-21,33.1f),new(-14,33.1f),new(0,33.1f),
            new(0,46.35f),new(0,23.6f)};
        Place(app,new Vector3(points[0].x,3.68f,points[0].y));
        var motor=new LocalMotor(actor){Speed=3.2f};
        for(int i=0;i<30;i++)motor.Tick(1f/60);
        float distance=0;
        var rows=new List<string>{"station,x,z,foot_y,distance_m"};
        for(int i=1;i<points.Length;i++)
        {
            bool reached=false;
            for(int step=0;step<1800;step++)
            {
                var p=actor.transform.position;
                var offset=points[i]-new Vector2(p.x,p.z);
                if(offset.magnitude<.09f){reached=true;break;}
                motor.SetIntent(offset.normalized,0);
                motor.Tick(1f/60);
                var q=actor.transform.position;
                distance+=new Vector2(q.x-p.x,q.z-p.z).magnitude;
                if(q.y<3.5f||q.y>3.85f)throw new Exception("Interior route height "+q);
                if(step%30==0)yield return null;
            }
            if(!reached)throw new Exception($"Interior route stopped at station {i} {actor.transform.position}");
            motor.HardStop();
            var end=actor.transform.position;
            rows.Add(FormattableString.Invariant($"{i},{end.x:F4},{end.z:F4},{end.y:F4},{distance:F4}"));
            File.WriteAllLines(Evidence+"interior-completion-route.csv",rows);
        }
    }
}
