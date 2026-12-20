using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
public static class CourseViews {
    public const string Base="Assets/ApproachGrove/WalkGrove.unity",Main="Assets/RoofCourses/Courses.unity",Near="Assets/EastHall/D2Craft.unity";
    public static string Root=>Environment.GetEnvironmentVariable("COURSE_ROOT");
    public static readonly (string name,Vector3 pos,Vector3 aim,float lens,bool portrait)[] Stations=new (string,Vector3,Vector3,float,bool)[]{
            ("yard",new(0,1.65f,-40),new(0,14.1f,30),29,true),("procession",new(-7,1.65f,-9),new(0,16,28),35,false),
            ("porch",new(-11,5.25f,15.9f),new(-25,15.3f,18.7f),27,true),("east",new(35,1.65f,8),new(9,18,29),28,false),
            ("rear",new(17,1.65f,65),new(0,19,40),28,false),
            ("lower",new(-29.6f,16,8.5f),new(-27.8f,15.8f,16.2f),35,false),
            ("middle",new(-20.4f,23.5f,12),new(-18,22,20.6f),40,false),
            ("upper",new(-12.9f,32.1f,17.1f),new(-10.2f,27.6f,28.6f),41,false)
        };
    public static void Capture(Camera c,string name,string tag,float lens,bool portrait){
        int w=portrait?540:960,h=portrait?960:540;c.aspect=(float)w/h;c.fieldOfView=Mathf.Rad2Deg*2*Mathf.Atan(18f/lens/(portrait?1:c.aspect));
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);var prev=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Root,"Views/"+tag+"_"+name+(portrait?"_port":"")+".png"),tex.EncodeToPNG());
        c.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
    }
}
