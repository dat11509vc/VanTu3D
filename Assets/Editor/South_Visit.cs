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
using UnityEngine.UI;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class SouthVisit {
    const string Key="vantu-south-review";static IEnumerator job;static int frame;static double until;
    static UXApp app;static CharacterController cc;static IAvatarMotor motor;static EntranceComparison swap;
    static List<string> report=new();static List<string> passages=new();static List<string> trail=new();
    static SouthVisit(){EditorApplication.update+=Tick;}
    public static void Run(){EditorSceneManager.OpenScene(SouthEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
    static void End(int code){File.WriteAllLines(Path.Combine(SouthEditor.Root,"Reports/walk.txt"),report);File.WriteAllLines(Path.Combine(SouthEditor.Root,"Reports/passages.csv"),passages);File.WriteAllLines(Path.Combine(SouthEditor.Root,"Reports/trail.csv"),trail);SessionState.EraseBool(Key);EditorApplication.Exit(code);}
    static void Tick(){if(!Application.isPlaying||!SessionState.GetBool(Key,false)||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;swap=UnityEngine.Object.FindAnyObjectByType<EntranceComparison>();cc=app.actor;motor=app.Motor;job=Go();until=EditorApplication.timeSinceStartup+240;}
            if(EditorApplication.timeSinceStartup>until)throw new Exception("timeout");if(!job.MoveNext())End(0);}catch(Exception e){report.Add("FAIL "+e);End(5);}}
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);report.Add("OK "+text);}
    static void Pose(float x,float y){cc.enabled=false;cc.transform.position=new(x,.065f,y-148);cc.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int j=0;j<25;j++)motor.Tick(1f/60);}
    static IEnumerable<int> Walk(float x,float y){
        for(int i=0;i<4300;i++){var pos=cc.transform.position;var d=new Vector2(x-pos.x,y-148-pos.z);if(d.magnitude<.13f){motor.HardStop();trail.Add(FormattableString.Invariant($"{x},{y},{pos.x:F3},{pos.z+148:F3},{pos.y:F3}"));yield break;}
            motor.SetIntent(d.normalized,0);motor.Tick(1f/60);if(i%36==0)yield return 0;}
        throw new Exception("stopped "+cc.transform.position+" towards "+x+","+y);}
    static void Shoot(Camera c,string name,bool port,int w=960){
        int h=w*9/16;if(port){int a=h;h=w;w=a;}c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/25f/(port?1:c.aspect))*Mathf.Rad2Deg;
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);var before=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(SouthEditor.Root,"Views",name+(port?"-P":"")+".png"),tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=before;rt.Release();UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(rt);}
    static IEnumerator Go(){
        Check(!ShaderUtil.ShaderHasError(Shader.Find("VanTu/Study/Court wall lime")),"plaster shader compiled");
        for(int j=0;j<15;j++)yield return null;
        Check(swap.mode==1&&Math.Abs(cc.transform.position.z+144)<.1f,"default B at original gate spawn");
        var button=app.Hud.Root.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Entrance comparison");
        Check(button.isActiveAndEnabled&&app.Hud.HitTest(RectTransformUtility.WorldToScreenPoint(app.view,button.transform.TransformPoint(button.GetComponent<RectTransform>().rect.center))),"selector claims touch");
        for(int i=0;i<3;i++){button.onClick.Invoke();Check(swap.mode==(2+i)%3,"cycle "+swap.mode);}
        Pose(0,20);yield return null;yield return null;Check(!button.isActiveAndEnabled&&!swap.Next(cc.transform.position),"no switching within threshold");
        Pose(0,4);app.OpenSettings();yield return null;yield return null;Check(!button.isActiveAndEnabled,"settings hides selector");app.CloseSettings();
        var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;foreach(var mr in cc.GetComponentsInChildren<Renderer>())mr.enabled=false;
        var c=new GameObject("South court eye").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;
        var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=c.transform;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;
        var roof=GameObject.Find("R35 exterior").transform;var shells=new[]{"Low","Mid","Top"}.Select(n=>roof.Find("Roof"+n+"__Tile").GetComponent<MeshRenderer>()).ToArray();
        var saved=shells.Select(m=>m.sharedMaterials).ToArray();var marker=new Material(Shader.Find("Universal Render Pipeline/Unlit"));marker.color=Color.magenta;
        foreach(var (name,ex,ey,tx,ty,tz,port) in new (string,float,float,float,float,float,bool)[]{
            ("front",0,3,0,20,3.55f,true),("west",-31,6,-15,21,2.4f,true),("edge",-48,7,-22,20,1.9f,false),("side",30,11.5f,29,39,1.65f,true),
            ("clay",-16.6f,17.2f,-16.6f,20,1.13f,false),("back",13,36,0,20,3.1f,false),("glimpse",-16.6f,18.65f,0,178,13.1f,true),("near-solid",20.6f,18.65f,0,178,13.1f,false),("after",0,29,0,173,13,true)}){
            c.transform.position=new(ex,1.65f,ey-148);c.transform.LookAt(new Vector3(tx,tz,ty-148));vis.Inspect(c.transform.position);for(int j=0;j<5;j++)yield return null;
            for(int s=0;s<3;s++){swap.Select(s);yield return null;Shoot(c,name+"-"+"ABC"[s],false);if(port)Shoot(c,name+"-"+"ABC"[s],true);}
        }
        swap.Select(1);c.transform.position=new(-16.6f,1.65f,17.2f-148);c.transform.LookAt(new Vector3(-16.6f,1.13f,20-148));vis.Inspect(c.transform.position);yield return null;
        var lime=swap.wings.GetComponentsInChildren<MeshRenderer>().Where(o=>o.name.EndsWith("__Lime")).ToArray();var finish=lime[0].sharedMaterial;foreach(var m in lime)m.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/AncestorStudy/Limewash.mat");Shoot(c,"close-standard",false);foreach(var m in lime)m.sharedMaterial=finish;Shoot(c,"close-filter",false);var sun=RenderSettings.sun;var prev=sun.shadows;sun.shadows=LightShadows.None;yield return null;Shoot(c,"close-unshadowed",false);sun.shadows=prev;yield return null;
        foreach(var (name,x,y) in new (string,float,float)[]{("axis",0,4),("inner-west",-18,7),("inner-east",18,7),("side",-30,12),("at-opening",30,18.65f),("at-lattice",-16.6f,18.65f),("at-solid",20.6f,18.65f),("inside",0,32)}){
            c.transform.position=new(x,1.65f,y-148);c.transform.LookAt(new Vector3(0,13.1f,30));vis.Inspect(c.transform.position);
            Check(vis.patches.All(m=>!m.enabled),"S2 far pass "+name);
            foreach(var m in shells){var mats=m.sharedMaterials;mats[0]=marker;m.sharedMaterials=mats;}
            for(int s=0;s<3;s++){swap.Select(s);yield return null;Shoot(c,"mask-"+name+"-"+"ABC"[s],false);}
            for(int i=0;i<3;i++)shells[i].sharedMaterials=saved[i];
        }
        swap.Select(1);var lod=swap.wings.GetComponentsInChildren<LODGroup>().Single(o=>o.name.Contains("West"));var lodRows=new List<string>{"station,x,site_y,distance"};
        foreach(var (shot,x,y) in new[]{("close",-16.6f,17.2f),("cross",0f,4f),("far",64f,7f),("return",-24f,122f)}){
            c.transform.position=new(x,1.65f,y-148);c.transform.LookAt(new Vector3(-16.6f,1.45f,-128));vis.Inspect(c.transform.position);
            foreach(int level in new[]{-1,0,1}){lod.ForceLOD(level);yield return null;Shoot(c,"lod-"+shot+"-"+(level<0?"auto":level==0?"high":"far"),false);}
            lodRows.Add(FormattableString.Invariant($"{shot},{x},{y},{Vector3.Distance(c.transform.position,lod.transform.TransformPoint(lod.localReferencePoint)):F2}"));lod.ForceLOD(-1);
        }
        File.WriteAllLines(Path.Combine(SouthEditor.Root,"Reports/lod-positions.csv"),lodRows);
        passages.Add("mode,x,start_y,dir,expected_pass,end_site_y,foot_height");
        for(int state=0;state<3;state++){
            swap.Select(state);
            foreach(float x in new[]{0f,-7.2f,7.2f,-4.4f,4.4f,-16.6f,16.6f,-30,30,-36,36,47})foreach(int sign in new[]{-1,1}){
                float from=sign>0?14:26;Pose(x,from);motor.SetIntent(new Vector2(0,sign),0);
                for(int i=0;i<260;i++){motor.Tick(1f/60);if((cc.transform.position.z+148-20)*sign>6)break;}
                var pos=cc.transform.position;bool pass=(pos.z+148-20)*sign>5.8f;
                bool pier=Math.Abs(Math.Abs(x)-4.4f)<.01f;bool wall=Math.Abs(Math.Abs(x)-16.6f)<.01f||Math.Abs(Math.Abs(x)-36)<.01f;bool wanted=!pier&&(state==0||!wall);
                passages.Add(FormattableString.Invariant($"{"ABC"[state]},{x},{from},{sign},{wanted},{pos.z+148:F3},{pos.y:F3}"));
                if(pass!=wanted)throw new Exception("unexpected contact state="+state+" x="+x+" sign="+sign+" actual="+pos);motor.HardStop();
            }
        }
        Check(passages.Count==73,"72 directional passage tests");
        // Start once. The following entire loop uses the real motor with no intermediate placement.
        swap.Select(1);Pose(0,4);trail.Add("target_x,target_site_y,x,site_y,foot_height");
        foreach(var target in new[]{new Vector2(0,11.5f),new(30,11.5f),new(30,40),new(0,40),new(0,143),new(0,172.6f),new(0,140),new(0,40),new(-30,40),new(-30,11.5f),new(0,11.5f),new(0,30)})foreach(var _ in Walk(target.x,target.y))yield return null;
        Check(Math.Abs(cc.transform.position.z+118)<.2f,"completed east branch to hall threshold, west return and central gate");
    }
}



