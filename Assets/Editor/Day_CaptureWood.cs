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
public static partial class SkyEditor {
    public static void CaptureWood(){
        EditorSceneManager.OpenScene(Main);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        string dir=Path.Combine(Root,"Models/WoodRadiance");Directory.CreateDirectory(dir);
        foreach(var m in app.actor.GetComponentsInChildren<Renderer>())m.enabled=false;
        var c=new GameObject("Incident radiance capture").AddComponent<Camera>();c.CopyFrom(app.view);Attach(c,app.view);c.enabled=false;c.allowHDR=true;c.fieldOfView=90;c.aspect=1;c.nearClipPlane=.035f;c.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var rows=new List<string>{"probe,face,x,y,z,rx,ry,rz,ux,uy,uz,fx,fy,fz"};
        foreach(var (name,p) in new (string,Vector3)[]{("front",new(0,6.8f,18.85f)),("portal",new(0,6.4f,23.2f)),("west",new(-25.8f,6.8f,37.3f)),("east",new(25.8f,6.8f,37.3f)),("rear",new(0,6.8f,51.3f))}){
            c.transform.position=p;ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,p.z);
            UnityEngine.Object.FindAnyObjectByType<CourseVisibility>().Inspect(p);int face=0;
            foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
                c.transform.rotation=Quaternion.LookRotation(d,Mathf.Abs(d.y)>.9f?Vector3.forward:Vector3.up);
                var w=c.transform.right;var u=c.transform.up;var z=c.transform.forward;rows.Add(FormattableString.Invariant($"{name},{face},{p.x},{p.y},{p.z},{w.x},{w.y},{w.z},{u.x},{u.y},{u.z},{z.x},{z.y},{z.z}"));
                var rt=new RenderTexture(128,128,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
                var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(128,128,TextureFormat.RGBAHalf,false,true);tex.ReadPixels(new Rect(0,0,128,128),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(dir,name+"-"+face+".half"),tex.GetRawTextureData());face++;RenderTexture.active=prev;c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
            }
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/WoodProbes.csv"),rows);
    }
}
