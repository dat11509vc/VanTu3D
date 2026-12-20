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
    const int W=960,H=540;
    static Color32[] Grab(Camera c,string output=null){
        var rt=new RenderTexture(W,H,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
        RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);var prev=RenderTexture.active;RenderTexture.active=rt;
        var im=new Texture2D(W,H,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,W,H),0,0);im.Apply();var pixels=im.GetPixels32();if(output!=null)File.WriteAllBytes(Path.Combine(Root,output+".png"),im.EncodeToPNG());
        c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);return pixels;
    }
    static Camera Observer(UXApp app){
        var c=new GameObject("Daylight evidence observer").AddComponent<Camera>();c.CopyFrom(app.view);Attach(c,app.view);c.enabled=false;c.aspect=W/(float)H;c.fieldOfView=2*Mathf.Atan(18f/29/c.aspect)*Mathf.Rad2Deg;
        QualitySettings.renderPipeline=app.proofPipeline;return c;
    }
    static Vector2 Centre(Color32[] px,Func<Color32,bool> match){
        long u=0,v=0,n=0;for(int i=0;i<px.Length;i++){if(!match(px[i]))continue;u+=i%W;v+=i/W;n++;}if(n==0)throw new Exception("No landmark");
        return new Vector2(.5f+(float)u/n,.5f+(float)v/n);
    }
    static Vector2 Project(Camera c,Vector3 point){var p=c.WorldToViewportPoint(point);return new Vector2(p.x*W,p.y*H);}
    public static void Measure(){
        var silhouette=new List<string>{"scene,view,pixels,unchanged_mask"};var baseline=new Dictionary<string,bool[]>();
        foreach(bool day in new[]{false,true}){
            EditorSceneManager.OpenScene(day?Main:Base);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var c=Observer(app);
            var roofs=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"}.Contains(m.name)&&m.sharedMaterials.Any(s=>s&&AssetDatabase.GetAssetPath(s)=="Assets/RoofCourses/Ceramic.mat")).ToArray();
            if(roofs.Length!=3)throw new Exception("S2 skins");var pink=new Material(Shader.Find("Universal Render Pipeline/Unlit"));pink.color=Color.magenta;
            foreach(var roof in roofs)roof.sharedMaterials=Enumerable.Repeat(pink,roof.sharedMaterials.Length).ToArray();
            foreach(var (station,p,t) in new (string,Vector3,Vector3)[]{("front",new(0,1.65f,-40),new(0,14.1f,30)),("arrival",new(0,1.65f,-110),new(0,15,30)),("west",new(-44,1.65f,34),new(-3,13.2f,36)),("east",new(42,1.65f,22),new(0,13.6f,38)),("rear",new(4.2f,1.65f,83),new(1,14,41))}){
                c.transform.position=p;c.transform.LookAt(t);ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,p.z);
                var pixels=Grab(c,station=="front"?"Reports/S2-"+(day?"v8":"v7"):null);var mask=pixels.Select(col=>col.r>150&&col.b>150&&col.g<76).ToArray();
                int count=mask.Count(x=>x);if(count<300)throw new Exception("Invalid roof sample "+station);
                if(!day)baseline[station]=mask;else if(!mask.SequenceEqual(baseline[station]))throw new Exception("S2 coverage differs "+station);
                silhouette.Add($"{(day?8:7)},{station},{count},{(day?"identical":"reference")}");
            }
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/roof.csv"),silhouette);
        EditorSceneManager.OpenScene(Main);var view=Observer(UnityEngine.Object.FindAnyObjectByType<UXApp>());view.cullingMask=0;
        var source=view.GetComponent<Skybox>().material;var dir=-RenderSettings.sun.transform.forward;var solar=new List<string>{"pose,predicted_x,predicted_y,disc_x,disc_y,error_px"};
        for(int j=0;j<2;j++){
            view.transform.position=new Vector3(13,1.65f,5);view.transform.rotation=Quaternion.LookRotation(Quaternion.AngleAxis(j==0?0:7,Vector3.up)*dir);
            var mark=Centre(Grab(view),p=>p.r>250&&p.g>249&&p.b>241);var predicted=Project(view,view.transform.position+dir*100);float err=Vector2.Distance(mark,predicted);if(err>2)throw new Exception("Sun alignment "+err);
            solar.Add(FormattableString.Invariant($"{j},{predicted.x:F3},{predicted.y:F3},{mark.x:F3},{mark.y:F3},{err:F3}"));
        }File.WriteAllLines(Path.Combine(Root,"Reports/sun.csv"),solar);
        var test=new Material(source);test.SetTexture("_Day",Texture2D.blackTexture);
        var atlas=new Texture2D(2048,512,TextureFormat.RGBA32,false,true);var data=new Color32[atlas.width*atlas.height];float[] radius={620,1760,4700},height={.018f,.047f,.077f};var colors=new[]{new Color32(255,0,0,255),new Color32(0,255,0,255),new Color32(0,0,255,255)};
        for(int k=0;k<3;k++)for(int y=0;y<512;y++)if(Mathf.Abs((y+.5f)-(168*k+8+152*(height[k]+.038f)/.182f))<2.3f)for(int x=1021;x<1027;x++)data[y*2048+x]=colors[k];
        atlas.SetPixels32(data);atlas.Apply();test.SetTexture("_Land",atlas);view.GetComponent<Skybox>().material=test;
        var tests=new List<string>{"eye_x,range_m,predicted_x,predicted_y,actual_x,actual_y,error_px"};
        foreach(float x in new[]{-45f,45f}){
            view.transform.position=new Vector3(x,1.65f,-28);view.transform.rotation=Quaternion.identity;var px=Grab(view);
            for(int k=0;k<3;k++){
                var measured=Centre(px,col=>k==0?col.r>140&&col.g<30&&col.b<30:k==1?col.g>140&&col.r<30&&col.b<30:col.b>140&&col.r<30&&col.g<30);
                var target=Project(view,new Vector3(0,height[k]*radius[k],radius[k]-28));float err=Vector2.Distance(measured,target);if(err>2)throw new Exception("Parallax "+k+" "+err);
                tests.Add(FormattableString.Invariant($"{x},{radius[k]},{target.x:F3},{target.y:F3},{measured.x:F3},{measured.y:F3},{err:F3}"));
            }
        }File.WriteAllLines(Path.Combine(Root,"Reports/parallax.csv"),tests);
        view.GetComponent<Skybox>().material=source;
        var memory=new List<string>{"texture,format,width,height,mips,astc_mip_bytes"};foreach(var k in new[]{"MorningMobile","FoothillsMobile","PondHorizon"}){
            var tx=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+k+".png");long bytes=0;for(int j=0;j<tx.mipmapCount;j++)bytes+=16*((Math.Max(1,tx.width>>j)+5)/6)*((Math.Max(1,tx.height>>j)+5)/6);memory.Add($"{k},{tx.graphicsFormat},{tx.width},{tx.height},{tx.mipmapCount},{bytes}");
        }File.WriteAllLines(Path.Combine(Root,"Reports/textures.csv"),memory);
    }
}
