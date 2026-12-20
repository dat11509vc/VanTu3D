using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string ProductionName="MP2 | central sanctuary finish";
    const string ProductionAssets="Assets/GableApproach/Interior/MP2/Production";

    static MeshRenderer PriorRenderer(string name)
    {
        var root=GameObject.Find(Sanctuary);
        return root.transform.Find(name).GetComponent<MeshRenderer>();
    }

    static MeshRenderer[] PriorSurfaces() => new[]
    {
        PriorRenderer("Recessed lime field"),
        PriorRenderer("Recessed side panels"),
        PriorRenderer("Podium base course and floor inlay"),
        GameObject.Find("Rear architectural stone podium").GetComponent<MeshRenderer>()
    };

    // The finish models diffuse bounce from the open south entry as a fixed vertex field.
    // This shares the existing single-texture interior shader and doesn't change scene lighting.
    static Color LimeBounce(Vector3 p,Vector3 n)
    {
        float width=Mathf.Clamp01(Mathf.Abs(p.x)/2.42f);
        float height=Mathf.InverseLerp(4.60f,8.95f,p.y);
        float bounce=.37f+.14f*(1-width*width)*Mathf.Exp(-Mathf.Pow((height-.34f)*2.15f,2))
            -.025f*height;
        return new Color(bounce*1.01f,bounce,bounce*.98f,1);
    }

    static void MakeLimeField(Transform parent,Material material)
    {
        var panel=new Assembly(LimeBounce);
        const float half=2.388f, bottom=4.626f, top=8.924f, front=49.075f;
        Slab(panel,-2.41f,2.41f,4.60f,8.95f,49.078f,49.32f,.025f);
        for(int row=0;row<10;row++)
        for(int col=0;col<12;col++)
        {
            float x0=Mathf.Lerp(-half,half,col/12f), x1=Mathf.Lerp(-half,half,(col+1)/12f);
            float y0=Mathf.Lerp(bottom,top,row/10f), y1=Mathf.Lerp(bottom,top,(row+1)/10f);
            panel.Polygon(new[]{new Vector3(x0,y0,front),new(x0,y1,front),new(x1,y1,front),
                new(x1,y0,front)},Vector3.back,Vector3.up);
        }
        panel.Store(parent,"Lime field with indirect daylight",material,ProductionAssets);
    }

    static void MakeTimberInfill(Transform parent,Material timber,Material recessed)
    {
        var trim=new Assembly();
        var boards=new Assembly();
        foreach(int side in new[]{-1,1})
        {
            float lo=Mathf.Min(side*2.55f,side*2.93f),hi=Mathf.Max(side*2.55f,side*2.93f);
            Slab(boards,lo,hi,4.63f,9.07f,49.122f,49.297f,.024f);
            foreach((float y0,float y1) in new[]{(4.91f,6.64f),(6.94f,8.63f)})
            {
                Slab(boards,lo+.027f,hi-.027f,y0,y1,49.082f,49.131f,.017f);
                foreach(float x in new[]{lo+.036f,hi-.036f})
                    trim.Beam(new(x,y0,49.069f),new(x,y1,49.069f),.036f,.035f,.007f);
                foreach(float y in new[]{y0,y1})
                    trim.Beam(new(lo+.020f,y,49.069f),new(hi-.020f,y,49.069f),.035f,.044f,.007f);
            }
        }
        // Shallow timber lining above the retained MP2 head rail, between the older outer posts.
        Slab(boards,-2.94f,2.94f,9.36f,10.36f,49.113f,49.299f,.036f);
        foreach(float center in new[]{-1.91f,0f,1.91f})
            Slab(boards,center-.872f,center+.872f,9.535f,10.182f,49.066f,49.133f,.029f);
        foreach(float x in new[]{-2.95f,-.955f,.955f,2.95f})
            trim.Beam(new(x,9.35f,49.044f),new(x,10.38f,49.044f),.085f,.095f,.016f);
        trim.Beam(new(-3.05f,9.425f,49.021f),new(3.05f,9.425f,49.021f),.095f,.11f,.018f);
        trim.Beam(new(-3.05f,10.348f,49.021f),new(3.05f,10.348f,49.021f),.14f,.16f,.029f);
        trim.Store(parent,"Upper rails and panel beads",timber,ProductionAssets);
        boards.Store(parent,"Rebated timber wall panels",recessed,ProductionAssets);
    }

    static void MakeStonePlatform(Transform parent,Material ashlar,Material edge)
    {
        var blocks=new Assembly();
        var trim=new Assembly();
        // Cladding remains within the original platform's footprint and height.
        Slab(trim,-2.62f,2.62f,3.610f,3.852f,47.143f,49.258f,.024f);
        Slab(trim,-2.685f,2.685f,3.608f,3.667f,47.102f,49.258f,.013f);
        float[] courses={-2.664f,-1.58f,-.52f,.52f,1.58f,2.664f};
        for(int i=1;i<courses.Length;i++)
            Slab(blocks,courses[i-1]+.004f,courses[i]-.004f,3.661f,3.856f,47.113f,47.255f,.017f);
        foreach(int side in new[]{-1,1})
        for(int i=0;i<3;i++)
        {
            float x0=side<0?-2.664f:2.52f,x1=side<0?-2.52f:2.664f;
            float z0=Mathf.Lerp(47.255f,49.26f,i/3f),z1=Mathf.Lerp(47.255f,49.26f,(i+1)/3f);
            Slab(blocks,x0,x1,3.661f,3.856f,z0+.004f,z1-.004f,.016f);
        }
        Slab(trim,-2.72f,2.72f,3.84f,3.899f,47.071f,49.26f,.019f);
        // Support the fine stone joints with a dark continuous bed under the cap.
        Slab(trim,-2.716f,2.716f,3.893f,3.950f,47.081f,49.257f,.015f);
        float[] front={-2.74f,-1.37f,0,1.37f,2.74f};
        float[] rear={-2.74f,-2.05f,-.69f,.69f,2.05f,2.74f};
        foreach(var (xs,z0,z1) in new[]{(front,47.06f,48.14f),(rear,48.14f,49.26f)})
        {
            for(int i=1;i<xs.Length;i++)
            {
                float x0=xs[i-1]+(i==1?0:.003f),x1=xs[i]-(i==xs.Length-1?0:.003f);
                Slab(blocks,x0,x1,3.891f,3.966f,z0+.002f,z1-.002f,.013f);
            }
        }
        // Inlay follows the existing rear stone floor at walking height.
        Slab(trim,-2.72f,2.72f,3.600f,3.611f,46.883f,47.058f,.002f);
        trim.Store(parent,"Podium bedding nosing and floor junction",edge,ProductionAssets);
        blocks.Store(parent,"Dressed stone podium facing and slabs",ashlar,ProductionAssets);
    }

    public static void BuildSanctuaryProduction()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        var previous=PriorSurfaces();
        var podium=previous.Last().bounds;
        if(previous.Any(r=>!r.enabled)||Mathf.Abs(podium.min.z-47.06f)>.01f||
            Mathf.Abs(podium.max.y-3.966f)>.01f||GameObject.Find(ProductionName)||
            AssetDatabase.IsValidFolder(ProductionAssets))
            throw new Exception("Expected MP2 sanctuary baseline and empty production destination");
        if(AssetDatabase.GetDependencies(Scene,true).Any(path=>path.StartsWith(StudyAssets)))
            throw new Exception("Study dependency in production");
        AssetDatabase.CreateFolder(SanctuaryAssets,"Production");
        var root=new GameObject(ProductionName);
        Material Make(string name,string source,Color tint)=>Finish(name,source,tint,ProductionAssets);
        const string Wood="Assets/PostArtLab/SP1 Shaft finish.asset";
        const string Stone="Assets/RearScreenLab/Stone.mat";
        MakeLimeField(root.transform,Make("Soft mineral plaster","Assets/RearScreenLab/Lime.mat",new Color(.55f,.59f,.61f,1)));
        MakeTimberInfill(root.transform,Make("Oiled timber rails",Wood,new Color(.72f,.76f,.75f,1)),
            Make("Recessed oiled boards",Wood,new Color(.56f,.61f,.60f,1)));
        MakeStonePlatform(root.transform,Make("Dressed blue grey stone",Stone,new Color(.95f,.98f,.97f,1)),
            Make("Recessed stone bedding",Stone,new Color(.64f,.71f,.74f,1)));

        var mount=new GameObject("A | future artwork placement datum").transform;
        mount.SetParent(root.transform,false);
        mount.localPosition=new Vector3(0,3.966f,48.13f);
        foreach(var r in previous)r.enabled=false;
        // Keep the original colliders and camera volumes, even when their old visible skins are off.
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Cannot save sanctuary production");
        File.WriteAllLines(Evidence+"mp2-production-geometry.txt",
            root.GetComponentsInChildren<MeshFilter>().Select(m=>$"{m.name} | {m.sharedMesh.triangles.Length/3} tris | {m.sharedMesh.bounds}")
            .Append("A datum world (0, 3.966, 48.130), reserved x=-1.80..1.80 and z=47.54..48.72")
            .Append("Original podium and lining collider objects retained. Only the four superseded renderers are disabled."));
    }

    public static void SanctuaryProductionReview()=>Review("sanctuary-production");

    static IEnumerator ReviewSanctuaryProduction(UXApp app,MP1Journey journey,string profile)
    {
        var root=GameObject.Find(ProductionName);
        if(!root||AssetDatabase.GetDependencies(Scene,true).Any(path=>path.StartsWith(StudyAssets))||
            UnityEngine.Object.FindObjectsByType<Transform>().Any(t=>t.name.StartsWith("MP2 Study ")))
            throw new Exception("Sanctuary scene or study isolation invalid");
        var prior=PriorSurfaces();
        if(prior.Any(r=>r.enabled))throw new Exception("Old and new surfaces are both visible");
        var output=new List<string>();
        app.ReloadSettingsFrom(profile+".settings");
        app.TestMode=true;
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        Place(app,new Vector3(0,3.64f,33.5f));
        journey.State.guide=true;
        var original=JsonUtility.ToJson(journey.State);
        for(int i=0;i<20;i++)yield return null;
        if(!journey.Buttons.TryGetValue("info",out var info)||journey.Nearest!=4)
            throw new Exception("Main hall information unavailable");
        info.onClick.Invoke();
        if(!journey.PanelOpen||!app.ExplorationOpen)throw new Exception("Main hall card did not open");
        journey.Buttons["close"].onClick.Invoke();
        if(journey.PanelOpen||app.ExplorationOpen)throw new Exception("Main hall card did not release control");
        app.OpenSettings();
        if(!app.SettingsOpen)throw new Exception("Settings did not open");
        app.CloseSettings();
        if(app.SettingsOpen||app.Router.Value!=Vector2.zero||JsonUtility.ToJson(journey.State)!=original)
            throw new Exception("Settings exit or visitor state regression");
        output.Add("Main hall hint, card and Settings open/close restore control without progress mutation.");
        var audio=journey.GetComponentsInChildren<AudioSource>().Select(a=>a.name).OrderBy(n=>n).ToArray();
        if(!audio.SequenceEqual(new[]{"Bell response","Garden birds","Garden breeze"}))
            throw new Exception("Unexpected audio sources");
        output.Add("Audio sources: "+string.Join(", ",audio));

        var pipeline=QualitySettings.renderPipeline;
        app.enabled=false;
        QualitySettings.renderPipeline=pipeline;
        var camera=app.view;
        camera.enabled=false;
        ShaderUtil.allowAsyncCompilation=false;
        var walk=WalkSanctuary(app,"mp2-production-route.csv");
        while(walk.MoveNext())yield return walk.Current;
        Place(app,new Vector3(0,3.635f,44.8f));
        var motor=new LocalMotor(app.actor){Speed=3.2f};
        for(int i=0;i<100;i++){motor.SetIntent(Vector2.up,0);motor.Tick(1f/60);}
        var podium=prior.Last().GetComponent<BoxCollider>();
        var foot=app.actor.transform.position;
        if(foot.z>podium.bounds.min.z-app.actor.radius+.065f||foot.z<podium.bounds.min.z-app.actor.radius-.12f)
            throw new Exception("Unexpected platform stop "+foot);
        output.Add(Inv($"Actor stop z={foot.z:F3}, face={podium.bounds.min.z:F3}, floor={foot.y:F3}."));
        var wall=GameObject.Find("Recessed lime field").GetComponent<BoxCollider>();
        if(!wall.Raycast(new Ray(new Vector3(0,6.1f,48f),Vector3.forward),out var wallHit,1.5f))
            throw new Exception("Rear face does not block");
        output.Add(Inv($"Rear panel contact at z={wallHit.point.z:F3}."));

        var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
        foreach(bool portrait in new[]{false,true})
        {
            int w=portrait?810:1440,h=portrait?1440:810;
            app.OverrideViewport(w,h,new Rect(0,0,w,h));
            Place(app,new Vector3(0,3.635f,43.8f));
            app.Follow.Pitch=-7;
            foreach(float yaw in new[]{0f,45f,90f,135f,180f,225f,270f,315f,360f})
            {
                app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,yaw);
                for(int i=0;i<48;i++)
                {
                    app.Follow.Tick(1f/60,portrait,false,Vector3.zero);
                    clearance.Resolve(1f/60);
                    if(wall.bounds.Contains(camera.transform.position)||podium.bounds.Contains(camera.transform.position))
                        throw new Exception("Camera enters sanctuary contact");
                    yield return null;
                }
                if(yaw==0)
                    ProductionPair(camera,root,prior,portrait?"play-portrait":"play-landscape",w,h);
            }
            output.Add($"Gameplay camera orbit {w}x{h} completed.");
        }

        foreach(var c in UnityEngine.Object.FindObjectsByType<Canvas>())c.enabled=false;
        var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();
        if(courses)courses.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();
        if(stone)stone.eye=camera.transform;
        Place(app,new Vector3(1.9f,3.635f,43.8f));
        camera.aspect=16f/9;
        camera.fieldOfView=55;
        var views=new (string name,Vector3 eye,Vector3 aim)[]
        {
            ("entry",new(0,5.265f,25),new(0,6.65f,48.8f)),
            ("middle",new(0,5.265f,37.3f),new(0,6.55f,48.8f)),
            ("diagonal",new(-5.7f,5.265f,40.2f),new(0,6.0f,48.5f)),
            ("east",new(6.15f,5.265f,46.63f),new(.3f,6.0f,48.1f)),
            ("west",new(-6.15f,5.265f,46.63f),new(-.3f,6.0f,48.1f)),
            ("stone",new(0,5.265f,43.55f),new(0,4.1f,48.1f))
        };
        foreach(var v in views)
        {
            camera.transform.position=v.eye;
            camera.transform.LookAt(v.aim);
            if(courses)courses.Inspect(v.eye);
            for(int i=0;i<22;i++)yield return null;
            while(stone&&stone.Busy)yield return null;
            ProductionPair(camera,root,prior,v.name,1440,810);
        }
        camera.transform.position=views[1].eye;
        camera.transform.LookAt(views[1].aim);
        var rt=RenderTexture.GetTemporary(1280,720,24);
        camera.targetTexture=rt;
        camera.enabled=true;
        var metrics=new List<string>{"case,frame,draw_calls,setpass,triangles,scenes,gpu_ns"};
        using var gpu=ProfilerRecorder.StartNew(ProfilerCategory.Render,"GPU Frame Time",1);
        foreach(bool after in new[]{false,true})
        {
            SetSanctuarySurfaces(root,prior,after);
            for(int i=0;i<30;i++)yield return null;
            for(int i=0;i<40;i++)
            {
                yield return null;
                metrics.Add(Inv($"{(after?"production":"prior")},{i},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles},{SceneManager.sceneCount},{(gpu.Valid?gpu.LastValue:-1)}"));
            }
        }
        camera.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
        File.WriteAllLines(Evidence+"mp2-production-render.csv",metrics);
        File.WriteAllLines(Evidence+"mp2-production-checks.txt",output);
    }

    static void SetSanctuarySurfaces(GameObject root, MeshRenderer[] prior,bool production)
    {
        root.SetActive(production);
        foreach(var renderer in prior)renderer.enabled=!production;
    }

    static void ProductionPair(Camera camera,GameObject root,MeshRenderer[] prior,string name,int w,int h)
    {
        SetSanctuarySurfaces(root,prior,false);
        try{Picture(camera,"before-"+name,w,h);}
        finally{SetSanctuarySurfaces(root,prior,true);}
        Picture(camera,"after-"+name,w,h);
    }
}
