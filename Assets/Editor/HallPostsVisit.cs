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

[InitializeOnLoad] public static class HallPostsVisit{
    const string Key="mp1-interior-post-proof";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static HallPostsVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Base()=>Begin("v15",EastLinksEditor.Main);
    public static void Study()=>Begin("v16",HallPostsEditor.Main);

    static void Finish(int code){
        SessionState.EraseString(Key);
        EditorBuildSettings.scenes=new[]{HallPostsEditor.Main,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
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
        File.WriteAllBytes(Path.Combine(HallPostsEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int j=0;j<12;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
        var actor=app.actor;var motor=app.Motor;foreach(var o in actor.GetComponentsInChildren<Renderer>())o.enabled=false;
        if(Mathf.Abs(actor.transform.position.z+144)>.1f||!GameObject.Find("E1__Paving")||GameObject.Find("Folded gauge")||GameObject.Find("SB1 | floor study"))throw new Exception("production scope");
        bool fixedPosts=Tag=="v16";var hull=GameObject.Find("MP1 | 18 interior post contacts");
        if(fixedPosts!=(hull!=null)||hull&&(hull.GetComponent<Renderer>()||hull.GetComponents<Component>().Length!=2))throw new Exception("unexpected visual/contacts");
        var cam=new GameObject("Survey eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        foreach(var (key,eye,aim) in new (string,Vector3,Vector3)[]{("outside",Site(0,171.5f,5.28f),Site(0,186,6)),("inside",Site(14,181.5f,5.25f),Site(0,186,6)),("hall",Site(0,108,1.65f),Site(0,180,14))}){
            cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);for(int j=0;j<12;j++)yield return null;Photo(cam,key,false);Photo(cam,key,true);
        }
        void Reset(Vector2 p){actor.enabled=false;actor.transform.position=Site(p.x,p.y,3.705f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();}
        var checks=new List<string>{"x,site_y,dx,dy,final_signed_offset,blocked"};var faces=new List<string>{"x,site_y,height,radial_angle,contact_radius"};
        foreach(float x in new[]{-17.5f,-10.5f,-3.5f,3.5f,10.5f,17.5f})foreach(float y in new[]{178.4f,185.6f,193.8f}){
            var centre=new Vector2(x,y);
            foreach(var dir in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down,new Vector2(1,1).normalized,new Vector2(-1,1).normalized}){
                Reset(centre-dir*1.65f);motor.SetIntent(dir,0);for(int j=0;j<78;j++)motor.Tick(1f/60);
                var pos=actor.transform.position;float offset=Vector2.Dot(new Vector2(pos.x,pos.z+148)-centre,dir);bool blocked=offset<-.52f;
                checks.Add(FormattableString.Invariant($"{x},{y},{dir.x},{dir.y},{offset:F4},{blocked}"));
                if(blocked!=fixedPosts)throw new Exception("wrong post contact "+centre+" "+dir+" "+offset);
            }
            if(fixedPosts)foreach(float height in new[]{3.82f,5.25f})for(int j=0;j<32;j++){
                float angle=j*Mathf.PI/16;var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                if(!hull.GetComponent<MeshCollider>().Raycast(new Ray(Site(x,y,height)+dir*1.1f,-dir),out var hit,1.1f))throw new Exception("ray miss");
                float rad=1.1f-hit.distance,expected=(height<4?.682f:.55f)*(j%2==0?1:Mathf.Cos(Mathf.PI/16));
                if(Mathf.Abs(rad-expected)>.001f)throw new Exception("profile "+rad+" "+expected);
                faces.Add(FormattableString.Invariant($"{x},{y},{height},{j*11.25},{rad:F6}"));
            }
        }
        File.WriteAllLines(Path.Combine(HallPostsEditor.Root,"Reports/contacts-"+Tag+".csv"),checks);if(fixedPosts)File.WriteAllLines(Path.Combine(HallPostsEditor.Root,"Reports/profile-rays.csv"),faces);
        Reset(new(0,170.4f));var trail=new List<string>{"goal_x,goal_y,actual_x,actual_site_y,foot_h"};
        foreach(var g in new Vector2[]{new(0,175),new(0,181.5f),new(-21,181.5f),new(-14,181.5f),new(-14,190.8f),new(21,190.8f),new(14,190.8f),new(14,181.5f),new(0,181.5f),new(0,170.4f)}){
            bool ok=false;for(int k=0;k<1250;k++){var pos=actor.transform.position;var d=g-new Vector2(pos.x,pos.z+148);
                if(d.magnitude<.08f){motor.HardStop();trail.Add(FormattableString.Invariant($"{g.x},{g.y},{pos.x:F4},{pos.z+148:F4},{pos.y:F4}"));ok=true;break;}
                motor.SetIntent(d.normalized,0);motor.Tick(1f/60);if(k%30==0)yield return null;
            }if(!ok)throw new Exception("stalled route "+g);
        }
        File.WriteAllLines(Path.Combine(HallPostsEditor.Root,"Reports/walk-"+Tag+".csv"),trail);
    }
}
