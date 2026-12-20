using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;
public static partial class SkyEditor {
    public static void Bandwidth(){
        EditorSceneManager.OpenScene(Main);var cam=Observer(UnityEngine.Object.FindAnyObjectByType<UXApp>());cam.cullingMask=0;
        var full=new Material(cam.GetComponent<Skybox>().material);full.SetTexture("_Day",Map("Morning",4096,true));full.SetTexture("_Land",Map("Foothills",4096,true));var mobile=new Material(full);mobile.SetTexture("_Day",Map("MorningMobile",2048,true));mobile.SetTexture("_Land",Map("FoothillsMobile",2048,true));
        var rows=new List<string>{"view,format,width,height,mean_abs_rgb,p99_max_channel,max_channel"};foreach(bool port in new[]{false,true}){
            int w=port?1080:1920,h=port?1920:1080;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/29/(port?1:cam.aspect))*Mathf.Rad2Deg;
            foreach(var (station,position,heading) in new (string,Vector3,Vector3)[]{("hills",new(32,1.65f,-25),new(.75f,.045f,.3f)),("clouds",new(-40,1.65f,-79),new(.35f,.32f,.78f)),("sun",Vector3.zero,-RenderSettings.sun.transform.forward)}){
                cam.transform.position=position;cam.transform.rotation=Quaternion.LookRotation(heading);Color32[] reference=null;
                foreach(var material in new[]{full,mobile}){
                    cam.GetComponent<Skybox>().material=material;var rt=new RenderTexture(w,h,24);rt.Create();cam.targetTexture=rt;
                    var req=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt};UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,req);UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,req);
                    var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();var current=tex.GetPixels32();
                    if(reference==null)reference=current;
                    else{
                        var hist=new int[256];long sum=0;int max=0;
                        for(int i=0;i<current.Length;i++){int red=Math.Abs(reference[i].r-current[i].r),green=Math.Abs(reference[i].g-current[i].g),blue=Math.Abs(reference[i].b-current[i].b);sum+=red+green+blue;int error=Math.Max(red,Math.Max(green,blue));hist[error]++;max=Math.Max(max,error);}
                        int count=0,q=0;for(;q<255;q++){count+=hist[q];if(count>=current.Length*.99)break;}
                        rows.Add(FormattableString.Invariant($"{station},{(port?"portrait":"landscape")},{w},{h},{sum/(current.Length*3.0):F4},{q},{max}"));
                    }
                    cam.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
                }
            }
        }File.WriteAllLines(Path.Combine(Root,"Reports/sky-resolution.csv"),rows);
    }
}
