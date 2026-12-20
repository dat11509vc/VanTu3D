#if ARCHIVED_R33_PROOF
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;

[InitializeOnLoad]
public static partial class R30Editor
{
    static string Root=>Environment.GetEnvironmentVariable("R30_ROOT");
    const string ScenePath="Assets/R30/Approach.unity";
    const int Mask=1<<10;const float Dt=1f/60;
    static R30Editor(){EditorApplication.update+=Poll;}
    [Serializable] class Stone {public Vector3[] vertices,normals;public int[] bands;}
    [Serializable] class Frame {
        public int frame,flags,hits;public string surface,support,obstacle;public Vector3 foot,camera;
        public float footMinusSurface,vy,cameraDy,cameraTravel,normalY;public bool grounded,cameraBlocked,nearBlocked,supportCast;public float shellTravel;
    }
    [Serializable] class Trial {
        public string orientation,route;public bool snap,completed; public float aspect,fov,maxRise,maxDrop,worstAbsFootGap,brakingTravel,stopDrift;
        public int missingGround,cameraBlocked,nearBlocked,ungrounded;public List<string> reached=new();public List<Frame> frames=new();
    }
    [Serializable] class Output {public string version,graphics;public List<Trial> trials=new();public List<string> ux=new();}
    static GameObject Steps()=>GameObject.Find("R28 A | dressed stone");
    static void Prepare(){
        var sc=EditorSceneManager.OpenScene("Assets/R29/Approach.unity");
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var stone=Steps();
        var contact=app.actor.gameObject.AddComponent<R30Contact>();contact.steps=stone.GetComponent<MeshCollider>();
        contact.enabled=false;
        var g=JsonUtility.FromJson<Stone>(File.ReadAllText(Path.Combine(Root,"Source/stone.json")));
        var mesh=new Mesh{name="24 eased stone nosings",vertices=g.vertices,normals=g.normals,subMeshCount=4};
        var groups=Enumerable.Range(0,4).Select(i=>new List<int>()).ToArray();
        for(int i=0;i<g.bands.Length;i++)for(int j=0;j<3;j++)groups[g.bands[i]].Add(3*i+j);
        for(int i=0;i<4;i++)mesh.SetTriangles(groups[i],i);
        mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,"Assets/R30/Nosings.asset");
        var mat=stone.GetComponent<MeshRenderer>().sharedMaterial;
        var mats=new Material[4];
        for(int i=0;i<4;i++){
            var m=new Material(mat){name="Court stone "+i};var c=mat.color*new[]{.89f,.98f,1.05f,1.12f}[i];c.a=1;m.color=c;
            m.SetFloat("_Smoothness",new[]{.18f,.22f,.26f,.20f}[i]);AssetDatabase.CreateAsset(m,"Assets/R30/Stone"+i+".mat");mats[i]=m;
        }
        stone.GetComponent<MeshFilter>().sharedMesh=mesh;stone.GetComponent<MeshRenderer>().sharedMaterials=mats;
        EditorSceneManager.SaveScene(sc,ScenePath);AssetDatabase.SaveAssets();
    }
        public static void CameraReview(){
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        if(!app.actor.GetComponent<R30CameraGuard>())app.actor.gameObject.AddComponent<R30CameraGuard>();
        EditorSceneManager.SaveScene(scene);
        SessionState.SetBool("R30CameraReview",true);
        SessionState.SetFloat("R30T",(float)EditorApplication.timeSinceStartup+240);
        SessionState.SetBool("R30Run",true);
        EditorApplication.EnterPlaymode();
    }
    public static void Test(){
        SessionState.SetBool("R30CameraReview",false);
        Prepare();SessionState.SetFloat("R30T",(float)EditorApplication.timeSinceStartup+240);
        SessionState.SetBool("R30Run",true);EditorApplication.EnterPlaymode();
    }
    static void Poll(){
        if(!SessionState.GetBool("R30Run",false))return;
        if(EditorApplication.timeSinceStartup>SessionState.GetFloat("R30T",0)){EditorApplication.Exit(5);return;}
        if(!EditorApplication.isPlaying)return;
        var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;
        SessionState.SetBool("R30Run",false);
        try{
            a.TestMode=true;a.ReloadSettingsFrom(Path.Combine(Directory.GetCurrentDirectory(),"Temp/R30-fixture.json"));
            a.actor.gameObject.AddComponent<R30Probe>();var d=new Output{version=Application.unityVersion,graphics=SystemInfo.graphicsDeviceName};
            foreach(bool candidate in new[]{false,true}){
            var contact=a.actor.GetComponent<R30Contact>();contact.enabled=true;contact.useR31=candidate;
            foreach(bool vertical in new[]{false,true}){
                int w=vertical?648:1152,h=vertical?1152:648;
                a.OverrideViewport(w,h,new Rect(0,0,w,h)); InputCheck(a,d,candidate);
                foreach(string path in new[]{"up","down","diagonal","west-edge","east-edge","cross-west","cross-east","turn1","turn2","outer-west","outer-east"}){
                    var t=Travel(a,path);t.snap=candidate;d.trials.Add(t);
                }
            }}
            File.WriteAllText(Path.Combine(Root,"Reports/trace.json"),JsonUtility.ToJson(d));
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
    }
    static void InputCheck(UXApp a,Output output,bool snap){
        string id=(a.IsPortrait?"portrait":"landscape")+"/"+snap;
        a.Router.Cancel("reset");a.CloseSettings();if(a.Observe)a.ToggleObserve();
        var p=a.MoveRegion.center;var router=a.Router;
        router.Begin(701,p);router.Drag(701,p+Vector2.up*a.Router.Radius*.8f);
        bool move=router.Role(701)==PointerRole.Move && router.Value.y>.1f && (router.Origin-p).magnitude<.01f;
        var look=new Vector2(a.Usable.xMin+30*a.Scale,a.Usable.center.y);
        router.Begin(702,look);float yaw=a.Follow.Yaw;router.Drag(702,look+new Vector2(48,10)*a.Scale);
        bool dual=a.IsPortrait?router.Role(702)==PointerRole.Ignored:router.Role(702)==PointerRole.Look && Mathf.Abs(a.Follow.Yaw-yaw)>1;
        router.End(702,look);router.End(701,p);bool release=router.MoveId<0 && router.Value==Vector2.zero;
        a.Hud.Buttons["observe"].onClick.Invoke();router.Begin(703,p);yaw=a.Follow.Yaw;router.Drag(703,p+Vector2.right*40*a.Scale);
        bool observe=a.Observe && router.Role(703)==PointerRole.Look && Mathf.Abs(a.Follow.Yaw-yaw)>1;router.End(703,p);
        a.Hud.Buttons["observe"].onClick.Invoke();a.Hud.Buttons["settings"].onClick.Invoke();bool settings=a.SettingsOpen;a.CloseSettings();
        bool vert=a.IsPortrait;router.Begin(704,p);a.OverrideViewport(vert?1152:648,vert?648:1152,new Rect(0,0,vert?1152:648,vert?648:1152));
        bool cancel=router.MoveId<0 && router.Value==Vector2.zero;a.OverrideViewport(vert?648:1152,vert?1152:648,new Rect(0,0,vert?648:1152,vert?1152:648));
        output.ux.Add(id+" move="+move+" dualPolicy="+dual+" release="+release+" observe="+observe+" settings="+settings+" rotationCancel="+cancel);
    }
    static void Capture(Camera cam,int w,int h,string file){
        var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.Create();var old=cam.targetTexture;
        cam.targetTexture=rt;Canvas.ForceUpdateCanvases();
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
        RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(Root,"Renders/"+file+".png"),tex.EncodeToPNG());
        RenderTexture.active=prev;cam.targetTexture=old;rt.Release();UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
    }
    static void Art(UXApp a){
        var stair=Steps();var mf=stair.GetComponent<MeshFilter>();var mr=stair.GetComponent<MeshRenderer>();var newMesh=mf.sharedMesh;var mats=mr.sharedMaterials;
        var cam=new GameObject("R30 matched view").AddComponent<Camera>();cam.CopyFrom(a.view);
        cam.cullingMask=1<<10;cam.aspect=16f/9;cam.fieldOfView=53;cam.transform.position=new Vector3(2.1f,5.28f,16.3f);cam.transform.LookAt(new Vector3(.6f,1,5));
        var sun=RenderSettings.sun;var rot=sun.transform.rotation;
        foreach(bool side in new[]{false,true}){
            sun.transform.rotation=side?Quaternion.Euler(24,82,0):rot;
            foreach(bool original in new[]{true,false}){
                mf.sharedMesh=original?stair.GetComponent<MeshCollider>().sharedMesh:newMesh;
                mr.sharedMaterials=original?new[]{AssetDatabase.LoadAssetAtPath<Material>("Assets/Experiments/VanTu_UX_00_R02B/Settings/Original_Stone.mat")}:mats;
                Capture(cam,1152,648,(original?"original":"stone")+"_"+(side?"raking":"day"));
            }
        }
        sun.transform.rotation=rot;UnityEngine.Object.DestroyImmediate(cam.gameObject);
    }
    public static void Android(){
        var sc=EditorSceneManager.OpenScene(ScenePath);
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var guard=app.actor.GetComponent<R30CameraGuard>();if(guard)guard.enabled=File.Exists(Path.Combine(Root,"Source/enable_camera.txt"));app.actor.GetComponent<R30Contact>().enabled=File.Exists(Path.Combine(Root,"Source/enable_contact.txt"));
        EditorSceneManager.SaveScene(sc);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.productName="Vân Tự R30";var target=NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(target,"com.vantu.arch.r30.proof");
        PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;PlayerSettings.allowedAutorotateToPortrait=true;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;PlayerSettings.allowedAutorotateToLandscapeLeft=PlayerSettings.allowedAutorotateToLandscapeRight=true;
        GraphicsSettings.defaultRenderPipeline=QualitySettings.renderPipeline=app.proofPipeline;
        EditorUserBuildSettings.buildAppBundle=false;
        string path=Path.Combine(Root,"Builds/VanTu_R30_ARM64.apk");
        bool contactSelected=app.actor.GetComponent<R30Contact>().enabled;var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=path}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),result.result+" | errors="+result.totalErrors+" | warnings="+result.totalWarnings+" | duration="+result.totalTime+" | size="+result.totalSize+" | contact="+contactSelected);
        if(result.result!=BuildResult.Succeeded)throw new Exception("APK build failed");
    }

    static Trial Travel(UXApp app,string route){
        bool down=route=="down",cross=route.StartsWith("cross");float side=route=="west-edge" || route=="cross-west"?-1:1;
        float x=route=="diagonal"?-5:route.EndsWith("-edge")?side*7.25f:cross?side*7:0;
        var start=new Vector3(x,down?3.67f:.05f,down?21:cross?-7:-17);
        var cc=app.actor;cc.enabled=false;cc.transform.SetPositionAndRotation(start,Quaternion.identity);cc.enabled=true;Physics.SyncTransforms();
        var motor=app.Motor; motor.HardStop();
        var follow=new FollowCamera(app.view,cc.transform){Yaw=down?180:0};
        var row=new Trial{orientation=app.IsPortrait?"9:16":"16:9",route=route,aspect=app.view.aspect};
        int frame=0;
        var probe=cc.GetComponent<R30Probe>();var rays=new Vector3[4];
        app.view.CalculateFrustumCorners(new Rect(0,0,1,1),app.view.nearClipPlane,Camera.MonoOrStereoscopicEye.Mono,rays);
        void Step(Vector2 dir,bool measure=true){
            var old=cc.transform.position;var oldCam=app.view.transform.position;probe.Clear();
            var local=Quaternion.Euler(0,-follow.Yaw,0)*new Vector3(dir.x,0,dir.y);
            motor.SetIntent(new Vector2(local.x,local.z),follow.Yaw);motor.Tick(Dt);
            follow.Tick(Dt,app.IsPortrait,false,motor.Velocity);
            var p=cc.transform.position;frame++;
            if(!measure)return;
            var delta=p.y-old.y;row.maxRise=Mathf.Max(row.maxRise,delta);row.maxDrop=Mathf.Max(row.maxDrop,-delta);
            bool hit=Physics.Raycast(p+Vector3.up*.45f,Vector3.down,out var floor,1.2f,Mask);
            if(!hit)row.missingGround++;
            bool blocked=Physics.Linecast(p+Vector3.up*1.25f,app.view.transform.position,out var occluder,Mask);
            if(blocked)row.cameraBlocked++;if(!cc.isGrounded)row.ungrounded++;
            float gap=hit?p.y-floor.point.y:0;row.worstAbsFootGap=Mathf.Max(row.worstAbsFootGap,Mathf.Abs(gap));
            var pivot=p+Vector3.up*1.25f;
            bool near=rays.Any(c=>Physics.Linecast(pivot,app.view.transform.TransformPoint(c),Mask));
            if(near)row.nearBlocked++;
            bool cast=Physics.SphereCast(p+Vector3.up*(cc.radius+.04f),cc.radius-.01f,Vector3.down,out var shell,.27f,Mask);
                        var guard=cc.GetComponent<R30CameraGuard>();
            if(SessionState.GetBool("R30CameraReview",false) && app.IsPortrait && route=="outer-east" && frame==1049)
                Capture(app.view,app.Width,app.Height,guard.enabled?"camera_clear":"camera_obstructed");
            row.frames.Add(new Frame{obstacle=blocked?occluder.collider.name:(guard && guard.enabled?guard.lastObstacle:""),flags=(int)cc.collisionFlags,hits=probe.hits,normalY=probe.largestUp,support=probe.surface,
                supportCast=cast,shellTravel=cast?shell.distance:-1,nearBlocked=near,vy=delta/Dt,cameraDy=app.view.transform.position.y-oldCam.y,cameraTravel=Vector3.Distance(oldCam,app.view.transform.position),frame=frame,foot=p,camera=app.view.transform.position,surface=hit?floor.collider.name:"(missing)",footMinusSurface=gap,grounded=cc.isGrounded,cameraBlocked=blocked});
        }
        for(int i=0;i<35;i++)Step(Vector2.zero,false);
        var targets=new List<Vector2>();
                if(cross){targets.Add(new Vector2(4*side,-7));targets.Add(new Vector2(7*side,-7));}
        else if(route.StartsWith("turn")){
            float landing=route=="turn1"?5.61f:11.43f;
            targets.Add(new Vector2(0,landing));targets.Add(new Vector2(1.65f,landing));targets.Add(new Vector2(1.65f,landing-3));
        }
        else if(route.StartsWith("outer")){
            float xx=route=="outer-east"?4.55f:-4.55f;
            targets.Add(new Vector2(0,16.6f));targets.Add(new Vector2(xx,16.6f));targets.Add(new Vector2(xx,19.6f));targets.Add(new Vector2(xx,16.6f));
        }
        else if(down)targets.AddRange(new[]{new Vector2(0,11.43f),new Vector2(0,5.61f),new Vector2(0,-3)});
        else{
            bool edge=route.EndsWith("-edge");
            targets.Add(new Vector2(edge?5.22f*side:route=="diagonal"?3:0,5.61f));
            targets.Add(new Vector2(edge?3.63f*side:route=="diagonal"?-2:0,11.43f));
            targets.Add(new Vector2(edge?2.3f*side:0,17));
            targets.Add(new Vector2(0,22.5f));
        }
        foreach(var t in targets){
            if(route.StartsWith("turn") && row.reached.Count>0){
                for(int k=0;k<45;k++){
                    follow.Orbit(new Vector2(2/.22f,0),1,1);Step(Vector2.zero);
                }
            }
            bool arrived=false;
            for(int i=0;i<900;i++){
                Vector3 p=cc.transform.position;var d=t-new Vector2(p.x,p.z);
                if(d.magnitude<.09f){arrived=true;break;}Step(d.normalized);
            }
            if(!arrived)break;
            row.reached.Add(t.ToString("F2"));
            var release=cc.transform.position;
            for(int i=0;i<30;i++)Step(Vector2.zero);
            row.brakingTravel=Mathf.Max(row.brakingTravel,Vector3.Distance(release,cc.transform.position));
            var before=cc.transform.position;
            for(int i=0;i<32;i++)Step(Vector2.zero);
            if(cc.GetComponent<R30Contact>().useR31 && down && row.reached.Count==1){
                string label=(cc.GetComponent<R30Contact>().enabled?"settle":"baseline")+(app.IsPortrait?"_port":"_land");
                Capture(app.view,app.Width,app.Height,label);
            }
            row.stopDrift=Mathf.Max(row.stopDrift,Vector3.Distance(cc.transform.position,before));
        }
        row.completed=row.reached.Count==targets.Count;row.fov=app.view.fieldOfView;return row;
    }
}






#endif
