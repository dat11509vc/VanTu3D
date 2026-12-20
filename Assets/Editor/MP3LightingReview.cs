using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    public static void BetaLightingReview() => Review("lighting");

    static IEnumerator ReviewBetaLighting(UXApp app, string profile)
    {
        app.ReloadSettingsFrom(profile+".settings");
        var pipeline = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
        var camera = app.view;
        var cameraData = camera.GetUniversalAdditionalCameraData();
        app.enabled = false;
        QualitySettings.renderPipeline = pipeline;
        camera.enabled = false;

        var mode = RenderSettings.ambientMode;
        var probe = RenderSettings.ambientProbe;
        var samples = new Color[5];
        probe.Evaluate(new[] { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.right }, samples);
        var lines = new List<string>
        {
            $"Device={SystemInfo.graphicsDeviceType}; quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}; pipeline={pipeline.name}; linear={QualitySettings.activeColorSpace}",
            $"Post={cameraData.renderPostProcessing}; camera HDR={camera.allowHDR}; pipeline HDR={pipeline.supportsHDR}; renderScale={pipeline.renderScale}",
            $"Ambient={mode}; lighting intensity={RenderSettings.ambientIntensity}; lightmaps={LightmapSettings.lightmaps.Length}; sun={RenderSettings.sun.intensity}",
            "SH (up/down/forward/back/right): "+string.Join(" ",samples.Select(c=>c.ToString("F5")))
        };
        foreach(var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>().Where(r=>
            r.sharedMaterials.Any(m=>m && (m.name.StartsWith("Alpha daylight ") || m.shader.name=="VanTu/Interior/Architectural finish"))))
            lines.Add($"{renderer.name}\t{renderer.bounds}\t{string.Join(", ",renderer.sharedMaterials.Select(m=>m.name+" / "+m.shader.name))}");

        foreach(bool portrait in new[]{false,true})
        {
            int width=portrait?540:960,height=portrait?960:540;
            camera.aspect=(float)width/height;
            app.OverrideViewport(width,height,new Rect(0,0,width,height));
            foreach(var pose in new[]
            {
                (name:"hall", position:new Vector3(-.023f,3.641f,33.181f)),
                (name:"door", position:new Vector3(0,3.665f,24.6f)),
                (name:"court", position:new Vector3(0,.025f,-20f))
            })
            {
                Place(app,pose.position);
                app.Follow.Yaw=0;
                app.Follow.Pitch=13;
                for(int i=0;i<35;i++)
                {
                    app.Follow.Tick(.04f,portrait,false,Vector3.zero);
                    yield return null;
                }
                var name=pose.name+(portrait?"-portrait":"-landscape");
                lines.Add($"{name}: camera {camera.transform.position:F4}, rotation {camera.transform.rotation.eulerAngles:F3}, FOV {camera.fieldOfView:F2}");
                Picture(camera,"baseline-"+name,width,height);
                if(pose.name!="hall")continue;
                RenderSettings.ambientMode=AmbientMode.Custom;
                RenderSettings.ambientProbe=new SphericalHarmonicsL2();
                yield return null;
                Picture(camera,"zero-sh-"+name,width,height);
                RenderSettings.ambientMode=mode;
                RenderSettings.ambientProbe=probe;
            }
        }
        File.WriteAllLines(Evidence+"mp3-lighting-diagnostic.txt",lines);
    }
}
