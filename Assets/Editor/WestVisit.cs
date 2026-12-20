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
public static class WestVisit {
    static WestVisit(){EditorApplication.update+=Tick;}
    const string Key="west-arcade-study";static string Stage=>SessionState.GetString(Key,"");static IEnumerator job;static int frame;static double end;
    static UXApp app;static CharacterController cc;static IAvatarMotor motor;static readonly List<string> report=new();
    public static void Old(){Start("mp1",WestEditor.Base);}public static void New(){Start("study",WestEditor.Main);}
    static void Start(string s,string path){EditorSceneManager.OpenScene(path);SessionState.SetString(Key,s);EditorApplication.EnterPlaymode();}
    static void Tick(){
        if(!Application.isPlaying||Stage==""||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;cc=app.actor;motor=app.Motor;job=Run();end=EditorApplication.timeSinceStartup+140;}
            if(EditorApplication.timeSinceStartup>end)throw new Exception("Time limit");if(!job.MoveNext())Done(0);}
        catch(Exception ex){report.Add("FAIL "+ex);Done(4);}
    }
    static void Done(int code){File.WriteAllLines(Path.Combine(WestEditor.Root,"Reports/walk-"+Stage+".txt"),report);SessionState.EraseString(Key);EditorApplication.Exit(code);}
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
        var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(WestEditor.Root,"Views/"+Stage+"_"+name+(vertical?"_port":"")+".png"),tex.EncodeToPNG());
        c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);
    }
    static IEnumerator Run(){
        for(int i=0;i<18;i++)yield return null;
        bool study=Stage=="study";Check(Vector2.Distance(new Vector2(cc.transform.position.x,cc.transform.position.z),study?new(-48,-30):new(0,-144))<.12f,"spawn "+cc.transform.position.ToString("F3"));
        Shot(app.view,"spawn",false,true);app.enabled=false;
        foreach(var mr in cc.GetComponentsInChildren<Renderer>())mr.enabled=false;
        var cam=new GameObject("Arcade eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        foreach(var (name,p,t,both) in new (string,Vector3,Vector3,bool)[]{
            ("approach",new(-46.8f,1.80f,-27.5f),new(-48.35f,2.05f,-13),true),
            ("bent",new(-47.45f,1.80f,-21.8f),new(-49.65f,3.15f,-15.2f),false),
            ("bench",new(-46.35f,1.80f,-17.8f),new(-50.26f,1.19f,-22.3f),true),
            ("hall",new(-48.7f,1.80f,-17.5f),new(0,12,30),true),
            ("edge",new(-45.1f,1.80f,-17.5f),new(0,12,30),true),
            ("rest",new(-50.275f,1.32f,-12.5f),new(-.5f,13.9f,31),false),
            ("court",new(-38,1.65f,-26),new(-48.25f,2.25f,-17),false)}){
            cam.transform.position=p;cam.transform.LookAt(t);courses.Inspect(p);for(int k=0;k<4;k++)yield return null;Shot(cam,name,false);if(both)Shot(cam,name,true);
        }
        var roof=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"}.Contains(m.name)&&m.sharedMaterials.Any(v=>v&&AssetDatabase.GetAssetPath(v)=="Assets/RoofCourses/Ceramic.mat")).ToDictionary(m=>m,m=>m.sharedMaterials);
        Check(roof.Count==3,"three S2 skins in sight test");
        var gallery=study?GameObject.Find("West gallery | three bays under review").GetComponentsInChildren<MeshRenderer>():new[]{"Clay","Timber","Granite"}.Select(k=>GameObject.Find("GALLERY_W__"+k).GetComponent<MeshRenderer>()).ToArray();
        var mask=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mask.color=Color.magenta;foreach(var pair in roof)pair.Key.sharedMaterials=Enumerable.Repeat(mask,pair.Value.Length).ToArray();
        var sight=new List<string>{"station,x,eye_y,z,visible_shell_pixels,without_gallery_shell_pixels"};
        foreach(var (label,p) in new (string,Vector3)[]{("south-seat",new(-50.275f,1.32f,-22.5f)),("north-seat",new(-50.275f,1.32f,-12.5f)),("aisle",new(-48.7f,1.8f,-17.5f)),("edge",new(-45.1f,1.8f,-17.5f)),("court",new(-43.4f,1.65f,-17.5f))}){
            cam.transform.position=p;cam.transform.LookAt(new Vector3(0,12,30));cam.aspect=960f/540;cam.fieldOfView=2*Mathf.Atan(18f/29/cam.aspect)*Mathf.Rad2Deg;courses.Inspect(p);
            var a=new int[2];for(int h=0;h<2;h++){
                foreach(var g in gallery)g.enabled=h==0;yield return null;
                var rt=new RenderTexture(960,540,24);rt.Create();cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);var prev=RenderTexture.active;RenderTexture.active=rt;
                var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();a[h]=tex.GetPixels32().Count(t=>t.r>150&&t.b>150&&t.g<85);
                if(label=="north-seat"&&h==0)File.WriteAllBytes(Path.Combine(WestEditor.Root,"Reports/mask-"+Stage+".png"),tex.EncodeToPNG());
                cam.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);
            }
            Check(a[1]>100,"valid roof reference "+label);sight.Add(FormattableString.Invariant($"{label},{p.x},{p.y},{p.z},{a[0]},{a[1]}"));
        }
        foreach(var g in gallery)g.enabled=true;foreach(var pair in roof)pair.Key.sharedMaterials=pair.Value;UnityEngine.Object.Destroy(mask);
        File.WriteAllLines(Path.Combine(WestEditor.Root,"Reports/sight-"+Stage+".csv"),sight);
        PoseAt(0,-144,.06f);
        foreach(var target in new[]{new Vector2(0,-49),new(-48,-49),new(-48,-37),new(-48,-26),new(-48,-17.5f),new(-53,-17.5f),new(-43,-17.5f),new(-48,-17.5f),new(-48,-7),new(-48,8),new(-48,-22.5f)})foreach(var _ in Move(target.x,target.y))yield return null;
        Check(cc.transform.position.y>.14f&&cc.transform.position.y<.22f,"platform top and actor offset "+cc.transform.position.y);
        foreach(float z in new[]{-22.5f,-12.5f}){
            PoseAt(-48,z,.19f);motor.SetIntent(Vector2.left,0);for(int k=0;k<100;k++)motor.Tick(1f/60);
            var p=cc.transform.position;Check(study?p.x> -50f&&p.x< -49.5f:p.x< -51,"bench approach "+p.ToString("F3"));
        }
        foreach(float x in new[]{-50.5f,-45.5f})foreach(float z in new[]{-25f,-20f,-15f,-10f}){
            float dir=x< -48?-1:1;PoseAt(x-dir*1.4f,z,.19f);motor.SetIntent(Vector2.right*dir,0);for(int k=0;k<80;k++)motor.Tick(1f/60);
            Check((x-cc.transform.position.x)*dir>.25f&&(x-cc.transform.position.x)*dir<1,"column blocks "+cc.transform.position.ToString("F3"));
        }
        PoseAt(-48,-17.5f,.19f);foreach(var target in new[]{new Vector2(-48,-49),new(0,-49),new(0,-4),new(0,24.65f)})foreach(var _ in Move(target.x,target.y))yield return null;
        Check(cc.transform.position.y>3.5f,"reached main hall from gallery");
    }
}
