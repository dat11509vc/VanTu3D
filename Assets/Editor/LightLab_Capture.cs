using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
public static partial class HallLight {
    public const string Base="Assets/CourtPaving/CeremonialWalk.unity",Dir="Assets/HallLightLab/",Main=Dir+"LightLab.unity";
    public static string Root=>Environment.GetEnvironmentVariable("VT_HALL_LIGHT");
    public static void Capture(){
        EditorSceneManager.OpenScene(Base);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        QualitySettings.renderPipeline=app.proofPipeline;foreach(var m in app.actor.GetComponentsInChildren<Renderer>())m.enabled=false;
        var camera=new GameObject("Interior radiance survey").AddComponent<Camera>();camera.CopyFrom(app.view);camera.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;camera.enabled=false;
        camera.allowHDR=true;camera.fieldOfView=90;camera.aspect=1;camera.nearClipPlane=.035f;camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var rt=new RenderTexture(64,64,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);rt.Create();
        var tex=new Texture2D(64,64,TextureFormat.RGBAHalf,false,true);
        var rows=new List<string>{"id,x,y,site_y,face,rx,ry,rz,ux,uy,uz,fx,fy,fz"};
        var dirs=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
        var positions=new List<Vector3>();foreach(float site in new[]{178f,182f,186f,190f,194f})foreach(float y in new[]{4.7f,6f,7.3f})foreach(float x in new[]{-3f,0,3f})positions.Add(new(x,y,site-148));
        positions.Add(new(0,6,22));positions.Add(new(0,6,-40));positions.Add(new(1.25f,5.65f,37));
        using(var output=File.Create(Path.Combine(Root,"Models/incident.half"))){
            int id=0;foreach(var p in positions){
                camera.transform.position=p;ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,p.z);
                UnityEngine.Object.FindAnyObjectByType<CourseVisibility>().Inspect(p);
                for(int i=0;i<dirs.Length;i++){
                    var d=dirs[i];camera.transform.rotation=Quaternion.LookRotation(d,Math.Abs(d.y)>.9f?Vector3.forward:Vector3.up);
                    var h=camera.transform.right;var v=camera.transform.up;
                    rows.Add(FormattableString.Invariant($"{id},{p.x},{p.y},{p.z+148},{i},{h.x},{h.y},{h.z},{v.x},{v.y},{v.z},{d.x},{d.y},{d.z}"));
                    camera.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(camera,req);RenderPipeline.SubmitRenderRequest(camera,req);
                    var prev=RenderTexture.active;RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,64,64),0,0);tex.Apply();RenderTexture.active=prev;var bytes=tex.GetRawTextureData();output.Write(bytes,0,bytes.Length);
                } id++;
            }
        }
        camera.targetTexture=null;rt.Release();File.WriteAllLines(Path.Combine(Root,"Reports/probes.csv"),rows);
    }
}
