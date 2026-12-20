using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Profiling;
using VanTu.UX00R02B;

[InitializeOnLoad]
public static class EastLive {
    static EastLive(){EditorApplication.update+=Tick;}
    static UXApp app;static EastHallStream stream;static Camera cam;static CharacterController cc;static LocalMotor motor;static IEnumerator trial;
    static List<string> log=new();static double deadline;static int lastFrame;
    static string Root=>Environment.GetEnvironmentVariable("EAST_ROOT");
    public static void Start(){EditorSceneManager.OpenScene(EastEditor.Main);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(EastEditor.Main,true),new EditorBuildSettingsScene(EastEditor.Detail,true)};SessionState.SetBool("east-run",true);EditorApplication.EnterPlaymode();}
    static void Tick(){
        if(!SessionState.GetBool("east-run",false)||!Application.isPlaying||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;
        try{
            if(trial==null){
                app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;
                stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();cc=app.actor;foreach(var playerRenderer in cc.GetComponentsInChildren<Renderer>())playerRenderer.enabled=false;app.enabled=false;motor=new LocalMotor(cc);
                cam=new GameObject("Inspection camera").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=true;app.view.enabled=false;
                UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;trial=Run();deadline=EditorApplication.timeSinceStartup+230;
            }
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout: "+cc.transform.position+" bound="+stream.Bound);
            if(!trial.MoveNext())End(0);
        }catch(Exception ex){log.Add(ex.ToString());Debug.LogException(ex);End(7);}
    }
    static void End(int code){File.WriteAllLines(Path.Combine(Root,"Reports/live.txt"),log);SessionState.SetBool("east-run",false);EditorApplication.Exit(code);}
    static void Check(bool ok,string what){log.Add((ok?"OK ":"FAIL ")+what);if(!ok)throw new Exception(what);}
    static bool Loaded=>SceneManager.GetSceneByName(EastHallStream.DetailScene).isLoaded;
    static int Resident()=>Resources.FindObjectsOfTypeAll<Mesh>().Count(m=>m.name.StartsWith("Fixed")&&m.name.Contains("__")||m.name.StartsWith("Surface_")||m.name=="FrontCraft__Wood");
    static void Pose(string key,bool vertical){
        var (p,t,lens)=key switch{
            "junction"=>(new Vector3(34,1.65f,-44),new Vector3(55,4.5f,-25),30f),
            "front"=>(new Vector3(55,1.65f,-44),new Vector3(55,4.1f,-25),28f),
            "eave"=>(new Vector3(49.3f,2.45f,-34.4f),new Vector3(52.4f,4.25f,-29.3f),25f),
            "rear"=>(new Vector3(71.4f,1.65f,-10),new Vector3(57,4,-24),28f),
            _=>(new Vector3(0,1.65f,-40),new Vector3(0,14.1f,30),29f)};
        cam.transform.position=p;cam.transform.LookAt(t);cam.aspect=vertical?504f/896:896f/504;cam.fieldOfView=2*Mathf.Atan(18f/lens/(vertical?1:cam.aspect))*Mathf.Rad2Deg;
        foreach(var l in UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None))l.Apply(p);
    }
    static void Shot(string label,string key,bool port){
        int w=port?504:896,h=port?896:504;var rt=new RenderTexture(w,h,24);rt.Create();var old=cam.targetTexture;cam.targetTexture=rt;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;var img=new Texture2D(w,h,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,w,h),0,0);img.Apply();File.WriteAllBytes(Path.Combine(Root,"Views/"+label+"_"+key+(port?"_port":"_land")+".png"),img.EncodeToPNG());
        cam.targetTexture=old;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(img);
    }
    static IEnumerable<int> Photos(string version){
        foreach(var key in new[]{"junction","front","eave","rear","yard"})foreach(bool vertical in new[]{false,true}){
            Pose(key,vertical);
            double end=EditorApplication.timeSinceStartup+.58;while(EditorApplication.timeSinceStartup<end)yield return 0;
            Shot(version,key,vertical);
        }
    }
    static IEnumerable<int> Move(Vector2 target){
        float low=100,high=-100;
        for(int i=0;i<4000;i++){
            var p=cc.transform.position;var d=target-new Vector2(p.x,p.z);
            if(d.magnitude<.13f){motor.HardStop();Check(low>-.1f,"arrived "+p.ToString("F3")+" low/high="+low+"/"+high);yield break;}
            motor.SetIntent(d.normalized,0);motor.Tick(1f/60);low=Mathf.Min(low,cc.transform.position.y);high=Mathf.Max(high,cc.transform.position.y);
            if(i%10==0)yield return 0;
        }throw new Exception("route stopped "+cc.transform.position+" target="+target);
    }
    static IEnumerator Run(){
        yield return null;Check(!Loaded&&!stream.Bound&&stream.loads==0,"no east detail at spawn");
        int cold=Resident();log.Add("tracked resident meshes at spawn="+cold);
        var original=GameObject.Find("MP1 | arrival review").GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("D2-R1__")).ToArray();
        foreach(var r in original){r.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/ArrivalMP1/"+r.name+".asset");r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/ArrivalMP1/"+r.name.Split(new[]{"__"},StringSplitOptions.None)[1]+".mat");r.enabled=true;}foreach(var r in stream.proxy)r.enabled=false;
        foreach(var _ in Photos("blockout"))yield return null;
        foreach(var r in original){r.enabled=false;r.GetComponent<MeshFilter>().sharedMesh=null;r.sharedMaterials=Array.Empty<Material>();}foreach(var r in stream.proxy)r.enabled=true;
        foreach(var _ in Photos("proxy"))yield return null;
        foreach(var p in new[]{new Vector2(0,-49),new Vector2(55,-49),new Vector2(55,-34),new Vector2(55,-31.1f)})foreach(var _ in Move(p))yield return null;
        while(!stream.Bound)yield return null;
        var detail=SceneManager.GetSceneByName(EastHallStream.DetailScene);var rr=detail.GetRootGameObjects()[0].GetComponentsInChildren<MeshRenderer>();
        var bounds=rr[0].bounds;foreach(var m in rr)bounds.Encapsulate(m.bounds);
        Check(rr.Length>0&&Mathf.Abs(bounds.center.x-55)<.1f&&Mathf.Abs(bounds.max.y-11.45f)<.03f,"near render bounds "+bounds);
        Check(cc.transform.position.y>.85f,"old stair and detailed porch share level");
        log.Add("near mesh bytes="+rr.Sum(m=>Profiler.GetRuntimeMemorySizeLong(m.GetComponent<MeshFilter>().sharedMesh))+" near renderers="+rr.Length+" tracked resident="+Resident());
        foreach(var _ in Photos("active"))yield return null;
        foreach(var p in new[]{new Vector2(55,-49),new Vector2(-5,-49)})foreach(var _ in Move(p))yield return null;
        while(Loaded||stream.Bound)yield return null;for(int i=0;i<45;i++)yield return null;
        Check(stream.proxy.All(r=>r.enabled)&&!stream.display.enabled,"far proxy restored");log.Add("tracked after eviction="+Resident());
        foreach(var _ in Move(new Vector2(26,-49)))yield return null;while(!stream.Bound)yield return null;
        Check(stream.loads==2&&stream.releases==1,"re-entry loads exactly twice");
        foreach(var _ in Move(new Vector2(-6,-49)))yield return null;while(Loaded)yield return null;
        Check(stream.releases==2,"second eviction");log.Add("final far present="+stream.proxy.All(r=>r.enabled));
    }
}


