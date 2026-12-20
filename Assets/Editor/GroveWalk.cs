using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static class GroveWalk {
    static GroveWalk(){EditorApplication.update+=Update;}
    static string Root=>Environment.GetEnvironmentVariable("GROVE_ROOT");
    static UXApp app;static IAvatarMotor motor;static CharacterController cc;static EastHallStream stream;static IEnumerator job;static double deadline;static int frame;
    static readonly List<string> log=new();
    public static void Start(){EditorSceneManager.OpenScene(GroveEditor.Main);SessionState.SetBool("grove-walk",true);EditorApplication.EnterPlaymode();}
    static void Update(){
        if(!SessionState.GetBool("grove-walk",false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(job==null){app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;cc=app.actor;motor=app.Motor;stream=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();job=Run();deadline=EditorApplication.timeSinceStartup+100;}
        if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout at "+cc.transform.position);if(!job.MoveNext())End(0);}
        catch(Exception ex){log.Add(ex.ToString());End(9);}
    }
    static void End(int result){File.WriteAllLines(Path.Combine(Root,"Reports/live.txt"),log);SessionState.SetBool("grove-walk",false);EditorApplication.Exit(result);}
    static void Check(bool ok,string label){log.Add((ok?"OK ":"FAIL ")+label);if(!ok)throw new Exception(label);}
    static IEnumerable<int> Move(float x,float z){
        float low=99;
        for(int i=0;i<3900;i++){var p=cc.transform.position;var d=new Vector2(x-p.x,z-p.z);if(d.magnitude<.13f){motor.HardStop();Check(low>-.1f,"walk "+p.ToString("F3"));yield break;}motor.SetIntent(d.normalized,0);motor.Tick(1f/60);low=Mathf.Min(low,cc.transform.position.y);if(i%10==0)yield return 0;}
        throw new Exception("Walk stopped "+cc.transform.position+" target "+x+","+z);
    }
    static void Shot(Camera c,string name){
        var old=c.targetTexture;var rt=new RenderTexture(896,504,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
        var prev=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(896,504,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,896,504),0,0);im.Apply();File.WriteAllBytes(Path.Combine(Root,"Views/"+name+".png"),im.EncodeToPNG());RenderTexture.active=prev;c.targetTexture=old;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(im);
    }
    static IEnumerator Run(){
        for(int i=0;i<15;i++)yield return null;
        Check(Mathf.Abs(cc.transform.position.z+144)<.15f&&!stream.Bound,"original playable spawn, east detail unloaded");Shot(app.view,"spawn");
        var groups=GameObject.Find("MP1 | processional grove").GetComponentsInChildren<LODGroup>();
        Check(groups.Length==11&&groups.All(g=>g.GetLODs().Length==2),"eleven independently culled two-level trees");app.enabled=false;
        foreach(var p in new[]{new Vector2(0,-114),new Vector2(32,-114),new Vector2(32,-104)})foreach(var _ in Move(p.x,p.y))yield return null;
        motor.SetIntent(Vector2.up,0);for(int i=0;i<240;i++)motor.Tick(1f/60);motor.HardStop();
        Check(cc.transform.position.z< -102.2f&&cc.transform.position.z> -102.9f,"first east trunk blocks at "+cc.transform.position);
        foreach(var p in new[]{new Vector2(34,-104),new Vector2(34,-98),new Vector2(34,-60),new Vector2(32,-61),new Vector2(32.7f,-60.6f),new Vector2(32.7f,-59.4f),new Vector2(34,-58),new Vector2(34,-49),new Vector2(55,-49),new Vector2(55,-31.1f)})foreach(var _ in Move(p.x,p.y))yield return null;
        while(!stream.Bound)yield return null;Check(cc.transform.position.y>.85f,"east porch and streamed detail");
        foreach(var p in new[]{new Vector2(55,-49),new Vector2(-5,-49)})foreach(var _ in Move(p.x,p.y))yield return null;
        while(stream.Bound||SceneManager.GetSceneByName(EastHallStream.DetailScene).isLoaded)yield return null;Check(stream.releases>0,"detail unloaded on return");
        var c=new GameObject("Grove LOD witness").AddComponent<Camera>();c.CopyFrom(app.view);c.transform.position=new Vector3(23,1.65f,-146);c.transform.LookAt(new Vector3(32,4,-102));c.aspect=896f/504;c.fieldOfView=37;
        foreach(int l in new[]{0,1}){foreach(var group in groups)group.ForceLOD(l);yield return null;Shot(c,"force-lod"+l);}foreach(var group in groups)group.ForceLOD(-1);
    }
}
