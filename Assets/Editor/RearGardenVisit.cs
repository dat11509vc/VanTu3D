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

[InitializeOnLoad] public static class RearGardenVisit{
    const string Key="rear-garden-review";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static RearGardenVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Base()=>Begin("MP1",TimberEditor.Main);
    public static void Study()=>Begin("study",RearGardenEditor.Main);
    public static void Sight()=>Begin("Sight",RearGardenEditor.Main);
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
        File.WriteAllBytes(Path.Combine(RearGardenEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int i=0;i<15;i++)yield return null;var rp=QualitySettings.renderPipeline;var actor=app.actor;var motor=app.Motor;
        app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var ren in actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
        var cam=new GameObject("Survey eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        var stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();stream.observer=cam.transform;
        var choice=UnityEngine.Object.FindAnyObjectByType<RearGardenChoice>();
        if((Tag=="study")!=(choice!=null))throw new Exception("wrong scene");
        var modes=choice?new[]{1,0,3,2}:new[]{-1};
        foreach(int mode in modes){
            string label=mode switch{-1=>"v14",1=>"NT1",0=>"HC1-NT1",3=>"HC1",_=>"paths"};
            if(choice)choice.SetMode(mode);
            foreach(var (name,p,t) in new (string,Vector3,Vector3)[]{
                ("edge",Site(-17,212.5f,1.65f),Site(3,207,.85f)),("west",Site(-31,209,1.65f),Site(0,224,3.9f)),("east",Site(30,210,1.65f),Site(-3,213,2.4f)),
                ("return",Site(0,218,1.65f),Site(0,187,11.6f)),("to-house",Site(-2.6f,204.5f,1.65f),Site(0,228,4.7f)),
                ("seat",Site(8,211.6f,1.65f),Site(9.8f,207.9f,.83f)),("front",Site(0,108,1.65f),Site(0,179,14))}){
                cam.transform.position=p;cam.transform.LookAt(t);course.Inspect(p);for(int j=0;j<6;j++)yield return null;
                Photo(cam,label+"-"+name,false);Photo(cam,label+"-"+name,true);
            }
        }
        if(!choice)yield break;
        choice.SetMode(0);var spawn=actor.transform.position;
        if(!RearGardenChoice.AtCourt(spawn)||!choice.Advance(spawn)||choice.garden.activeSelf||!choice.house.activeSelf)throw new Exception("mode switch at spawn");
        for(int j=0;j<3;j++)choice.Advance(spawn);
        if(choice.Mode!=0||choice.Advance(Site(0,226,0)))throw new Exception("unsafe toggle");
        var foliage=choice.garden.GetComponentsInChildren<LODGroup>().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>()).Distinct().ToArray();
        if(foliage.Length<4)throw new Exception("shade-tree renderers missing");
        var casts=foliage.Select(t=>t.shadowCastingMode).ToArray();
        foreach(int side in new[]{-1,1}){
            cam.orthographic=true;cam.orthographicSize=1.9f;cam.transform.position=Site(9.5f*side,208.42f,1.7f);cam.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);course.Inspect(cam.transform.position);
            for(int j=0;j<8;j++)yield return null;
            Photo(cam,"shade-"+side+"-on",false);foreach(var t in foliage)t.shadowCastingMode=ShadowCastingMode.Off;
            yield return null;Photo(cam,"shade-"+side+"-off",false);
            for(int j=0;j<foliage.Length;j++)foliage[j].shadowCastingMode=casts[j];
        }
        cam.orthographic=false;
        var light=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional&&l.isActiveAndEnabled);var sun=-light.transform.forward;
        File.WriteAllText(Path.Combine(RearGardenEditor.Root,"Reports/sun-vector.csv"),FormattableString.Invariant($"x,site_y,up\n{sun.x:R},{sun.z:R},{sun.y:R}"));
        Vector2 Lane(int side,float t){float u=1-t;return new Vector2(side*(40*u*u*u+120*u*u*t+90*u*t*t+15*t*t*t),190*u*u*u+618*u*u*t+639*u*t*t+213*t*t*t);}
        var goals=new List<Vector2>{new(0,142),new(-40,142),new(-40,190)};
        for(int i=1;i<=16;i++)goals.Add(Lane(-1,i/16f));
        goals.AddRange(new Vector2[]{new(-9.5f,210),new(0,210),new(0,204.4f),new(0,211),new(0,221.8f),new(0,225.4f),new(0,221.8f),new(0,213),new(9.5f,210),new(15,213)});
        for(int i=1;i<=16;i++)goals.Add(Lane(1,1-i/16f));
        goals.AddRange(new Vector2[]{new(40,142),new(0,142),new(0,172.6f)});
        actor.enabled=false;actor.transform.position=Site(0,138,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
        var log=new List<string>{"index,x,site_y,foot_height,walk_m"};float dist=0;
        for(int i=0;i<goals.Count;i++){
            var goal=goals[i];bool reached=false;
            for(int k=0;k<2600;k++){var pos=actor.transform.position;var delta=goal-new Vector2(pos.x,pos.z+148);
                if(delta.magnitude<.11f){motor.HardStop();log.Add(FormattableString.Invariant($"{i},{pos.x:F3},{pos.z+148:F3},{pos.y:F3},{dist:F3}"));reached=true;break;}
                motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);var step=actor.transform.position-pos;dist+=new Vector2(step.x,step.z).magnitude;if(k%32==0)yield return null;
            }
            if(!reached)throw new Exception("stuck "+goal+" "+actor.transform.position);
            if(goal.y==225.4f&&actor.transform.position.y<.44f)throw new Exception("NT1 porch");
        }
        if(actor.transform.position.y<3.60f)throw new Exception("main porch");
        File.WriteAllLines(Path.Combine(RearGardenEditor.Root,"Reports/walk.csv"),log);
    }
}

