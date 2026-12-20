using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class EastPassageVisit{
    const string Key="east-passage-review";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static EastPassageVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Base()=>Begin("MP1",TimberEditor.Main);
    public static void Study()=>Begin("E1",EastPassageEditor.Main);
    public static void Sight()=>Begin("Sight",EastPassageEditor.Main);
    static void Finish(int code){
        SessionState.EraseString(Key);
        EditorBuildSettings.scenes=new[]{TimberEditor.Main,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorApplication.Exit(code);
    }
    static void Tick(){
        if(Tag==""||!Application.isPlaying||last==Time.frameCount)return;last=Time.frameCount;
        try{
            if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Walk(app);deadline=EditorApplication.timeSinceStartup+200;}
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("visit timeout");
            if(!task.MoveNext())Finish(0);
        }catch(Exception ex){Debug.LogException(ex);Finish(4);}
    }
    static Vector3 Site(float x,float y,float h)=>new(x,h,y-148);
    static void Photo(Camera cam,string station,bool portrait){
        int w=portrait?540:960,h=portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
        cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/26/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(EastPassageEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int i=0;i<15;i++)yield return null;var rp=QualitySettings.renderPipeline;var actor=app.actor;var motor=app.Motor;
        app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
        var cam=new GameObject("Survey eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=cam.transform;
        if(Tag=="Sight"){
            var spawn=actor.transform.position;
            if(Mathf.Abs(spawn.x-48)>.02f||Mathf.Abs(spawn.z+13.5f)>.02f)throw new Exception("study spawn");
            var bell=app.bell;
            if(!bell||Vector3.Distance(bell.position,Site(50,148,0))>.001f)throw new Exception("source bell");
            cam.transform.position=Site(48.65f,138.85f,1.8f);cam.transform.LookAt(Site(47.6f,151,2.35f));course.Inspect(cam.transform.position);
            while(!stream.Bound)yield return null;for(int i=0;i<12;i++)yield return null;
            Photo(cam,"bell-on",false);var objects=bell.GetComponentsInChildren<MeshRenderer>().Where(b=>b.enabled).ToArray();
            if(objects.Length!=3)throw new Exception("bell renderer count "+objects.Length);
            foreach(var o in objects)o.enabled=false;
            Photo(cam,"bell-off",false);
            foreach(var o in objects)o.enabled=true;
            cam.transform.position=Site(46.55f,147.8f,1.8f);cam.transform.LookAt(Site(50.4f,150.3f,.9f));course.Inspect(cam.transform.position);yield return null;
            Photo(cam,"bench",false);
            actor.enabled=false;actor.transform.position=Site(48.5f,148,.19f);actor.enabled=true;Physics.SyncTransforms();app.RefreshInteraction();int count=app.InteractionCount;app.Interact();
            if(!app.NearBell||app.InteractionCount!=count+1)throw new Exception("in-range interaction");
            actor.enabled=false;actor.transform.position=Site(48,155.5f,.19f);actor.enabled=true;app.RefreshInteraction();app.Interact();
            if(app.NearBell||app.InteractionCount!=count+1)throw new Exception("out-of-range interaction");
            File.WriteAllText(Path.Combine(EastPassageEditor.Root,"Reports/bell-check.txt"),"Checked startup at east gallery; actor inside 2.2 m accepted bell interaction; outside 2.55 m ignored. Three original renderers toggled only in Play Mode for paired evidence.");
            yield break;
        }
        foreach(var (name,p,t) in new (string,Vector3,Vector3)[]{
            ("fork",Site(39,108.2f,1.65f),Site(57,118,2.25f)),("passage",Site(48.65f,138.85f,1.8f),Site(47.6f,151,2.35f)),
            ("pause",Site(49.95f,150.5f,1.8f),Site(20,170,8)),("return",Site(41.8f,155.45f,1.65f),Site(50.1f,151,1.7f)),
            ("hall",Site(0,108,1.65f),Site(0,179,14))}){
            cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int i=0;i<14;i++)yield return null;
            if(name=="fork"||name=="passage"){while(!stream.Bound)yield return null;}
            Photo(cam,name,false);Photo(cam,name,true);
        }
        bool e=Tag=="E1";var report=new List<string>{"leg,index,x,site_y,foot_h,travel_m"};float travelled=0;
        void Reset(Vector2 start){actor.enabled=false;actor.transform.position=Site(start.x,start.y,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();}
        IEnumerator Leg(string key,Vector2[] points){
            int index=0;foreach(var goal in points){
                bool reached=false;
                for(int i=0;i<1800;i++){var pos=actor.transform.position;var delta=goal-new Vector2(pos.x,pos.z+148);
                    if(delta.magnitude<.075f){motor.HardStop();report.Add(FormattableString.Invariant($"{key},{index},{pos.x:F3},{pos.z+148:F3},{pos.y:F3},{travelled:F3}"));reached=true;break;}
                    motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);
                    var step=actor.transform.position-pos;travelled+=new Vector2(step.x,step.z).magnitude;
                    if(i%40==0)yield return null;
                }if(!reached)throw new Exception($"motor stalled {key} {goal} at {actor.transform.position}");index++;
            }
        }
        float cross=e?109.8f:99f;
        Vector2[] route={new(55,117),new(55,cross),new(40,cross),new(40,136),new(48,136),new(48,140),new(48,150.5f),new(48,155.5f)};
        Reset(new(55,112));var up=Leg("from-stair",new Vector2[]{route[0]});while(up.MoveNext())yield return null;
        if(actor.transform.position.y<.88f)throw new Exception("did not climb D2");
        travelled=0;var outward=Leg("to-gallery",route);while(outward.MoveNext())yield return null;
        if(actor.transform.position.y<.145f)throw new Exception("did not mount gallery");
        travelled=0;var home=Leg("to-D2",route.Reverse().ToArray());while(home.MoveNext())yield return null;
        if(actor.transform.position.y<.88f)throw new Exception("return to D2 porch");
        if(e){
            Reset(new(40,155.5f));travelled=0;
            var transverse=Leg("across-north",new Vector2[]{new(44,155.5f),new(48,155.5f),new(48,150.5f),new(49.52f,150.5f),new(48,155.5f),new(40,155.5f)});
            while(transverse.MoveNext())yield return null;
            var hits=new List<string>{"ramp,across_m,run_m,surface_y,expected_y"};
            foreach(bool west in new[]{true,false}) foreach(float across in new[]{-.96f,0,.96f}) foreach(float run in new[]{.06f,.45f,.9f,1.35f,1.74f}){
                var at=west?Site(43.2f+run,155.5f+across,.8f):Site(48+across,136.2f+run,.8f);
                var hit=Physics.RaycastAll(at,Vector3.down,1).Where(h=>h.collider.name=="E1__Paving").OrderBy(h=>h.distance).First();
                if(Mathf.Abs(hit.point.y-run/12)>.0001f)throw new Exception("ramp surface mismatch");
                hits.Add(FormattableString.Invariant($"{(west?"west":"south")},{across},{run},{hit.point.y:F5},{run/12:F5}"));
            }File.WriteAllLines(Path.Combine(EastPassageEditor.Root,"Reports/ramp-surfaces.csv"),hits);
        }
        File.WriteAllLines(Path.Combine(EastPassageEditor.Root,"Reports/walk-"+Tag+".csv"),report);
    }
}