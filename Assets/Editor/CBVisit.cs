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

[InitializeOnLoad] public static class CBVisit{
    const string Key="cb1-art-visit";
    static string Tag=>SessionState.GetString(Key,"");
    static IEnumerator task;static int last;static double deadline;
    static CBVisit(){EditorApplication.update+=Tick;}
    static void Begin(string tag,string scene){
        EditorBuildSettings.scenes=new[]{scene,TimberEditor.East,TimberEditor.Pond}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        EditorSceneManager.OpenScene(scene); SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();
    }
    public static void Run()=>Begin("CB",CBEditor.Main);
    public static void Measure()=>Begin("measure",CBEditor.Main);
    public static void Perf()=>Begin("perf",CBEditor.Main);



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
        cam.targetTexture=target;cam.aspect=(float)w/h;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(CBEditor.Root,"Views",Tag+"-"+station+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
    }
    static IEnumerator Walk(UXApp app){
        for(int j=0;j<18;j++)yield return null;var choice=UnityEngine.Object.FindAnyObjectByType<CBChoice>();var button=app.Hud.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(o=>o.name=="Central bay comparison");
        if(!choice||!choice.Active||!GameObject.Find("MP1 | 18 interior post contacts")||!GameObject.Find("E1__Paving")||!GameObject.Find("G1 | Tam quan MP1"))throw new Exception("study context");
        if(Tag=="perf"){
          app.TestMode=true;var rows=new List<string>{"state,view,frame,draws,setpass,triangles,vertices,unity_stats_draws"};
          var recs=new List<Unity.Profiling.ProfilerRecorder>();
          try{
           foreach(string name in new[]{"Draw Calls Count","SetPass Calls Count","Triangles Count","Vertices Count"})recs.Add(Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,name,1));
           var rt=new RenderTexture(960,540,24);rt.Create();var old=app.view.targetTexture;app.view.targetTexture=rt;app.view.aspect=16f/9;app.OverrideViewport(960,540,new Rect(0,0,960,540));
           foreach(var (key,x,y,yaw) in new[]{("door",0f,171.5f,0f),("pause",0f,181.5f,0f),("side",14f,181.5f,-76f)})foreach(int mode in new[]{0,1,2}){
             app.actor.enabled=false;app.actor.transform.position=Site(x,y,3.7f);app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();choice.Select(mode!=0);foreach(var lamp in choice.proposal.GetComponentsInChildren<Light>(true))lamp.shadows=mode==2?LightShadows.None:LightShadows.Hard;app.Follow.Pitch=13;app.Follow.Yaw=yaw;
             for(int j=0;j<70;j++)yield return null;
             for(int j=0;j<35;j++){yield return null;var c=recs.Select(v=>v.Valid?v.LastValue:-1).ToArray();rows.Add($"{(mode==0?"SB1":mode==1?"CB1":"unshadowed")},{key},{j},{string.Join(",",c)},{UnityStats.drawCalls}");}
           }
           // Isolate the image effect at a fixed native camera, after sampling the actual PlayerLoop.
           foreach(var (key,x,y,yaw) in new[]{("pause",0f,181.5f,0f),("side",14f,181.5f,-76f)}){
            app.actor.enabled=false;app.actor.transform.position=Site(x,y,3.7f);app.actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();app.Follow.Pitch=13;app.Follow.Yaw=yaw;
            choice.Select(true);foreach(bool shadows in new[]{true,false}){
             foreach(var light in choice.proposal.GetComponentsInChildren<Light>())light.shadows=shadows?LightShadows.Hard:LightShadows.None;
             for(int j=0;j<70;j++)yield return null;app.view.targetTexture=rt;Photo(app.view,key+(shadows?"-shadowed":"-unshadowed"),false);app.view.targetTexture=rt;
            }
           }
           choice.Select(true);
           var surveyCamera=new GameObject("Shadow diagnostics").AddComponent<Camera>();surveyCamera.CopyFrom(app.view);surveyCamera.enabled=false;surveyCamera.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=surveyCamera;
           foreach(var (key,p,t,lens) in new (string,Vector3,Vector3,float)[]{
            ("foot",Site(1.8f,184.1f,4.7f),Site(3.5f,185.6f,4.15f),36),("clamp",Site(-2.2f,180.3f,7.85f),Site(-3.5f,178.88f,8.1f),40),
            ("outside-front",Site(0,166,5.28f),Site(0,186,6),28),("outside-east",Site(30,180,1.65f),Site(24,182,7),27),("outside-back",Site(2,211,1.65f),Site(0,197.3f,6),27),
            ("return",Site(-8,190.8f,5.256f),Site(0,172,6.1f),24)}){
            surveyCamera.transform.position=p;surveyCamera.transform.LookAt(t);surveyCamera.fieldOfView=2*Mathf.Atan(18f/lens/(16f/9))*Mathf.Rad2Deg;
            foreach(bool shadows in new[]{true,false}){foreach(var light in choice.proposal.GetComponentsInChildren<Light>())light.shadows=shadows?LightShadows.Hard:LightShadows.None;for(int j=0;j<8;j++)yield return null;Photo(surveyCamera,key+(shadows?"-shadowed":"-unshadowed"),false);}
           }
           app.view.targetTexture=old;rt.Release();File.WriteAllLines(Path.Combine(CBEditor.Root,"Reports/editor-render.csv"),rows);
          }finally{foreach(var v in recs)v.Dispose();}yield break;
        }
        var pt=RectTransformUtility.WorldToScreenPoint(app.view,button.transform.TransformPoint(button.GetComponent<RectTransform>().rect.center));if(!app.Hud.HitTest(pt))throw new Exception("UI collision");
        button.onClick.Invoke();if(choice.Active||choice.proposal.activeSelf)throw new Exception("reference");button.onClick.Invoke();app.OpenSettings();yield return null;yield return null;if(button.gameObject.activeSelf)throw new Exception("settings overlap");app.CloseSettings();yield return null;
        var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;var actor=app.actor;var motor=app.Motor;
        foreach(var m in actor.GetComponentsInChildren<Renderer>())m.enabled=false;
        var cam=new GameObject("Matched visitor").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        if(Tag=="measure"){
          var inv=new List<string>{"name,triangles,vertices,vertex_stream_bytes,index_bytes"};
          foreach(var mf in choice.proposal.GetComponentsInChildren<MeshFilter>()){var m=mf.sharedMesh;int stride=0;for(int j=0;j<m.vertexBufferCount;j++)stride+=m.GetVertexBufferStride(j);
           long indices=0;for(int j=0;j<m.subMeshCount;j++)indices+=m.GetIndexCount(j);inv.Add($"{mf.name},{indices/3},{m.vertexCount},{m.vertexCount*stride},{indices*(m.indexFormat==IndexFormat.UInt16?2:4)}");}
          File.WriteAllLines(Path.Combine(CBEditor.Root,"Reports/new-mesh.csv"),inv);
          foreach(bool on in new[]{false,true}){
            choice.Select(on);var ren=GameObject.Find(on?"CB1 Body":"Folded gauge").GetComponent<MeshRenderer>();var original=ren.sharedMaterial;var marker=new Material(Shader.Find("Hidden/VTLab/Normal zones"));int layer=ren.gameObject.layer;
            foreach(bool port in new[]{false,true})foreach(var (key,sy) in new[]{("door",171.5f),("pause",181.5f)}){
             app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));actor.enabled=false;actor.transform.position=Site(0,sy,3.70f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<30;j++)motor.Tick(1f/60);
             app.Follow.Pitch=13;app.Follow.Yaw=0;for(int j=0;j<160;j++)app.Follow.Tick(1f/60,port,false,Vector3.zero);
             cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;course.Inspect(cam.transform.position);for(int j=0;j<6;j++)yield return null;
             string name=(on?"CB1":"SB1")+"-"+key;Photo(cam,name,port);ren.sharedMaterial=marker;ren.gameObject.layer=31;int all=cam.cullingMask;cam.cullingMask=all|1<<31;Photo(cam,name+"-mask",port);
             cam.cullingMask=1<<31;var clear=cam.clearFlags;var bg=cam.backgroundColor;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;Photo(cam,name+"-iso",port);
             cam.clearFlags=clear;cam.backgroundColor=bg;cam.cullingMask=all;ren.sharedMaterial=original;ren.gameObject.layer=layer;
            }
          }
          choice.Select(true);
          // Same receivers, geometry, texture and camera. Zero only the analytic specular term.
          var receivers=choice.proposal.GetComponentsInChildren<MeshRenderer>().Where(o=>o.name.StartsWith("CB1 ")).ToArray();
          var materials=receivers.Select(o=>o.sharedMaterial).Distinct().ToArray();cam.transform.position=Site(1.8f,184.1f,4.7f);cam.transform.LookAt(Site(3.5f,185.6f,4.15f));cam.fieldOfView=2*Mathf.Atan(18f/36/(16f/9))*Mathf.Rad2Deg;
          foreach(bool use in new[]{true,false}){foreach(var mat in materials)mat.SetFloat("_SpecScale",use?1:0);for(int j=0;j<4;j++)yield return null;Photo(cam,use?"highlight-on":"highlight-off",false);}
          foreach(var mat in materials)mat.SetFloat("_SpecScale",1);yield break;
        }
        var stations=new (string key,Vector3 p,Vector3 aim,float lens)[]{
         ("arrive",Site(0,171.5f,5.28f),Site(0,185.8f,5.85f),30),("bay",Site(-1.9f,177,5.26f),Site(1,185,5.45f),24),
         ("foot",Site(1.8f,184.1f,4.7f),Site(3.5f,185.6f,4.15f),36),("bracket",Site(-2.2f,180.3f,7.85f),Site(-3.5f,178.88f,8.1f),40),
         ("east",Site(14,181.5f,5.256f),Site(0,186,5.9f),26),("return",Site(-8,190.8f,5.256f),Site(0,172,6.1f),24),
         ("under",Site(-2.2f,180.4f,5.256f),Site(-3.5f,179,8.1f),30),("yard",Site(0,108,1.65f),Site(0,179,14),29)};
        var log=new List<string>{"proposal,x,site_y,actual_x,actual_y,foot_h,walk_m"};var phys=new List<string>{"proposal,x,y,sign,offset"};
        foreach(bool on in new[]{false,true}){
          choice.Select(on);string label=on?"CB1":"SB1";
          if(on&&(choice.proposal.GetComponentsInChildren<Light>().Count(l=>l.enabled)!=2||choice.proposal.GetComponentsInChildren<MeshRenderer>().Length!=10))throw new Exception("kit");
          foreach(var st in stations){
            cam.transform.position=st.p;cam.transform.LookAt(st.aim);course.Inspect(st.p);for(int k=0;k<8;k++)yield return null;
            foreach(bool port in new[]{false,true}){cam.fieldOfView=2*Mathf.Atan(18f/st.lens/(port?1f:16f/9))*Mathf.Rad2Deg;Photo(cam,label+"-"+st.key,port);}
          }
          foreach(bool port in new[]{false,true})foreach(var (site,sy) in new[]{("door",171.5f),("pause",181.5f)}){
            app.OverrideViewport(port?540:960,port?960:540,new Rect(0,0,port?540:960,port?960:540));actor.enabled=false;actor.transform.position=Site(0,sy,3.70f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<25;i++)motor.Tick(1f/60);
            app.Follow.Pitch=13;app.Follow.Yaw=0;for(int i=0;i<160;i++)app.Follow.Tick(1f/60,port,false,Vector3.zero);
            cam.transform.SetPositionAndRotation(app.view.transform.position,app.view.transform.rotation);cam.fieldOfView=app.view.fieldOfView;course.Inspect(cam.transform.position);yield return null;Photo(cam,label+"-player-"+site,port);
          }
          foreach(float x in new[]{-3.5f,3.5f})foreach(float y in new[]{178.4f,185.6f})foreach(int sign in new[]{-1,1}){
            actor.enabled=false;actor.transform.position=Site(x-sign*1.65f,y,3.70f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();motor.SetIntent(new(sign,0),0);for(int i=0;i<90;i++)motor.Tick(1f/60);
            float off=(actor.transform.position.x-x)*sign;if(off>-.54f)throw new Exception("pillar");phys.Add(FormattableString.Invariant($"{on},{x},{y},{sign},{off:F4}"));
          }
          actor.enabled=false;actor.transform.position=Site(0,170.4f,3.70f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();float dist=0;
          foreach(var g in new Vector2[]{new(0,175),new(0,181.5f),new(14,181.5f),new(14,190.8f),new(-14,190.8f),new(-14,181.5f),new(0,181.5f),new(0,170.4f)}){
            bool ok=false;for(int k=0;k<1500;k++){var pos=actor.transform.position;var d=g-new Vector2(pos.x,pos.z+148);
              if(d.magnitude<.08f){motor.HardStop();log.Add(FormattableString.Invariant($"{on},{g.x},{g.y},{pos.x:F4},{pos.z+148:F4},{pos.y:F4},{dist:F4}"));ok=true;break;}
              motor.SetIntent(d.normalized,0);motor.Tick(1f/60);var delta=actor.transform.position-pos;dist+=new Vector2(delta.x,delta.z).magnitude;if(k%32==0)yield return null;
            }if(!ok)throw new Exception("stalled "+g);
          }
        }
        File.WriteAllLines(Path.Combine(CBEditor.Root,"Reports/walk.csv"),log);File.WriteAllLines(Path.Combine(CBEditor.Root,"Reports/contacts-play.csv"),phys);
    }
}
