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
public static class EnsembleVisit {
    static EnsembleVisit(){EditorApplication.update+=Tick;}
    const string Key="ensemble-review-test";static string Stage=>SessionState.GetString(Key,"");static IEnumerator job;static int frame;static double end;
    static UXApp app;static CharacterController cc;static IAvatarMotor motor;static readonly List<string> report=new();
    public static void Control(){Start("mp1",Ensemble.Base);}public static void Study(){Start("study",Ensemble.Main);}
    static void Start(string s,string path){EditorSceneManager.OpenScene(path);SessionState.SetString(Key,s);EditorApplication.EnterPlaymode();}
    static void Tick(){
        if(!Application.isPlaying||Stage==""||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;cc=app.actor;motor=app.Motor;job=Run();end=EditorApplication.timeSinceStartup+140;}
            if(EditorApplication.timeSinceStartup>end)throw new Exception("Time limit");if(!job.MoveNext())Done(0);}
        catch(Exception ex){report.Add("FAIL "+ex);Done(4);}
    }
    static void Done(int code){File.WriteAllLines(Path.Combine(Ensemble.Root,"Reports/walk-"+Stage+".txt"),report);SessionState.EraseString(Key);EditorApplication.Exit(code);}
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
        var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Ensemble.Root,"Views/"+Stage+"_"+name+(vertical?"_port":"")+".png"),tex.EncodeToPNG());
        c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);
    }
    static Vector2 Lane(float sign,float t){
        return new Vector2(sign*(40*(1-t)*(1-t)*(1-t)+120*(1-t)*(1-t)*t+90*(1-t)*t*t+15*t*t*t),
            190*(1-t)*(1-t)*(1-t)+618*(1-t)*(1-t)*t+639*(1-t)*t*t+213*t*t*t-148);
    }

    static IEnumerator Run(){
        for(int i=0;i<18;i++)yield return null;
        bool study=Stage=="study";
        var swap=UnityEngine.Object.FindAnyObjectByType<BellComparison>();
        Check(study==(swap!=null),"trial source");
        Check(Vector2.Distance(new(cc.transform.position.x,cc.transform.position.z),new(0,-144))<.12f,"original gate spawn");
        if(study){
            var button=app.Hud.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name=="Bell comparison");
            PoseAt(-71,-56,.05f);yield return null;yield return null;
            Check(button.isActiveAndEnabled,"bell selector at bank");
            var screen=RectTransformUtility.WorldToScreenPoint(app.view,button.transform.position);
            Check(app.Hud.HitTest(screen),"button claims world touch");
            app.Router.Begin(211,screen);Check(app.Router.MoveId!=211,"selector excludes joystick");app.Router.End(211,screen);
            var here=cc.transform.position;button.onClick.Invoke();
            Check(!swap.Detailed&&swap.previousContacts.All(b=>b.enabled)&&swap.previousShell.All(r=>r.enabled)&&swap.water.sharedMaterial==swap.blockWater,"selector restores MP1, colliders and water");
            button.onClick.Invoke();Check(swap.Detailed&&swap.previousContacts.All(b=>!b.enabled)&&swap.water.sharedMaterial==swap.studyWater&&Vector3.Distance(cc.transform.position,here)<.001f,"GChu1 restored in place");
            app.OpenSettings();yield return null;yield return null;Check(!button.gameObject.activeSelf,"settings clears selector");app.CloseSettings();
            Check(!swap.ToggleAt(new(-59,.48f,-38))&&swap.Detailed,"cannot switch under pavilion");
            PoseAt(0,-144,.05f);yield return null;yield return null;Check(!button.gameObject.activeSelf,"no selector on axis");
        }
        app.enabled=false;QualitySettings.renderPipeline=app.proofPipeline;
        foreach(var m in cc.GetComponentsInChildren<Renderer>())m.enabled=false;
        var cam=new GameObject("Ensemble review at eye height").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
        var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
        var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
        Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
        foreach(var (name,p,t,portrait) in new (string,Vector3,Vector3,bool)[]{
            ("arrival",new(0,1.65f,-145),new(0,5,-122),true),
            ("axis",new(0,1.65f,-40),new(0,14.1f,30),true),
            ("water",new(-77.2f,1.65f,-80),new(-16,7,0),false),
            ("southwest",new(-71,1.65f,-56),new(0,12,30),true),
            ("under-gallery",new(-48,1.84f,-27),new(-48,2.15f,6),true),
            ("rear",new(20,1.65f,62),new(.5f,4.2f,80),true),
            ("return",new(9.5f,2.10f,76.8f),new(0,13,39),false)}){
            cam.transform.position=p;cam.transform.LookAt(t);courses.Inspect(p);
            for(int i=0;i<8;i++)yield return null;
            if(name=="water"){while(!pond.Bound)yield return null;pond.Evaluate(p);}
            Shot(cam,name,false);if(portrait)Shot(cam,name,true);
            if(study&&(name=="southwest"||name=="water")){swap.SetDetailed(false);yield return null;Shot(cam,name+"_block",false);if(portrait)Shot(cam,name+"_block",true);swap.SetDetailed(true);}
        }
        var roof=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"}.Contains(m.name)&&m.sharedMaterials.Any(v=>AssetDatabase.GetAssetPath(v)=="Assets/RoofCourses/Ceramic.mat")).ToDictionary(m=>m,m=>m.sharedMaterials);
        Check(roof.Count==3,"three S2 layers");
        var mask=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mask.color=Color.magenta;
        foreach(var k in roof)k.Key.sharedMaterials=Enumerable.Repeat(mask,k.Value.Length).ToArray();
        foreach(var (shot,p,t) in new (string,Vector3,Vector3)[]{
            ("southwest",new(-71,1.65f,-56),new(0,12,30)),("water",new(-77.2f,1.65f,-80),new(0,12,30)),("axis",new(0,1.65f,-40),new(0,14.1f,30))}){
            cam.transform.position=p;cam.transform.LookAt(t);courses.Inspect(p);yield return null;
            Shot(cam,"mask-"+shot,false);
            if(study){swap.SetDetailed(false);yield return null;Shot(cam,"mask-"+shot+"-block",false);}
            var previous=study?swap.previousShell:new[]{"Clay","Timber","Granite"}.Select(k=>(Renderer)GameObject.Find("BELL__"+k).GetComponent<MeshRenderer>()).ToArray();
            foreach(var m in previous)m.enabled=false;yield return null;Shot(cam,"mask-"+shot+"-open",false);
            if(study)swap.SetDetailed(true);else foreach(var m in previous)m.enabled=true;
        }
        foreach(var k in roof)k.Key.sharedMaterials=k.Value;UnityEngine.Object.Destroy(mask);
        if(!study)yield break;
        foreach(var target in new[]{new Vector2(0,-120),new(0,-49),new(-59,-49),new(-59,-45),new(-59,-43.64f),new(-59,-43.16f),new(-59,-42.60f),new(-57.4f,-42.4f),new(-57.4f,-38),new(-57.4f,-34.6f),new(-60.85f,-34.6f),new(-60.85f,-41.7f),new(-59,-42.6f),new(-59,-46),new(-59,-49),new(-48,-49),new(-48,-27),new(-48,-17.5f),new(-48,-7),new(-40,-6),new(-40,42)})foreach(var _ in Move(target.x,target.y))yield return null;
        for(int i=1;i<=16;i++){var p=Lane(-1,i/16f);foreach(var _ in Move(p.x,p.y))yield return null;}
        foreach(var target in new[]{new Vector2(0,65),new(0,73.8f),new(0,75.25f),new(0,75.75f),new(0,77.4f)})foreach(var _ in Move(target.x,target.y))yield return null;
        Check(cc.transform.position.y>.44f,"ancestor porch");motor.SetIntent(Vector2.up,0);for(int j=0;j<120;j++)motor.Tick(1f/60);Check(cc.transform.position.z<78.98f,"closed door");motor.HardStop();
        foreach(var target in new[]{new Vector2(0,77),new(0,73),new(14.3f,73),new(14.3f,70),new(15,65)})foreach(var _ in Move(target.x,target.y))yield return null;
        for(int i=1;i<=16;i++){var p=Lane(1,1-i/16f);foreach(var _ in Move(p.x,p.y))yield return null;}
        foreach(var target in new[]{new Vector2(40,-6),new(0,-6),new(0,24.6f)})foreach(var _ in Move(target.x,target.y))yield return null;
        Check(cc.transform.position.y>3.5f,"main hall threshold after full circuit");
    }
}
