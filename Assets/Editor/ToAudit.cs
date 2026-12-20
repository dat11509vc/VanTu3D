using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
public static partial class ToEditor {
    static Color32[] Photo(Camera cam,string file=null){
        var rt=new RenderTexture(960,540,24);rt.Create();cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
        RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);var prev=RenderTexture.active;RenderTexture.active=rt;
        var im=new Texture2D(960,540,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,960,540),0,0);im.Apply();var px=im.GetPixels32();if(file!=null)File.WriteAllBytes(Path.Combine(Root,file),im.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=prev;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);return px;
    }
    static int Pink(Color32[] px)=>px.Count(c=>c.r>160&&c.b>160&&c.g<80);
    public static void Audit(){
        EditorSceneManager.OpenScene(Main);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();QualitySettings.renderPipeline=app.proofPipeline;
        var cam=new GameObject("NT1 audit observer").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;cam.aspect=960f/540;cam.fieldOfView=52;
        var root=GameObject.Find("NT1 | rear court proposal");var group=root.GetComponent<LODGroup>();group.ForceLOD(0);
        var architecture=root.GetComponentsInChildren<MeshRenderer>().Where(m=>m.name.StartsWith("NT1__")||m.name.StartsWith("NTFar__")||m.name=="Rear__Ceramic"||m.name=="Rear__Boards").ToDictionary(m=>m,m=>m.sharedMaterials);
        var others=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&!architecture.ContainsKey(m)).ToArray();
        var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.color=Color.magenta;foreach(var pair in architecture)pair.Key.sharedMaterials=Enumerable.Repeat(mark,pair.Value.Length).ToArray();
        var rows=new List<string>{"station,x,eye_y,z,visible,unobstructed,visible_percent"};
        foreach(var (station,eye) in new(string,Vector3)[]{("front court",new(0,1.65f,-40)),("west side",new(-40,1.65f,24)),("west turn",new(-40,1.65f,42)),("east turn",new(40,1.65f,42)),("west garden",new(-31,1.65f,61)),("rear court",new(0,1.65f,59))}){
            cam.transform.position=eye;cam.transform.LookAt(new Vector3(0,4.5f,80));ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,eye.z);
            var a=Pink(Photo(cam));foreach(var m in others)m.enabled=false;var b=Pink(Photo(cam));foreach(var m in others)m.enabled=true;if(b==0||a>b+20)throw new Exception(station);
            rows.Add(FormattableString.Invariant($"{station},{eye.x},{eye.y},{eye.z},{a},{b},{a*100.0/b:F2}"));
        }
        foreach(var pair in architecture)pair.Key.sharedMaterials=pair.Value;File.WriteAllLines(Path.Combine(Root,"Reports/reveal.csv"),rows);
        rows=new List<string>{"station,distance,actual_equals,near_far_mean_abs_rgb,percent_frame_delta_gt4"};var center=group.transform.TransformPoint(group.localReferencePoint);
        foreach(var (station,eye) in new(string,Vector3)[]{("close",new(5,1.65f,60)),("garden",new(-45,1.65f,59)),("west boundary",new(-84,1.65f,42)),("southwest",new(-75,1.65f,-12))}){
            cam.transform.position=eye;cam.transform.LookAt(center);ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,eye.z);group.ForceLOD(0);var near=Photo(cam);group.ForceLOD(1);var far=Photo(cam);
            group.ForceLOD(-1);var actual=Photo(cam);long difference=0;int changed=0;long err0=0,err1=0;
            for(int i=0;i<near.Length;i++){int a=Math.Abs(near[i].r-far[i].r),b=Math.Abs(near[i].g-far[i].g),c=Math.Abs(near[i].b-far[i].b);difference+=a+b+c;if(Math.Max(a,Math.Max(b,c))>4)changed++;err0+=Math.Abs(actual[i].r-near[i].r)+Math.Abs(actual[i].g-near[i].g)+Math.Abs(actual[i].b-near[i].b);err1+=Math.Abs(actual[i].r-far[i].r)+Math.Abs(actual[i].g-far[i].g)+Math.Abs(actual[i].b-far[i].b);}
            rows.Add(FormattableString.Invariant($"{station},{Vector3.Distance(eye,center):F2},{(difference==0?"ambiguous":err0==0?"close":err1==0?"far":"unresolved")},{difference/(near.Length*3.0):F3},{100.0*changed/near.Length:F3}"));
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/lod.csv"),rows);
    }
}
