using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using VanTu.UX00R02B;
public static class R36Validation {
    public static void Run(){
        var path="Assets/R36/Exterior.unity";var sc=EditorSceneManager.OpenScene(path);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        string root=Environment.GetEnvironmentVariable("R36_ROOT");var results=new List<string>();
        var cc=app.actor.GetComponent<CharacterController>();cc.enabled=false;cc.transform.position=new Vector3(0,.05f,-40);cc.enabled=true;var stairs=cc.GetComponent<R32Stairs>();stairs.Select(stairs.method);Physics.IgnoreLayerCollision(cc.gameObject.layer,12,true);Physics.SyncTransforms();var motor=new LocalMotor(cc);
        foreach(var target in new Vector2[]{new(33,-4),new(34,18),new(34,57),new(0,60),new(-34,57),new(-34,18),new(-33,-4),new(0,-40)}){
            int ticks=0;float minY=1000,maxY=-1000;for(;ticks<1800;ticks++){var p=cc.transform.position;var delta=target-new Vector2(p.x,p.z);if(delta.sqrMagnitude<.12f*.12f)break;
                motor.SetIntent(delta.normalized,0);motor.Tick(1f/60);minY=Mathf.Min(minY,cc.transform.position.y);maxY=Mathf.Max(maxY,cc.transform.position.y);if(minY < -1)break;}
            motor.HardStop();var end=cc.transform.position;results.Add("target="+target.ToString("F2")+" at="+end.ToString("F3")+" ticks="+ticks+" y_range="+minY+".."+maxY+" reached="+(Vector2.Distance(target,new Vector2(end.x,end.z))<.12f));}
        foreach(var lod in GameObject.Find("R36 exterior workshop").GetComponentsInChildren<LODGroup>()){
            var a=lod.GetLODs()[0];results.Add("drip "+lod.name+" cutoff relative height "+a.screenRelativeTransitionHeight+" fade "+lod.fadeMode+" width "+a.fadeTransitionWidth+" shadow "+((MeshRenderer)a.renderers[0]).shadowCastingMode);}
        var renderers=new[]{GameObject.Find("R35 exterior"),GameObject.Find("R36 exterior workshop")}.SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).ToArray();
        var meshes=renderers.Select(m=>m is SkinnedMeshRenderer sk?sk.sharedMesh:m.GetComponent<MeshFilter>().sharedMesh).Distinct().ToArray();
        var textures=renderers.SelectMany(m=>m.sharedMaterials).Where(m=>m).SelectMany(m=>m.GetTexturePropertyNames().Select(n=>m.GetTexture(n))).Where(t=>t).Distinct().ToArray();
        results.Add("Reloaded hall assets: renderers="+renderers.Length+" unique meshes="+meshes.Length+" triangles="+meshes.Sum(m=>Enumerable.Range(0,m.subMeshCount).Sum(i=>(long)m.GetIndexCount(i)/3))+" mesh bytes="+meshes.Sum(m=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m))+" texture bytes="+textures.Sum(t=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t))+" meshes without CPU read="+meshes.Count(m=>!m.isReadable));
        foreach(string name in new[]{"RoofColor","RoofNormal"}){
            var ti=(TextureImporter)AssetImporter.GetAtPath("Assets/R36/"+name+".png");results.Add(name+" "+ti.textureType+" sRGB="+ti.sRGBTexture+" mip="+ti.mipmapEnabled+" android="+ti.GetPlatformTextureSettings("Android").format);}
        File.WriteAllLines(Path.Combine(root,"Reports/route_and_import.txt"),results);
        File.WriteAllLines(Path.Combine(root,"Reports/scene_dependencies.txt"),AssetDatabase.GetDependencies(path,true));
    }
}


