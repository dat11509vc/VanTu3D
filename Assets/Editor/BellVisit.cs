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
public static class BellVisit {
    static BellVisit(){EditorApplication.update+=Tick;}
    const string Key="bell-court-study";static string Stage=>SessionState.GetString(Key,"");static IEnumerator job;static int frame;static double end;
    static UXApp app;static CharacterController cc;static IAvatarMotor motor;static readonly List<string> report=new();
    public static void Old(){Start("mp1",BellEditor.Base);}public static void New(){Start("study",BellEditor.Main);}
    static void Start(string s,string path){EditorSceneManager.OpenScene(path);SessionState.SetString(Key,s);EditorApplication.EnterPlaymode();}
    static void Tick(){
        if(!Application.isPlaying||Stage==""||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;cc=app.actor;motor=app.Motor;job=Run();end=EditorApplication.timeSinceStartup+140;}
            if(EditorApplication.timeSinceStartup>end)throw new Exception("Time limit");if(!job.MoveNext())Done(0);}
        catch(Exception ex){report.Add("FAIL "+ex);Done(4);}
    }
    static void Done(int code){File.WriteAllLines(Path.Combine(BellEditor.Root,"Reports/walk-"+Stage+".txt"),report);SessionState.EraseString(Key);EditorApplication.Exit(code);}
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
        var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(BellEditor.Root,"Views/"+Stage+"_"+name+(vertical?"_port":"")+".png"),tex.EncodeToPNG());
        c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);
    }
    static IEnumerator Run(){
        for(int i=0;i<18;i++)yield return null;
        bool study=Stage=="study";Check(Vector2.Distance(new Vector2(cc.transform.position.x,cc.transform.position.z),study?new(-59,-55):new(0,-144))<.12f,"spawn "+cc.transform.position.ToString("F3"));
        Shot(app.view,"spawn",false,true);app.enabled=false;
        foreach(var mr in cc.GetComponentsInChildren<Renderer>())mr.enabled=false;
        var cam=new GameObject("Bell pavilion eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
        foreach(var (name,p,t,both) in new (string,Vector3,Vector3,bool)[]{
            ("overlap",new(-71,1.65f,-56),new(0,12,30),true),("west",new(-77.2f,1.65f,-80),new(-16,7,0),true),("northbank",new(-62,1.65f,-56),new(-59,5.0f,-38),true),
            ("approach",new(-69,1.65f,-61),new(-59,6.85f,-38),true),
            ("casting",new(-57.30f,2.10f,-42.15f),new(-59,3.50f,-38),true),
            ("yoke",new(-56.95f,2.10f,-39.5f),new(-59,5.97f,-38),true),
            ("hall",new(-55.35f,2.10f,-37.5f),new(0,12,30),false),
            ("axis",new(0,1.65f,-70),new(0,11,28),false)}){
            cam.transform.position=p;cam.transform.LookAt(t);courses.Inspect(p);
            for(int k=0;k<8;k++)yield return null;
            if(name=="west"||name=="northbank"){while(!pond.Bound)yield return null;pond.Evaluate(p);}
            Shot(cam,name,false);if(both)Shot(cam,name,true);
        }
        var roof=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"}.Contains(m.name)&&m.sharedMaterials.Any(v=>v&&AssetDatabase.GetAssetPath(v)=="Assets/RoofCourses/Ceramic.mat")).ToDictionary(m=>m,m=>m.sharedMaterials);
        Check(roof.Count==3,"three S2 skins in sight test");
        var gallery=study?GameObject.Find("GChu1 | bell pavilion study").GetComponentsInChildren<MeshRenderer>():new[]{"Clay","Timber","Granite"}.Select(k=>GameObject.Find("BELL__"+k).GetComponent<MeshRenderer>()).ToArray();
        var mask=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mask.color=Color.magenta;foreach(var pair in roof)pair.Key.sharedMaterials=Enumerable.Repeat(mask,pair.Value.Length).ToArray();
        var sight=new List<string>{"station,x,eye_y,z,visible_shell_pixels,without_pavilion_shell_pixels"};
        foreach(var (label,p) in new (string,Vector3)[]{("west-bank",new(-77.2f,1.65f,-80)),("north-bank",new(-62,1.65f,-56)),("southwest",new(-71,1.65f,-56)),("southeast",new(-46,1.65f,-58)),("porch",new(-55.35f,2.10f,-37.5f))}){
            cam.transform.position=p;cam.transform.LookAt(new Vector3(0,12,30));cam.aspect=960f/540;cam.fieldOfView=2*Mathf.Atan(18f/29/cam.aspect)*Mathf.Rad2Deg;courses.Inspect(p);
            var a=new int[study&&label=="southwest"?5:2];for(int h=0;h<a.Length;h++){
                foreach(var g in gallery){
                    bool casting=g.name=="BellSkin__Cast"||g.name=="BellSkin__Bands"||g.name=="BellCraft__Brass";
                    bool skin=g.name.StartsWith("BellSkin__")&&!casting||g.name=="BellCraft__Crest";
                    g.enabled=h==0||(h==2&&!casting)||(h==3&&!skin)||(h==4&&(casting||skin));
                }yield return null;
                var rt=new RenderTexture(960,540,24);rt.Create();cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);var prev=RenderTexture.active;RenderTexture.active=rt;
                var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();a[h]=tex.GetPixels32().Count(t=>t.r>150&&t.b>150&&t.g<85);
                if(label=="west-bank"&&h==0)File.WriteAllBytes(Path.Combine(BellEditor.Root,"Reports/mask-"+Stage+".png"),tex.EncodeToPNG());
                cam.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);
            }
            if(a.Length==5)File.WriteAllText(Path.Combine(BellEditor.Root,"Reports/occlusion.csv"),"full,no_pavilion,no_casting,no_roof_skins,casting_and_skins_only\n"+string.Join(",",a));Check(a[1]>100,"valid roof reference "+label);sight.Add(FormattableString.Invariant($"{label},{p.x},{p.y},{p.z},{a[0]},{a[1]}"));
        }
        foreach(var g in gallery)g.enabled=true;foreach(var pair in roof)pair.Key.sharedMaterials=pair.Value;UnityEngine.Object.Destroy(mask);
        File.WriteAllLines(Path.Combine(BellEditor.Root,"Reports/sight-"+Stage+".csv"),sight);
        if(!study)yield break;
        PoseAt(-59,-55,.05f);
        foreach(var dest in new[]{new Vector2(-59,-45),new(-59,-43.64f),new(-59,-43.16f),new(-59,-42.60f),new(-57.40f,-42.4f),new(-57.40f,-38),new(-57.4f,-34.6f),new(-60.85f,-34.6f),new(-60.85f,-41.7f),new(-59,-42.60f),new(-59,-46)})foreach(var _ in Move(dest.x,dest.y))yield return null;
        Check(cc.transform.position.y<.09f,"descended to courtyard");
        PoseAt(-56.9f,-38,.51f);motor.SetIntent(Vector2.left,0);for(int j=0;j<100;j++)motor.Tick(1f/60);Check(cc.transform.position.x> -57.9f&&cc.transform.position.x< -57.15f,"casting blocks approach "+cc.transform.position);
        PoseAt(-59,-46,.04f);
        foreach(var dest in new[]{new Vector2(-59,-49),new(0,-49),new(0,24.6f)})foreach(var _ in Move(dest.x,dest.y))yield return null;Check(cc.transform.position.y>3.5f,"main hall door");
    }
}
