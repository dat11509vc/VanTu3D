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

[InitializeOnLoad] public static class WelcomeReadProbe{
    const string Key="wp1-native-readback";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static WelcomeReadProbe(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    
    public static void Candidate()=>Begin("v34",WestWelcomeEditor.Main);
    public static void Base()=>Begin("v33",InnerTiesEditor.Main);
    static void Finish(int code){
        SessionState.EraseString(Key);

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

    static IEnumerator Walk(UXApp app){
     for(int i=0;i<16;i++)yield return null;
     app.TestMode=true;var cam=app.view;var cc=app.actor;var follow=app.Follow;
     var cut=UnityEngine.Object.FindAnyObjectByType<WelcomeMapView>();var refs=cc.GetComponentsInChildren<Renderer>(true);
     var route=GameObject.Find("WP1__MapRoute").GetComponent<MeshRenderer>();var normal=route.sharedMaterial;var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.SetColor("_BaseColor",Color.magenta);
     var rows=new List<string>{"station,portrait,mode,ink_pixels,avatar_state_restored"};
     foreach(var (name,x,y,h,yaw) in new[]{("desk",-54.18f,26.42f,.475f,-90f),("away",-54.18f,26.42f,.475f,80f),("turn",-30f,28.7f,.025f,-90f)}){
      cc.enabled=false;cc.transform.position=Site(x,y,h);cc.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
      foreach(bool port in new[]{false,true}){
       int w=port?540:960,hg=port?960:540;app.OverrideViewport(w,hg,new Rect(0,0,w,hg));var target=RenderTexture.GetTemporary(w,hg,24);cam.targetTexture=target;cam.aspect=(float)w/hg;follow.Yaw=yaw;follow.Pitch=2;
       // Let Update and LateUpdate place the native camera and actor.
       for(int j=0;j<75;j++)yield return null;
       route.sharedMaterial=mark;var im=new Texture2D(w,hg,TextureFormat.RGBA32,false);var counts=new List<int>();
       foreach(string mode in new[]{"normal","no-cutaway","no-avatar"}){
        cut.enabled=mode=="normal";var enabled=refs.Select(q=>q.enabled).ToArray();if(mode=="no-avatar")foreach(var rr in refs)rr.enabled=false;
        var before=refs.Select(q=>q.forceRenderingOff).ToArray();
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        var prev=RenderTexture.active;RenderTexture.active=target;im.ReadPixels(new Rect(0,0,w,hg),0,0);im.Apply();RenderTexture.active=prev;
        int count=0;foreach(var c in im.GetRawTextureData<Color32>())if(c.r>170&&c.b>170&&c.g<80)count++;
        bool restored=before.SequenceEqual(refs.Select(q=>q.forceRenderingOff));if(!restored)throw new Exception("avatar visibility leak");rows.Add($"{name},{port},{mode},{count},{restored}");counts.Add(count);
        for(int i=0;i<refs.Length;i++)refs[i].enabled=enabled[i];
       }
       if(name=="desk"&&(counts[0]<=counts[1]||counts[0]!=counts[2]))throw new Exception("desk ink "+string.Join(",",counts));
       if(name!="desk"&&counts[0]!=counts[1])throw new Exception("outside desk");
       cut.enabled=true;route.sharedMaterial=normal;cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(im);
      }
     }
     File.WriteAllLines(Path.Combine(WestWelcomeEditor.Root,"Reports/map-native.csv"),rows);
     app.enabled=false;var contacts=new List<string>{"name,x,site_y,owner,distance"};
     foreach(var tup in new[]{("marker",-32.64f,28.5f,1f,0f,1f,"direction board"),("door",-63f,30f,2f,0f,-1f,"closed service leaf"),("column",-51.2f,25.65f,2f,-1f,0f,"post shoe"),("east-wall",-54f,22.4f,2f,-1f,0f,"east room wall"),("counter",-53.5f,26.45f,1.5f,-1f,0f,"welcome desk"),("seat",-71f,30.4f,.88f,0f,-1f,"seat")}){
      var (n,x,y,h,dx,dy,expected)=tup;if(!Physics.Raycast(Site(x,y,h),new Vector3(dx,0,dy),out var hit,4,1<<10)||hit.collider.name!=expected)throw new Exception("contact "+n+" got "+(hit.collider?hit.collider.name:"NONE"));
      contacts.Add(FormattableString.Invariant($"{n},{x},{y},{expected},{hit.distance:F4}"));
     }
     File.WriteAllLines(Path.Combine(WestWelcomeEditor.Root,"Reports/contacts.csv"),contacts);
    }
}
