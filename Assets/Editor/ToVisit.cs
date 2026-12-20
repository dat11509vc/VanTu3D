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
public static class ToVisit {
    static ToVisit(){EditorApplication.update+=Tick;}
    const string Key="ancestor-court-study";static string Stage=>SessionState.GetString(Key,"");static IEnumerator job;static int frame;static double end;
    static UXApp app;static CharacterController cc;static IAvatarMotor motor;static readonly List<string> report=new();
    public static void Old(){Start("mp1",ToEditor.Base);}public static void New(){Start("study",ToEditor.Main);}
    static void Start(string s,string path){EditorSceneManager.OpenScene(path);SessionState.SetString(Key,s);EditorApplication.EnterPlaymode();}
    static void Tick(){
        if(!Application.isPlaying||Stage==""||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;cc=app.actor;motor=app.Motor;job=Run();end=EditorApplication.timeSinceStartup+140;}
            if(EditorApplication.timeSinceStartup>end)throw new Exception("Time limit");if(!job.MoveNext())Done(0);}
        catch(Exception ex){report.Add("FAIL "+ex);Done(4);}
    }
    static void Done(int code){File.WriteAllLines(Path.Combine(ToEditor.Root,"Reports/walk-"+Stage+".txt"),report);SessionState.EraseString(Key);EditorApplication.Exit(code);}
    static void Check(bool v,string note){report.Add((v?"OK ":"FAIL ")+note);if(!v)throw new Exception(note);}
    static void PoseAt(float x,float z,float y){cc.enabled=false;cc.transform.position=new Vector3(x,y,z);cc.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<30;j++)motor.Tick(1f/60);}
    static IEnumerable<int> Move(float x,float z){
        for(int i=0;i<4300;i++){var p=cc.transform.position;var d=new Vector2(x-p.x,z-p.z);
            if(d.magnitude<.12f){motor.HardStop();Check(p.y>-.1f,"walk "+p.ToString("F3"));yield break;}
            motor.SetIntent(d.normalized,0);motor.Tick(1f/60);if(i%14==0)yield return 0;
        }throw new Exception("Stopped "+cc.transform.position+" toward "+x+","+z);
    }
    static void Shot(Camera c,string name,bool vertical,bool native=false){
        int w=vertical?540:960,h=vertical?960:540;c.aspect=(float)w/h;if(!native)c.fieldOfView=Mathf.Rad2Deg*2*Mathf.Atan(18f/29/(vertical?1:c.aspect));
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(ToEditor.Root,"Views/"+Stage+"_"+name+(vertical?"_port":"")+".png"),tex.EncodeToPNG());
        c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);
    }
    static Vector2 Lane(float sign,float t){
        return new Vector2(sign*(40*(1-t)*(1-t)*(1-t)+120*(1-t)*(1-t)*t+90*(1-t)*t*t+15*t*t*t),
            190*(1-t)*(1-t)*(1-t)+618*(1-t)*(1-t)*t+639*(1-t)*t*t+213*t*t*t-148);
    }
    static IEnumerator Run(){
        bool study=Stage=="study";for(int i=0;i<18;i++)yield return null;
        Check(Vector2.Distance(new Vector2(cc.transform.position.x,cc.transform.position.z),study?new(-40,42):new(0,-144))<.12f,"spawn "+cc.transform.position.ToString("F3"));
        Shot(app.view,"spawn",false,true);app.enabled=false;QualitySettings.renderPipeline=app.proofPipeline;
        foreach(var mr in cc.GetComponentsInChildren<Renderer>())mr.enabled=false;
        var cam=new GameObject("NT1 observer").AddComponent<Camera>();cam.CopyFrom(app.view);var sky=cam.gameObject.AddComponent<Skybox>();sky.material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
        foreach(var (shot,p,t,both) in new (string,Vector3,Vector3,bool)[]{
            ("axis",new(0,1.65f,-40),new(0,14.1f,30),false),
            ("west",new(-40,1.65f,42),new(0,4.25f,80),true),
            ("east",new(40,1.65f,45),new(0,4.25f,80),false),
            ("court",new(2,1.65f,53.2f),new(0,4.7f,80),true),
            ("diagonal",new(20,1.65f,62.0f),new(.5f,4.2f,80),true),
            ("doors",new(-3.4f,1.65f,73.8f),new(.7f,2.45f,79),true),
            ("ramp",new(16,1.65f,72),new(8.2f,1.0f,76.2f),false),
            ("return",new(9.5f,2.10f,76.8f),new(0,13,39),true),
            ("back",new(-16.3f,1.65f,90.7f),new(-4,4.5f,80),false)}){
            cam.transform.position=p;cam.transform.LookAt(t);courses.Inspect(p);if(stone.Distance(p)<17)while(!stone.Detailed)yield return null;
            for(int j=0;j<5;j++)yield return null;Shot(cam,shot,false);if(both)Shot(cam,shot,true);
        }
        var shells=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"}.Contains(m.name)&&m.sharedMaterials.Any(v=>v&&AssetDatabase.GetAssetPath(v)=="Assets/RoofCourses/Ceramic.mat")).ToDictionary(m=>m,m=>m.sharedMaterials);
        Check(shells.Count==3,"three roof skins");var marker=new Material(Shader.Find("Universal Render Pipeline/Unlit"));marker.color=Color.magenta;
        foreach(var k in shells)k.Key.sharedMaterials=Enumerable.Repeat(marker,k.Value.Length).ToArray();
        var results=new List<string>{"station,visible_S2_pixels"};
        foreach(var (station,p,t) in new (string,Vector3,Vector3)[]{("yard",new(0,1.65f,-40),new(0,14.1f,30)),("west",new(-40,1.65f,42),new(-8,11,37)),("east",new(40,1.65f,45),new(8,11,37)),("court-back",new(9,1.65f,66),new(0,13,39)),("threshold-back",new(0,2.10f,77.3f),new(0,13,38))}){
            cam.transform.position=p;cam.transform.LookAt(t);courses.Inspect(p);yield return null;
            cam.aspect=960f/540;cam.fieldOfView=2*Mathf.Atan(18f/29/cam.aspect)*Mathf.Rad2Deg;
            var rt=new RenderTexture(960,540,24);rt.Create();cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
            var prev=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(960,540,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,960,540),0,0);im.Apply();var px=im.GetPixels32();int count=px.Count(q=>q.r>150&&q.b>150&&q.g<80);Check(count>100,station+" sight reference");
            File.WriteAllBytes(Path.Combine(ToEditor.Root,"Reports/mask-"+Stage+"-"+station+".png"),im.EncodeToPNG());results.Add(station+","+count);
            RenderTexture.active=prev;cam.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(im);
        }
        foreach(var k in shells)k.Key.sharedMaterials=k.Value;File.WriteAllLines(Path.Combine(ToEditor.Root,"Reports/sight-"+Stage+".csv"),results);
        if(!study)yield break;
        PoseAt(0,-144,.06f);
        foreach(var target in new[]{new Vector2(0,-6),new(-40,-6),new(-40,42)})foreach(var _ in Move(target.x,target.y))yield return null;
        for(int i=1;i<=16;i++){var p=Lane(-1,i/16f);foreach(var _ in Move(p.x,p.y))yield return null;}
        foreach(var target in new[]{new Vector2(0,65),new(0,73.8f),new(0,75.25f),new(0,75.75f),new(0,77.4f)})foreach(var _ in Move(target.x,target.y))yield return null;
        Check(cc.transform.position.y>.44f,"south steps reach porch");
        motor.SetIntent(Vector2.up,0);for(int j=0;j<120;j++)motor.Tick(1f/60);Check(cc.transform.position.z>77.6f&&cc.transform.position.z<78.98f,"closed central door "+cc.transform.position.ToString("F3"));motor.HardStop();
        foreach(var target in new[]{new Vector2(0,77.0f),new(0,73),new(14.3f,73),new(14.3f,75.82f),new(12.5f,75.82f),new(10.4f,75.82f),new(8.1f,75.82f),new(6.3f,75.82f)})foreach(var _ in Move(target.x,target.y))yield return null;
        Check(cc.transform.position.y>.44f,"east slope reaches platform");
        foreach(var target in new[]{new Vector2(14.3f,75.82f),new(14.3f,70),new(15,65)})foreach(var _ in Move(target.x,target.y))yield return null;
        for(int i=1;i<=16;i++){var p=Lane(1,1-i/16f);foreach(var _ in Move(p.x,p.y))yield return null;}
        foreach(var target in new[]{new Vector2(40,-6),new(0,-6),new(0,24.6f)})foreach(var _ in Move(target.x,target.y))yield return null;
        Check(cc.transform.position.y>3.5f,"back at main door");
    }
}
