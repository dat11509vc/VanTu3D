using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
public static partial class HorizonEditor {
    public static string Root=>Environment.GetEnvironmentVariable("VT_POND_HORIZON"); public static void Capture(){foreach(var site in new[]{"v46","A","B"})Radiance(site);} static void Radiance(string site){
        EditorSceneManager.OpenScene(TowerEditor.Main);TowerEditor.SetSite(GameObject.Find(TowerEditor.Module).transform.GetChild(0).gameObject,site);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        foreach(string k in new[]{"Pond__Water","Pond__Granite"})GameObject.Find(k).GetComponent<MeshRenderer>().enabled=false;
        foreach(var m in GameObject.Find("MP1 | lotus pond").GetComponentsInChildren<MeshRenderer>())m.enabled=false;string dir=Path.Combine(Root,"Modules",site+"-radiance");Directory.CreateDirectory(dir);
        foreach(var m in app.actor.GetComponentsInChildren<Renderer>())m.enabled=false;
        var c=new GameObject("Incident radiance capture").AddComponent<Camera>();c.CopyFrom(app.view);var sky=app.view.GetComponent<Skybox>();if(sky)c.gameObject.AddComponent<Skybox>().material=sky.material;c.enabled=false;c.allowHDR=true;c.fieldOfView=90;c.aspect=1;c.nearClipPlane=.035f;c.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var rows=new List<string>{"probe,face,x,y,z,rx,ry,rz,ux,uy,uz,fx,fy,fz"};
        foreach(var (name,p) in new (string,Vector3)[]{("center",new(-60,.065f,-79)),("east",new(-48,.065f,-79)),("west",new(-72,.065f,-79)),("south",new(-60,.065f,-95)),("north",new(-60,.065f,-63))}){
            if(name=="bellmetal"){foreach(var k in new[]{"BellSkin__Cast","BellSkin__Bands","BellCraft__Brass"})GameObject.Find(k).GetComponent<MeshRenderer>().enabled=false;}
            c.transform.position=p;ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,p.z);
            UnityEngine.Object.FindAnyObjectByType<CourseVisibility>().Inspect(p);int face=0;
            foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
                c.transform.rotation=Quaternion.LookRotation(d,Mathf.Abs(d.y)>.9f?Vector3.forward:Vector3.up);
                var w=c.transform.right;var u=c.transform.up;var z=c.transform.forward;rows.Add(FormattableString.Invariant($"{name},{face},{p.x},{p.y},{p.z},{w.x},{w.y},{w.z},{u.x},{u.y},{u.z},{z.x},{z.y},{z.z}"));
                var rt=new RenderTexture(192,192,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
                var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(192,192,TextureFormat.RGBAHalf,false,true);tex.ReadPixels(new Rect(0,0,192,192),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(dir,name+"-"+face+".half"),tex.GetRawTextureData());face++;RenderTexture.active=prev;c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
            }
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/"+site+"-probes.csv"),rows);
    }
}

