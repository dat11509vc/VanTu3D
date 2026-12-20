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
public static class GroveSight {
    public static void Run(){
        string root=Environment.GetEnvironmentVariable("GROVE_ROOT");
        var rows=new List<string>{"scene,view,format,visible,treeless"};
        foreach(string scene in new[]{GroveEditor.Base,GroveEditor.Main}){
            EditorSceneManager.OpenScene(scene);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var c=new GameObject("Eye").AddComponent<Camera>();c.CopyFrom(app.view);
            var roofs=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.name.StartsWith("RoofLow__")||m.name.StartsWith("RoofMid__")||m.name.StartsWith("RoofTop__")||m.name.StartsWith("TileNear")).ToArray();
            var mask=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mask.color=new Color(1,0,1);
            foreach(var m in roofs)m.sharedMaterials=Enumerable.Repeat(mask,m.sharedMaterials.Length).ToArray();
            var trees=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.name.StartsWith("TreeE__")||m.name.StartsWith("TreeW__")).ToArray();var grove=GameObject.Find("MP1 | processional grove");
            foreach(var (name,eye,target,lens) in new (string,Vector3,Vector3,float)[]{("arrival",new(0,1.65f,-119),new(0,8,19),28),("approach",new(34,1.65f,-80),new(3,11,30),31),("westhall",new(-36,1.65f,-39),new(0,9,27),28)}){
                c.transform.position=eye;c.transform.LookAt(target);foreach(var t in UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None))t.Apply(eye);
                foreach(bool port in new[]{false,true}){
                    int w=port?504:896,h=port?896:504;c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/lens/(port?1:c.aspect))*Mathf.Rad2Deg;
                    var result=new List<int>();
                    foreach(bool hide in new[]{false,true}){
                        if(grove)grove.SetActive(!hide);else foreach(var t in trees)t.enabled=!hide;
                        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
                        var prev=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();int count=im.GetPixels32().Count(v=>v.r>150&&v.b>150&&v.g<80);
                        if(count<100)throw new Exception("Invalid roof mask "+name);result.Add(count);
                        if(!hide&&name=="westhall"&&!port)File.WriteAllBytes(Path.Combine(root,"Reports/"+(grove?"grove":"mp1")+"-roof-mask.png"),im.EncodeToPNG());
                        RenderTexture.active=prev;c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);
                    }
                    rows.Add((grove?"grove":"mp1")+","+name+","+(port?"9x16":"16x9")+","+result[0]+","+result[1]);
                }
            }
            UnityEngine.Object.DestroyImmediate(c.gameObject);UnityEngine.Object.DestroyImmediate(mask);
        }
        File.WriteAllLines(Path.Combine(root,"Reports/visibility.csv"),rows);
    }
}
