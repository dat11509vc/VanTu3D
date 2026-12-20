using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static partial class HallLightVisit {
    static IEnumerator Film(){
        for(int i=0;i<15;i++)yield return null;
        var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;Check(((UniversalRenderPipelineAsset)live).supportsAdditionalLightShadows,"live player shadow pipeline");app.OverrideViewport(704,396,new Rect(0,0,704,396));
        var actor=app.actor;actor.enabled=false;actor.transform.position=new(0,3.22f,13.72f);actor.enabled=true;Physics.SyncTransforms();app.Motor.HardStop();
        app.Follow.Yaw=0;app.Follow.Pitch=13;
        for(int j=0;j<150;j++){app.Motor.Tick(1f/60);app.Follow.Tick(1f/60,false,false,app.Motor.Velocity);}
        var c=new GameObject("Default follow film").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;
        var sh=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();sh.eye=c;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;
        var tmp=Path.GetFullPath(Path.Combine(HallLight.Root,"../../../../.utmp/ThresholdFilm"));Directory.CreateDirectory(tmp);
        var rt=new RenderTexture(704,396,24);rt.Create();var im=new Texture2D(704,396,TextureFormat.RGB24,false);c.targetTexture=rt;
        var rows=new List<string>{"frame,x,height,site_y,eye_x,eye_height,eye_site_y"};
        for(int i=0;i<96;i++){
            for(int k=0;k<5;k++){
                var dz=23.5f-actor.transform.position.z;app.Motor.SetIntent(dz>.04f?Vector2.up*Mathf.Min(.32f,dz*1.8f):Vector2.zero,0);app.Motor.Tick(1f/60);app.Follow.Tick(1f/60,false,false,app.Motor.Velocity);
            }
            var pos=actor.transform.position;var eye=app.view.transform.position;c.transform.SetPositionAndRotation(eye,app.view.transform.rotation);c.fieldOfView=app.view.fieldOfView;c.aspect=704f/396;
            courses.Inspect(eye);yield return null;
            foreach(int mode in new[]{0,2}){
                lab.Select(mode);var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,request);RenderPipeline.SubmitRenderRequest(c,request);
                var last=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,704,396),0,0);im.Apply();RenderTexture.active=last;
                File.WriteAllBytes(Path.Combine(tmp,$"{mode}-{i:000}.jpg"),im.EncodeToJPG(94));
            }rows.Add(FormattableString.Invariant($"{i},{pos.x:F3},{pos.y:F3},{pos.z+148:F3},{eye.x:F3},{eye.y:F3},{eye.z+148:F3}"));
        }
        File.WriteAllLines(Path.Combine(HallLight.Root,"Reports/motion.csv"),rows);Check(actor.transform.position.z>23.34f,"reached exterior threshold at "+actor.transform.position.ToString("F3"));c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(rt);
    }
}

