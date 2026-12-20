using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static class ThresholdView {
    const string Key="outside-door-brief";
    static IEnumerator run;static int frame;static double until;
    static string root=>Environment.GetEnvironmentVariable("THRESHOLD_STUDY");
    static ThresholdView(){EditorApplication.update+=Tick;}
    public static void Inspect(){EditorSceneManager.OpenScene("Assets/CourtPaving/CeremonialWalk.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
    static void Tick(){
        if(!Application.isPlaying||!SessionState.GetBool(Key,false)||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(run==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;run=Go(app);until=EditorApplication.timeSinceStartup+150;}
        if(EditorApplication.timeSinceStartup>until)throw new Exception("timeout");if(!run.MoveNext())End(0);}catch(Exception e){Debug.LogException(e);End(3);}
    }
    static void End(int code){SessionState.EraseBool(Key);EditorApplication.Exit(code);}
    static int Shot(Camera camera,int w,int h,string file=null){
        var rt=new RenderTexture(w,h,24);rt.Create();camera.targetTexture=rt;camera.aspect=(float)w/h;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(camera,req);RenderPipeline.SubmitRenderRequest(camera,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();
        if(file!=null)File.WriteAllBytes(Path.Combine(root,"Views",file+".png"),im.EncodeToPNG());
        var count=im.GetPixels32().Count(c=>c.r>180&&c.b>180&&c.g<65);RenderTexture.active=prev;camera.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(rt);return count;
    }
    static IEnumerator Go(UXApp app){
        for(int i=0;i<12;i++)yield return null;app.enabled=false;QualitySettings.renderPipeline=app.proofPipeline;
        var test=GameObject.CreatePrimitive(PrimitiveType.Cube);test.name="Test plane | no liturgical content";test.layer=31;test.GetComponent<Collider>().enabled=false;
        test.transform.localScale=new(2,2.6f,.02f);var face=test.GetComponent<MeshRenderer>();
        var clay=new Material(Shader.Find("Universal Render Pipeline/Lit"));clay.color=new Color(.66f,.60f,.49f);clay.SetFloat("_Smoothness",.13f);
        var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.color=Color.magenta;
        var actor=app.actor;var avatar=actor.GetComponentsInChildren<Renderer>();
        var cam=new GameObject("Same projection, isolated observer").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        var shadows=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();shadows.eye=cam;
        var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
        var data=new List<string>{"station,mode,aspect,target_site_y,eye_x,eye_z_site,eye_height,visible,without_avatar,unobstructed_on_screen"};
        foreach(var (station,x,y,z) in new (string,float,float,float)[]{("yard",0,0,-40),("toe",0,0,-5.7f),("approach",0,3.63f,21.5f),("outside",0,3.63f,23.5f),("west",-1.25f,3.63f,23.5f),("east",1.25f,3.63f,23.5f),("wide",2.5f,3.63f,23.5f)}){
            actor.enabled=false;actor.transform.position=new(x,y+.06f,z);actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();for(int n=0;n<20;n++)app.Motor.Tick(1f/60);
            foreach(bool portrait in new[]{false,true})foreach(bool native in new[]{false,true}){
                var p=portrait?"P":"L";int w=portrait?540:960,h=portrait?960:540;string mode=native?"follow":"eye";
                app.OverrideViewport(w,h,new Rect(0,0,w,h));app.Follow.Yaw=0;app.Follow.Pitch=13;for(int i=0;i<150;i++)app.Follow.Tick(1f/60,portrait,false,Vector3.zero);
                if(native){cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;}
                else{cam.transform.position=new(x,y+1.65f,z);cam.transform.LookAt(new Vector3(0,6,38));cam.fieldOfView=portrait?58:55;}
                var enabled=avatar.Select(a=>a.enabled).ToArray();if(!native)foreach(var a in avatar)a.enabled=false;
                vis.Inspect(cam.transform.position);for(int i=0;i<8;i++)yield return null;
                foreach(int site in new[]{180,186,192}){
                    test.transform.position=new Vector3(0,6,site-148+.01f);
                    int mask=cam.cullingMask;cam.cullingMask|=1<<31;face.sharedMaterial=clay;
                    var label=station+"-"+mode+"-"+p+"-"+site;
                    bool photo=(site==186&&station=="outside")||(station=="outside"&&native&&portrait)||(site==186&&!native&&!portrait&&station!="wide");
                    if(photo){Shot(cam,w,h,label);face.enabled=false;Shot(cam,w,h,label+"-empty");face.enabled=true;}
                    face.sharedMaterial=mark;int visible=Shot(cam,w,h,photo?label+"-mask":null);
                    foreach(var a in avatar)a.enabled=false;int noActor=native?Shot(cam,w,h):visible;
                    for(int j=0;j<avatar.Length;j++)avatar[j].enabled=native&&enabled[j];
                    var clear=cam.clearFlags;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.cullingMask=1<<31;
                    int possible=Shot(cam,w,h);cam.cullingMask=mask;cam.clearFlags=clear;
                    var eye=cam.transform.position;
                    data.Add(FormattableString.Invariant($"{station},{mode},{p},{site},{eye.x:F2},{eye.z+148:F2},{eye.y:F2},{visible},{noActor},{possible}"));
                }
                for(int j=0;j<avatar.Length;j++)avatar[j].enabled=enabled[j];
            }
        }
        File.WriteAllLines(Path.Combine(root,"Reports/projected.csv"),data);
    }
}

