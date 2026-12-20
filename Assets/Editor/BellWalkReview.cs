using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class BellWalkReview {
    const string Lab="Assets/BellWalkLab/BellWalk.unity", Marker="GChu1 | bell pavilion study", Key="mp1.bell-bank";
    static string Root=>Environment.GetEnvironmentVariable("VT_BELL_WALK");
    static BellWalkReview(){EditorApplication.update+=Tick;}
    public static void Start(){
        Directory.CreateDirectory("Assets/BellWalkLab");AssetDatabase.Refresh();
        var scene=EditorSceneManager.OpenScene(WestConnectionEditor.Main);
        var other=EditorSceneManager.OpenScene(BellEditor.Main,OpenSceneMode.Additive);
        var pavilion=other.GetRootGameObjects().Single(o=>o.name==Marker);
        SceneManager.MoveGameObjectToScene(pavilion,scene);EditorSceneManager.CloseScene(other,true);
        if(!EditorSceneManager.SaveScene(scene,Lab,true))throw new IOException(Lab);
        scene=EditorSceneManager.OpenScene(Lab);
        foreach(var name in new[]{"Clay","Timber","Granite"})GameObject.Find("BELL__"+name).GetComponent<Renderer>().enabled=false;
        var old=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.name.StartsWith("contact BELL ")).ToArray();
        if(old.Length!=7)throw new Exception("proxy colliders");foreach(var col in old)col.enabled=false;
        EditorSceneManager.SaveScene(scene);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static IEnumerator job;static int frame;static double limit;
    static void Tick(){
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{
            if(job==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;job=Survey(app);limit=EditorApplication.timeSinceStartup+160;}
            if(EditorApplication.timeSinceStartup>limit)throw new Exception("timeout");if(job.MoveNext())return;SessionState.EraseBool(Key);EditorApplication.Exit(0);
        }catch(Exception ex){Debug.LogException(ex);SessionState.EraseBool(Key);EditorApplication.Exit(4);}
    }
    static int Capture(Camera cam,bool portrait,string path=null){
        int w=portrait?540:960,h=portrait?960:540;
        cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/29/(portrait?1:cam.aspect))*Mathf.Rad2Deg;
        var rt=RenderTexture.GetTemporary(w,h,24);cam.targetTexture=rt;var prev=RenderTexture.active;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
        RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        int count=0;if(path==null)count=tex.GetPixels32().Count(p=>p.r>150&&p.b>150&&p.g<85);else File.WriteAllBytes(Path.Combine(Root,"Views",path+".png"),tex.EncodeToPNG());
        cam.targetTexture=null;RenderTexture.active=prev;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(rt);return count;
    }
    static IEnumerator Survey(UXApp app){
        for(int i=0;i<20;i++)yield return null;
        var motor=app.Motor;var cc=app.actor;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
        foreach(var r in cc.GetComponentsInChildren<Renderer>())r.enabled=false;
        var cam=new GameObject("North bank eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
        var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
        var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cc.transform;
        var candidate=GameObject.Find(Marker).GetComponentsInChildren<MeshRenderer>();
        var block=new[]{"Clay","Timber","Granite"}.Select(k=>GameObject.Find("BELL__"+k).GetComponent<MeshRenderer>()).ToArray();
        if(candidate.Length!=14)throw new Exception("GChu1 renderer count "+candidate.Length);
        void Set(int mode){foreach(var r in candidate)r.enabled=mode==1;foreach(var r in block)r.enabled=mode==0;}
        var names=new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"};
        var roofs=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&names.Contains(r.name)).ToArray();
        if(names.Any(name=>!roofs.Any(r=>r.name==name)))throw new Exception("three roof surfaces");
        var mats=roofs.ToDictionary(r=>r,r=>r.sharedMaterials);var mask=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mask.color=Color.magenta;
        var records=new List<string>{"x,site_y,foot,format,v20,GChu1,without_pavilion"};
        var track=new List<string>{"target,x,site_y,foot"};
        cc.enabled=false;cc.transform.position=new Vector3(-77,.04f,-56);cc.enabled=true;Physics.SyncTransforms();motor.HardStop();
        IEnumerator Walk(float x,float siteY){
            for(int j=0;j<3200;j++){
                var p=cc.transform.position;var d=new Vector2(x-p.x,siteY-148-p.z);
                if(d.magnitude<.06f){motor.HardStop();track.Add(FormattableString.Invariant($"{x}/{siteY},{p.x:F4},{p.z+148:F4},{p.y:F4}"));yield break;}
                motor.SetIntent(d.normalized,0);motor.Tick(1f/60);if(j%12==0)yield return null;
            }throw new Exception("motor stopped "+cc.transform.position+" to "+x+"/"+siteY);
        }
        for(int i=0;i<11;i++){
            int x=-77+3*i;var step=Walk(x,92);while(step.MoveNext())yield return null;
            var p=cc.transform.position;cam.transform.position=new Vector3(x,1.65f,-56);cam.transform.LookAt(new Vector3(0,12,30));course.Inspect(cam.transform.position);
            for(int k=0;k<12;k++)yield return null;
            foreach(bool portrait in new[]{false,true}){
                string format=portrait?"P":"L";
                if(i==2||i==5||i==8){
                    for(int m=0;m<2;m++){Set(m);Capture(cam,portrait,$"{(m==0?"v20":"bell")}-{i}-{format}");}
                }
                foreach(var r in roofs)r.sharedMaterials=Enumerable.Repeat(mask,mats[r].Length).ToArray();
                var n=new int[3];for(int m=0;m<3;m++){Set(m);n[m]=Capture(cam,portrait);}
                foreach(var r in roofs)r.sharedMaterials=mats[r];
                if(n[2]<100||n[0]>n[2]+50||n[1]>n[2]+50)throw new Exception("roof mask "+string.Join("/",n));
                records.Add(FormattableString.Invariant($"{x},92,{p.y:F4},{format},{n[0]},{n[1]},{n[2]}"));
            }Set(1);
        }
        foreach(var dest in new[]{new Vector2(-59,92),new(-59,102),new(-59,105.45f),new(-57.4f,105.6f),new(-57.4f,110),new(-57.4f,113.4f),new(-60.85f,113.4f),new(-60.85f,106.3f),new(-59,105.45f),new(-59,102)}){
            var step=Walk(dest.x,dest.y);while(step.MoveNext())yield return null;
            if(dest.y==110){
                if(cc.transform.position.y<.45f)throw new Exception("bell floor");cam.transform.position=cc.transform.position+Vector3.up*1.615f;cam.transform.LookAt(new Vector3(-59,4.85f,-38));Capture(cam,false,"under-L");Capture(cam,true,"under-P");
            }
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/bank.csv"),records);File.WriteAllLines(Path.Combine(Root,"Reports/walk.csv"),track);
        File.WriteAllLines(Path.Combine(Root,"Reports/skins.txt"),roofs.Select(r=>r.name+" "+string.Join("|",r.sharedMaterials.Select(mat=>AssetDatabase.GetAssetPath(mat)))));
    }
}
