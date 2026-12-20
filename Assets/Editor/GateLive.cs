using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
[InitializeOnLoad]
public static class GateLive {
    static GateLive(){EditorApplication.update+=Update;}
    static int frames;static RenderTexture rt;static string Root=>Environment.GetEnvironmentVariable("GATE_ROOT");
    public static void Start(){EditorSceneManager.OpenScene("Assets/GateReview/Proposal.unity");SessionState.SetBool("gate-study-entry",true);EditorApplication.EnterPlaymode();}
    static void Update(){
        if(!Application.isPlaying||!SessionState.GetBool("gate-study-entry",false))return;
        try{
            var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;
            if(!rt){rt=new RenderTexture(896,504,24);rt.Create();app.view.targetTexture=rt;}
            var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(app.view,req);
            if(++frames<30)return;
            var p=app.actor.transform.position;var c=app.view;var uv=c.WorldToViewportPoint(new Vector3(0,25,34));var pipe=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            var active=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();
            var items=new List<string>{"ready="+app.Ready,"motor="+app.Motor.GetType().Name,"actor="+p.ToString("F3"),"camera="+c.transform.position.ToString("F3"),"far="+c.farClipPlane,"projected point upper hall="+uv.ToString("F3"),"active shadow range="+pipe.shadowDistance,"cascade split="+pipe.cascade2Split,"is local cloned pipeline="+(pipe!=active.settings),"drawCalls="+UnityStats.drawCalls+" SetPass="+UnityStats.setPassCalls};
            var prev=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(896,504,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,896,504),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Root,"Views/spawn-camera.png"),image.EncodeToPNG());RenderTexture.active=prev;
            File.WriteAllLines(Path.Combine(Root,"Reports/live-entry.txt"),items);
            bool ok=GameObject.Find("GateKit__Honey") && app.Ready&&Mathf.Abs(p.z+144)<.10f&&pipe.shadowDistance>180&&uv.z>0&&uv.z<c.farClipPlane;
            SessionState.SetBool("gate-study-entry",false);EditorApplication.Exit(ok?0:5);
        }catch(Exception ex){Debug.LogException(ex);SessionState.SetBool("gate-study-entry",false);EditorApplication.Exit(8);}
    }
}
