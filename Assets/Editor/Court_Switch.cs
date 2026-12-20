using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
public static partial class StoneEditor {
    // Isolate the single material swap with fixed exposure, position and LOD.
    public static void Switch(){
        EditorSceneManager.OpenScene(Main);var stream=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();var recipe=Resources.Load<StonePalette>("StoneCourtDetail");
        var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();QualitySettings.renderPipeline=app.proofPipeline;
        var c=new GameObject("Stone switch observer").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.aspect=16f/9;c.fieldOfView=2*Mathf.Atan(18f/29/c.aspect)*Mathf.Rad2Deg;
        var log=new List<string>{"station,gap_m,high_vs_low_mean_abs_rgb,max_channel_delta,percent_pixels_any_channel_over_4"};
        foreach(var (tag,p,t) in new (string,Vector3,Vector3)[]{("approach",new(0,1.65f,-34),new(0,6.8f,20)),("flank",new(45,1.65f,36),new(27,4.2f,38)),("retreat",new(-58.5f,1.65f,31),new(-23,7,33))}){
            c.transform.position=p;c.transform.LookAt(t);ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,p.z);UnityEngine.Object.FindAnyObjectByType<CourseVisibility>().Inspect(p);
            Color32[] previous=null;
            foreach(bool high in new[]{false,true}){
                foreach(var s in stream.surfaces)s.target.sharedMaterials=high?s.highIndices.Select(i=>recipe.finishes[i]).ToArray():s.low;
                var rt=new RenderTexture(960,540,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
                var old=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(960,540,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,960,540),0,0);im.Apply();var pix=im.GetPixels32();
                if(tag=="approach")File.WriteAllBytes(Path.Combine(Root,"Views/switch_"+(high?"high":"low")+".png"),im.EncodeToPNG());
                if(previous!=null){long sum=0;int above=0,max=0;for(int i=0;i<pix.Length;i++){var a=pix[i];var b=previous[i];int r=Math.Abs(a.r-b.r),g=Math.Abs(a.g-b.g),v=Math.Abs(a.b-b.b);sum+=r+g+v;int m=Math.Max(r,Math.Max(g,v));max=Math.Max(max,m);if(m>4)above++;}log.Add(FormattableString.Invariant($"{tag},{stream.Distance(p):F3},{sum/(3.0*pix.Length):F4},{max},{above*100.0/pix.Length:F3}"));}
                previous=pix;RenderTexture.active=old;c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);
            }
        }File.WriteAllLines(Path.Combine(Root,"Reports/switch.csv"),log);
    }
}
