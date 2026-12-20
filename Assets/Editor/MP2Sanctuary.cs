using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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
    const string Sanctuary = "MP2 | sanctuary architectural lining";
    const string SanctuaryAssets = "Assets/GableApproach/Interior/MP2";
    const string StudyAssets = "Assets/Editor/MP2LayoutStudies";

    static void Slab(Assembly assembly, float x0, float x1, float y0, float y1,
        float z0, float z1, float bevel)
    {
        assembly.Beam(new((x0+x1)/2,(y0+y1)/2,z0),
            new((x0+x1)/2,(y0+y1)/2,z1),x1-x0,y1-y0,bevel);
    }

    static BoxCollider Contact(GameObject host, Vector3 min, Vector3 max)
    {
        var box=host.AddComponent<BoxCollider>();
        box.center=(min+max)/2;
        box.size=max-min;
        return box;
    }

    static GameObject StudyVolume(Transform parent,string name,Material finish,
        Vector3 min,Vector3 max)
    {
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name=name;
        cube.transform.SetParent(parent,false);
        cube.transform.localPosition=(min+max)/2;
        cube.transform.localScale=max-min;
        cube.layer=10;
        var renderer=cube.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=finish;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return cube;
    }

    static void MakeOptions()
    {
        AssetDatabase.CreateFolder("Assets/Editor","MP2LayoutStudies");
        var finish=new Material(Shader.Find("VanTu/Interior/Architectural finish"))
        {
            name="Neutral space envelope"
        };
        // The layout objects use a built-in cube with white vertex colour.
        finish.SetColor("_Tint",new Color(.31f,.33f,.32f,1));
        AssetDatabase.CreateAsset(finish,StudyAssets+"/Neutral space envelope.mat");
        foreach(string option in new[]{"A","B"})
        {
            var root=new GameObject("MP2 Study "+option+" | volume envelopes only");
            try
            {
                if(option=="A")
                    StudyVolume(root.transform,"Central reserve",finish,new(-1.80f,3.966f,47.54f),new(1.80f,6.33f,48.72f));
                else
                {
                    StudyVolume(root.transform,"Inner reserve",finish,new(-1.67f,3.966f,47.66f),new(1.67f,6.33f,48.72f));
                    StudyVolume(root.transform,"Outer reserve",finish,new(-1.55f,3.608f,46.02f),new(1.55f,4.69f,47.05f));
                }
                if(!PrefabUtility.SaveAsPrefabAsset(root,$"{StudyAssets}/Layout {option}.prefab"))
                    throw new Exception("Could not save MP2 option "+option);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }

    public static void RefineSanctuaryPresentation()
    {
        var finish=AssetDatabase.LoadAssetAtPath<Material>(SanctuaryAssets+"/MP2 lime field.mat");
        if(!finish)throw new Exception("Missing integrated MP2 backdrop material");
        finish.SetColor("_Tint",new Color(.66f,.66f,.61f,1));
        EditorUtility.SetDirty(finish);

        // Give envelope faces simple directional shading so two overlapping solids remain legible.
        var baseMesh=AssetDatabase.LoadAssetAtPath<GameObject>(StudyAssets+"/Layout A.prefab")
            .GetComponentInChildren<MeshFilter>().sharedMesh;
        var studyMesh=UnityEngine.Object.Instantiate(baseMesh);
        studyMesh.name="Shaded dimension envelope";
        studyMesh.colors=studyMesh.normals.Select(n=>
        {
            float shade=.62f+.29f*Mathf.Max(0,n.y)+.13f*Mathf.Max(0,-n.z);
            return new Color(shade,shade,shade,1);
        }).ToArray();
        AssetDatabase.CreateAsset(studyMesh,StudyAssets+"/Shaded dimension envelope.asset");

        foreach(string option in new[]{"A","B"})
        {
            string path=$"{StudyAssets}/Layout {option}.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>())filter.sharedMesh=studyMesh;
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }

    public static void BuildSanctuary()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        var oldRoot=GameObject.Find(WorkName);
        var podium=oldRoot.transform.Find("Rear architectural stone podium").GetComponent<MeshRenderer>().bounds;
        var wall=GameObject.Find("Rear continuous inner lime").GetComponent<MeshRenderer>().bounds;
        if(Mathf.Abs(podium.min.z-47.06f)>.02f||Mathf.Abs(podium.max.y-3.966f)>.02f||
            Mathf.Abs(wall.min.z-49.29f)>.015f||wall.size.x<6f||
            GameObject.Find(Sanctuary)||AssetDatabase.IsValidFolder(SanctuaryAssets)||AssetDatabase.IsValidFolder(StudyAssets))
            throw new Exception("MP2 requires the approved MP1 rear bay geometry and unused output folders");
        AssetDatabase.CreateFolder("Assets/GableApproach/Interior","MP2");
        var root=new GameObject(Sanctuary);
        var timber=Finish("MP2 oiled timber","Assets/PostArtLab/SP1 Shaft finish.asset",new Color(.79f,.80f,.79f,1),SanctuaryAssets);
        var accent=Finish("MP2 recessed timber","Assets/PostArtLab/SP1 Shaft finish.asset",new Color(.54f,.57f,.57f,1),SanctuaryAssets);
        var lime=Finish("MP2 lime field","Assets/RearScreenLab/Lime.mat",new Color(.70f,.67f,.59f,1),SanctuaryAssets);
        var stone=Finish("MP2 stone","Assets/RearScreenLab/Stone.mat",new Color(.83f,.88f,.91f,1),SanctuaryAssets);

        // Keep the neutral rear field wide enough for both study envelopes.
        var panel=new Assembly();
        Slab(panel,-2.41f,2.41f,4.60f,8.95f,49.075f,49.32f,.026f);
        var field=panel.Store(root.transform,"Recessed lime field",lime,SanctuaryAssets);
        Contact(field,new(-2.41f,4.60f,49.08f),new(2.41f,8.95f,49.32f));

        var frames=new Assembly();
        foreach(int side in new[]{-1,1})
        {
            float x=side*2.48f;
            frames.Beam(new(x,4.42f,49.05f),new(x,9.16f,49.05f),.22f,.24f,.031f);
            x=side*2.99f;
            frames.Beam(new(x,4.49f,49.08f),new(x,9.26f,49.08f),.16f,.17f,.025f);
            float lo=Mathf.Min(side*2.61f,side*2.91f), hi=Mathf.Max(side*2.61f,side*2.91f);
            foreach(float y in new[]{4.80f,6.80f,8.79f})
                frames.Beam(new(lo,y,49.06f),new(hi,y,49.06f),.115f,.10f,.014f);
        }
        frames.Beam(new(-3.08f,9.22f,49.06f),new(3.08f,9.22f,49.06f),.26f,.30f,.042f);
        frames.Beam(new(-2.63f,8.99f,48.97f),new(2.63f,8.99f,48.97f),.14f,.14f,.024f);
        frames.Beam(new(-2.61f,4.53f,48.98f),new(2.61f,4.53f,48.98f),.19f,.18f,.025f);
        frames.Store(root.transform,"Stiles and profiled head rail",timber,SanctuaryAssets);

        var insets=new Assembly();
        foreach(int side in new[]{-1,1})
        {
            float lo=Mathf.Min(side*2.55f,side*2.93f),hi=Mathf.Max(side*2.55f,side*2.93f);
            Slab(insets,lo,hi,4.64f,9.02f,49.104f,49.30f,.028f);
        }
        var backing=insets.Store(root.transform,"Recessed side panels",accent,SanctuaryAssets);
        foreach(int side in new[]{-1,1})
        {
            float lo=Mathf.Min(side*2.34f,side*3.07f),hi=Mathf.Max(side*2.34f,side*3.07f);
            Contact(backing,new(lo,4.44f,48.93f),new(hi,9.36f,49.29f));
        }
        var apron=new Assembly();
        // Build onto the existing podium and wall plinth. The route-side strip is flush.
        Slab(apron,-2.70f,2.70f,3.642f,3.727f,47.089f,47.141f,.011f);
        Slab(apron,-2.71f,2.71f,3.601f,3.611f,46.89f,47.06f,.002f);
        apron.Store(root.transform,"Podium base course and floor inlay",stone,SanctuaryAssets);
        var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
        clearance.obstacles=clearance.obstacles.Concat(new[]{field.GetComponent<MeshFilter>(),
            backing.GetComponent<MeshFilter>()}).Distinct().ToArray();

        MakeOptions();
        AssetDatabase.SaveAssets();
        if(AssetDatabase.GetDependencies(Scene,true).Any(p=>p.StartsWith(StudyAssets)))
            throw new Exception("Study assets cannot be referenced by the production scene");
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save MP2 scene failed");
        File.WriteAllLines(Evidence+"mp2-geometry.txt",
            root.GetComponentsInChildren<MeshFilter>().Select(m=>$"{m.name} | {m.sharedMesh.triangles.Length/3} tris | {m.sharedMesh.bounds}")
            .Append(FormattableString.Invariant($"Existing podium: z={podium.min.z:F3}..{podium.max.z:F3}, width={podium.size.x:F3}, top={podium.max.y:F3}")));
    }

    public static void MP2Review()=>Review("mp2");

    static string Inv(FormattableString value)=>value.ToString(CultureInfo.InvariantCulture);

    static IEnumerator ReviewSanctuary(UXApp app,MP1Journey journey,string profile)
    {
        app.ReloadSettingsFrom(profile+".settings");
        app.TestMode=true;
        var pipeline=QualitySettings.renderPipeline;
        app.enabled=false;
        QualitySettings.renderPipeline=pipeline;
        var camera=app.view;
        camera.enabled=false;
        var root=GameObject.Find(Sanctuary);
        if(!root || !app.actor || AssetDatabase.GetDependencies(Scene,true).Any(p=>p.StartsWith(StudyAssets)))
            throw new Exception("MP2 integration or study isolation failed");
        var output=new List<string>();
        var sources=journey.GetComponentsInChildren<AudioSource>().Select(a=>a.name).OrderBy(n=>n).ToArray();
        if(!sources.SequenceEqual(new[]{"Bell response","Garden birds","Garden breeze"}))
            throw new Exception("Unexpected ambience");
        output.Add("Audio sources: "+string.Join(", ",sources));

        var route=WalkSanctuary(app);
        while(route.MoveNext())yield return route.Current;
        var baseCollider=GameObject.Find("Rear architectural stone podium").GetComponent<BoxCollider>();
        Place(app,new Vector3(0,3.635f,45.4f));
        var motor=new LocalMotor(app.actor){Speed=3.2f};
        for(int i=0;i<100;i++){motor.SetIntent(Vector2.up,0);motor.Tick(1f/60);}
        if(app.actor.transform.position.z>baseCollider.bounds.min.z-app.actor.radius+.065f)
            throw new Exception("Actor penetrated MP2 podium");
        output.Add(Inv($"Continuous LocalMotor loop complete. Approach stops at z={app.actor.transform.position.z:F3}, floor={app.actor.transform.position.y:F3}."));

        foreach(var c in root.GetComponentsInChildren<BoxCollider>())
        {
            var b=c.bounds;
            if(!c.Raycast(new Ray(b.center-Vector3.forward*2,Vector3.forward),out var hit,2.5f)||
                Mathf.Abs(hit.point.z-b.min.z)>.006f)
                throw new Exception("Missing contact in "+c.name);
            output.Add(Inv($"{c.name} contact x={hit.point.x:F3} y={hit.point.y:F3} z={hit.point.z:F3}"));
        }

        var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
        ShaderUtil.allowAsyncCompilation=false;
        foreach(bool portrait in new[]{false,true})
        {
            int width=portrait?810:1440,height=portrait?1440:810;
            app.OverrideViewport(width,height,new Rect(0,0,width,height));
            Place(app,new Vector3(0,3.635f,44.3f));
            app.Follow.Pitch=-7;
            foreach(float yaw in new[]{0f,45f,90f,135f,180f,225f,270f,315f,360f})
            {
                app.Follow.Yaw+=Mathf.DeltaAngle(app.Follow.Yaw,yaw);
                for(int i=0;i<45;i++)
                {
                    app.Follow.Tick(1f/60,portrait,false,Vector3.zero);
                    clearance.Resolve(1f/60);
                    foreach(var c in root.GetComponentsInChildren<BoxCollider>())
                        if(c.bounds.Contains(camera.transform.position))throw new Exception("Camera entered "+c.name);
                    yield return null;
                }
                if(yaw==0)Picture(camera,portrait?"play-portrait":"play-landscape",width,height);
            }
            output.Add($"Gameplay camera orbit checked in {width}x{height}.");
        }

        foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>())canvas.enabled=false;
        var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();
        if(courses)courses.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();
        if(stone)stone.eye=camera.transform;
        Place(app,new Vector3(1.8f,3.635f,43.5f));
        app.actor.transform.rotation=Quaternion.identity;
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        camera.fieldOfView=54;
        var studyA=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(StudyAssets+"/Layout A.prefab"));
        var studyB=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(StudyAssets+"/Layout B.prefab"));
        studyA.SetActive(false);
        studyB.SetActive(false);
        var views=new (string,Vector3,Vector3,int,int)[]
        {
            ("entry",new(0,5.265f,25),new(0,6.5f,48),1440,810),
            ("middle",new(0,5.265f,37.3f),new(0,6.2f,48.3f),1440,810),
            ("diagonal",new(-5.7f,5.265f,40.2f),new(0,5.75f,48.3f),1440,810),
            ("east",new(6.15f,5.265f,46.63f),new(.3f,5.8f,48.1f),1440,810),
            ("west",new(-6.15f,5.265f,46.63f),new(-.3f,5.8f,48.1f),1440,810),
            ("portrait",new(0,5.265f,38.8f),new(0,6.3f,48.2f),810,1440)
        };
        var sight=new List<string>{"option,view,volume,visible_samples,total_samples"};
        void TraceStudy(string option,string view,Vector3 eye,GameObject model)
        {
            Physics.SyncTransforms();
            foreach(var c in model.GetComponentsInChildren<BoxCollider>())
            {
                var b=c.bounds;
                int visible=0;
                foreach(var offset in new[]{new Vector2(0,0),new Vector2(-.38f,-.36f),new Vector2(.38f,-.36f),
                    new Vector2(-.38f,.36f),new Vector2(.38f,.36f)})
                {
                    var target=new Vector3(b.center.x+offset.x*b.size.x,b.center.y+offset.y*b.size.y,b.min.z+.006f);
                    if(Physics.Linecast(eye,target,out var hit,1<<10,QueryTriggerInteraction.Ignore)&&hit.collider==c)
                        visible++;
                }
                sight.Add($"{option},{view},{c.name},{visible},5");
            }
        }
        foreach(var (name,eye,aim,width,height) in views)
        {
            camera.aspect=(float)width/height;
            camera.transform.position=eye;
            camera.transform.LookAt(aim);
            if(courses)courses.Inspect(eye);
            for(int i=0;i<20;i++)yield return null;
            while(stone&&stone.Busy)yield return null;
            if(name=="middle"||name=="diagonal"||name=="portrait")
            {
                root.SetActive(false);
                Picture(camera,"baseline-"+name,width,height);
                root.SetActive(true);
                Picture(camera,"common-"+name,width,height);
            }
            studyA.SetActive(true);
            TraceStudy("A",name,eye,studyA);
            Picture(camera,"a-"+name,width,height);
            studyA.SetActive(false);
            studyB.SetActive(true);
            TraceStudy("B",name,eye,studyB);
            Picture(camera,"b-"+name,width,height);
            studyB.SetActive(false);
        }

        File.WriteAllLines(Evidence+"mp2-sightlines.csv",sight);
        foreach(var (label,study,edge) in new[]{("A",studyA,47.065f),("B",studyB,46.02f)})
        {
            study.SetActive(true);
            Place(app,new Vector3(0,3.635f,44.5f));
            var approach=new LocalMotor(app.actor){Speed=3.2f};
            for(int i=0;i<115;i++){approach.SetIntent(Vector2.up,0);approach.Tick(1f/60);}
            var p=app.actor.transform.position;
            if(p.z>edge-app.actor.radius+.065f || p.z<edge-app.actor.radius-.12f)
                throw new Exception("Study "+label+" approach contact unexpected "+p);
            output.Add(Inv($"Study {label}: temporary approach stopped at z={p.z:F3}, first contact plane z={edge:F3}."));
            study.SetActive(false);
        }
        Place(app,new Vector3(1.8f,3.635f,43.5f));

        // Compare render cost in one fixed view. Do not include screenshot readback in the sampling window.
        camera.aspect=16f/9;
        camera.transform.position=views[1].Item2;
        camera.transform.LookAt(views[1].Item3);
        camera.targetTexture=RenderTexture.GetTemporary(1280,720,24);
        camera.enabled=true;
        var data=new List<string>{"case,frame,draw_calls,setpass,triangles,loaded_scenes,main_thread_ns,gpu_ns"};
        using var cpu=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);
        using var gpu=ProfilerRecorder.StartNew(ProfilerCategory.Render,"GPU Frame Time",1);
        foreach(string mode in new[]{"baseline","common","a","b"})
        {
            root.SetActive(mode!="baseline");
            studyA.SetActive(mode=="a");
            studyB.SetActive(mode=="b");
            for(int i=0;i<30;i++)yield return null;
            for(int i=0;i<40;i++)
            {
                yield return null;
                data.Add(Inv($"{mode},{i},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles},{SceneManager.sceneCount},{(cpu.Valid?cpu.LastValue:-1)},{(gpu.Valid?gpu.LastValue:-1)}"));
            }
        }
        var rt=camera.targetTexture;
        camera.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
        File.WriteAllLines(Evidence+"mp2-render-cost.csv",data);
        File.WriteAllLines(Evidence+"mp2-editor-checks.txt",output);
    }

    static IEnumerator WalkSanctuary(UXApp app,string file="mp2-route.csv")
    {
        Vector2[] points={new(0,24),new(0,43.55f),new(6.15f,43.55f),new(6.15f,47.62f),
            new(5.75f,47.62f),new(5.75f,43.8f),new(-6.15f,43.8f),new(-6.15f,47.62f),
            new(-5.75f,47.62f),new(-5.75f,43.5f),new(0,43.5f),new(0,46.32f),new(0,24)};
        Place(app,new Vector3(points[0].x,3.68f,points[0].y));
        var motor=new LocalMotor(app.actor){Speed=3.2f};
        for(int i=0;i<30;i++)motor.Tick(1f/60);
        float distance=0;
        var rows=new List<string>{"station,x,z,foot_y,distance_m"};
        for(int i=1;i<points.Length;i++)
        {
            bool reached=false;
            for(int step=0;step<1500;step++)
            {
                var p=app.actor.transform.position;
                var delta=points[i]-new Vector2(p.x,p.z);
                if(delta.magnitude<.09f){reached=true;break;}
                motor.SetIntent(delta.normalized,0);
                motor.Tick(1f/60);
                var next=app.actor.transform.position;
                distance+=new Vector2(next.x-p.x,next.z-p.z).magnitude;
                if(next.y<3.5f||next.y>3.85f)throw new Exception("Sanctuary route left the floor "+next);
                if(step%25==0)yield return null;
            }
            if(!reached)throw new Exception($"Sanctuary route blocked at station {i}: {app.actor.transform.position}");
            motor.HardStop();
            var reachedPoint=app.actor.transform.position;
            rows.Add(Inv($"{i},{reachedPoint.x:F4},{reachedPoint.z:F4},{reachedPoint.y:F4},{distance:F4}"));
        }
        File.WriteAllLines(Evidence+file,rows);
    }
}
