using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class KilnTest{
    const string State="kiln-view";static string stage=>SessionState.GetString(State,"");static IEnumerator run;static int frame;static double until;
    static KilnTest(){EditorApplication.update+=Tick;}
    static void Start(string tag,string path){EditorSceneManager.OpenScene(path);SessionState.SetString(State,tag);EditorApplication.EnterPlaymode();}
    public static void Edge()=>Start("edge",KilnEditor.Main);public static void Corner()=>Start("diag",KilnEditor.Main);public static void Old()=>Start("v9",KilnEditor.Base);public static void New()=>Start("v10",KilnEditor.Main);
    static void End(int code){SessionState.EraseString(State);EditorApplication.Exit(code);}
    static void Tick(){
        if(stage==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(run==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;run=Go(app);until=EditorApplication.timeSinceStartup+240;}
            if(EditorApplication.timeSinceStartup>until)throw new Exception("timeout");if(!run.MoveNext())End(0);}catch(Exception e){Debug.LogException(e);End(5);}
    }
    static void Shot(Camera c,string name,int w,int h,float lens){
        c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/lens/(w<h?1:c.aspect))*Mathf.Rad2Deg;
        var rt=new RenderTexture(w,h,24);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
        var old=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Path.Combine(KilnEditor.Root,"Views",stage+"-"+name+".png"),im.EncodeToPNG());RenderTexture.active=old;c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(rt);
    }
    static IEnumerator Go(UXApp app){
        for(int k=0;k<15;k++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;
        foreach(var m in app.actor.GetComponentsInChildren<Renderer>())m.enabled=false;
        var c=new GameObject("Fixed observer").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;
        UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();vis.enabled=false;
        var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;
        var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=c.transform;
        var originals=new Dictionary<Renderer,Material[]>();var mask=new Dictionary<Renderer,Material[]>();
        foreach(var (tier,part,color) in new[]{("LOWER","Low",Color.magenta),("MIDDLE","Mid",Color.cyan),("UPPER","Top",Color.yellow)}){
            var shell=GameObject.Find("R35 exterior").transform.Find("Roof"+part+"__Tile").GetComponent<MeshRenderer>();
            foreach(var m in vis.patches.Where(p=>p.name.StartsWith(tier)).Append(shell)){
                originals[m]=m.sharedMaterials;var mats=m.sharedMaterials;var marker=new Material(Shader.Find("Hidden/VTQA/KilnMask"));marker.SetColor("_Tint",color);marker.SetFloat("_Raised",m==shell?0:1);mats[0]=marker;mask[m]=mats;
            }
        }
        var historic=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Single(m=>m.enabled&&m.name=="RoofLow__Burnt");
        var markerOld=new Material(Shader.Find("Hidden/VTQA/KilnMask"));markerOld.SetColor("_Tint",Color.magenta);originals[historic]=historic.sharedMaterials;mask[historic]=new[]{markerOld};
        if(stage=="edge"){
            var src=AssetDatabase.LoadAssetAtPath<Material>("Assets/R35/Burnt.mat");var finished=historic.sharedMaterial;
            foreach(var (place,pos,look,lens) in new (string,Vector3,Vector3,float)[]{("yard",new(0,1.65f,-40),new(0,14.1f,30),29),("eaves",new(29,16.25f,10.6f),new(27.86f,15.07f,15.8f),35),("walk",new(35,1.65f,8),new(27.86f,15.07f,15.8f),28)}){
                c.transform.position=pos;c.transform.LookAt(look);vis.Inspect(pos);for(int k=0;k<7;k++)yield return null;
                historic.sharedMaterial=src;Shot(c,place+"-original",1440,810,lens);historic.sharedMaterial=finished;Shot(c,place+"-filtered",1440,810,lens);historic.sharedMaterial=markerOld;Shot(c,place+"-id",1440,810,lens);historic.sharedMaterial=finished;
            }
            yield break;
        }
        if(stage=="diag"){
            var pos=new Vector3(0,1.65f,-40);c.transform.position=pos;c.transform.LookAt(new Vector3(0,14.1f,30));vis.Inspect(pos);for(int j=0;j<12;j++)yield return null;Shot(c,"normal",1440,810,29);
            var sun=RenderSettings.sun;var prior=sun.shadows;sun.shadows=LightShadows.None;yield return null;Shot(c,"sun-unshadowed",1440,810,29);sun.shadows=prior;yield return null;
            var cast=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&m.name=="RoofLow__Burnt").Single();var set=cast.sharedMaterials;var unlit=new Material(Shader.Find("Universal Render Pipeline/Unlit"));unlit.color=Color.magenta;
            var cm=cast.shadowCastingMode;cast.shadowCastingMode=ShadowCastingMode.Off;yield return null;Shot(c,"omit-self-shadow",1440,810,29);cast.shadowCastingMode=cm;
            cast.sharedMaterials=set.Select(m=>unlit).ToArray();Shot(c,"burnt-id",1440,810,29);cast.sharedMaterials=set;
            var plain=new Material(set[0]);plain.DisableKeyword("_NORMALMAP");plain.DisableKeyword("_PARALLAXMAP");plain.SetTexture("_BumpMap",null);plain.SetTexture("_ParallaxMap",null);cast.sharedMaterial=plain;Shot(c,"flat-normal",1440,810,29);
            plain.SetTexture("_BaseMap",Texture2D.whiteTexture);plain.SetColor("_BaseColor",new Color(.5f,.30f,.21f));plain.DisableKeyword("_METALLICSPECGLOSSMAP");plain.SetFloat("_Metallic",0);plain.SetFloat("_Smoothness",.15f);Shot(c,"plain-lit",1440,810,29);cast.sharedMaterials=set;
            var mesh=cast.GetComponent<MeshFilter>().sharedMesh;File.WriteAllText(Path.Combine(KilnEditor.Root,"Reports/corner-mesh.txt"),AssetDatabase.GetAssetPath(mesh)+" vertices="+mesh.vertexCount+" tris="+mesh.GetIndexCount(0)/3+" editor_mesh_bytes="+UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh)+" bounds="+cast.bounds.ToString("F3")+" material="+AssetDatabase.GetAssetPath(set[0]));
            cast.enabled=false;yield return null;Shot(c,"no-burnt",1440,810,29);cast.enabled=true;
            var nearNames=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m=>m.enabled&&m.bounds.Intersects(new Bounds(new Vector3(29,15,15),new Vector3(6,5,8)))).Select(m=>m.name+" "+string.Join("|",m.sharedMaterials.Select(mat=>mat?mat.name:"-")));
            File.WriteAllLines(Path.Combine(KilnEditor.Root,"Reports/corner-materials.txt"),nearNames);yield break;
        }
        var results=new List<string>{"view,tier,column,row,x_px,y_px"};var samples=new List<(string,Vector3)>();
        foreach(var line in File.ReadAllLines(Path.Combine(KilnEditor.Root,"Reports/tile-centres.csv")).Skip(1)){
            var a=line.Split(',');float F(int i)=>float.Parse(a[i],CultureInfo.InvariantCulture);samples.Add((string.Join(",",a.Take(3)),new Vector3(F(3),F(5),F(4)-148)));
        }
        foreach(var (name,p,t,lens) in new (string,Vector3,Vector3,float)[]{
            ("gate",new(0,1.65f,-118),new(0,13,30),29),("yard",new(0,1.65f,-40),new(0,14.1f,30),29),
            ("oblique",new(18,1.65f,-28),new(0,12.0f,24),27),("east",new(35,1.65f,8),new(9,18,29),28),("rear",new(17,1.65f,65),new(0,19,40),28),
            ("soffit",new(-11,5.25f,15.9f),new(-25,15.3f,18.7f),27),
            ("lower",new(-29.6f,16,8.5f),new(-27.8f,15.8f,16.2f),35),("middle",new(-20.4f,23.5f,12),new(-18,22,20.6f),40),("upper",new(-12.9f,32.1f,17.1f),new(-10.2f,27.6f,28.6f),41)}){
            c.transform.position=p;c.transform.LookAt(t);vis.Inspect(p);for(int k=0;k<8;k++)yield return null;
            foreach(bool vertical in new[]{false,true}){
                if(vertical&&name!="yard"&&name!="oblique"&&name!="soffit")continue;
                string id=name+(vertical?"-P":"");int w=vertical?810:1440,h=vertical?1440:810;Shot(c,id,w,h,lens);
                foreach(var pair in mask)pair.Key.sharedMaterials=pair.Value;Shot(c,id+"-mask",w,h,lens);foreach(var pair in originals)pair.Key.sharedMaterials=pair.Value;
                if(!vertical&&stage=="v9"&&(name=="yard"||name=="oblique"))foreach(var (key,point) in samples){var uv=c.WorldToViewportPoint(point);if(uv.z>0&&uv.x>0&&uv.x<1&&uv.y>0&&uv.y<1)results.Add(FormattableString.Invariant($"{name},{key},{uv.x*w-.5f:F3},{(1-uv.y)*h-.5f:F3}"));}
            }
            string band=name=="lower"?"LOWER":name=="middle"?"MIDDLE":name=="upper"?"UPPER":"";
            if(band!=""){
                var patches=vis.patches.Where(m=>m.name.StartsWith(band)).ToList();var bounds=patches[0].bounds;foreach(var item in patches)bounds.Encapsulate(item.bounds);
                foreach(float d in new[]{34.95f,35.05f}){
                    var virtualEye=new Vector3(Mathf.Clamp(t.x,bounds.min.x,bounds.max.x),Mathf.Clamp(t.y,bounds.min.y,bounds.max.y),bounds.min.z-d);
                    vis.Inspect(virtualEye);foreach(var m in vis.patches)if(!m.name.StartsWith(band))m.enabled=false;
                    if(patches.Any(m=>m.enabled)!=(d<35))throw new Exception("cutoff "+band);yield return null;Shot(c,name+(d<35?"-pre":"-off"),960,540,lens);
                }
            }
        }
        if(stage=="v9")File.WriteAllLines(Path.Combine(KilnEditor.Root,"Reports/projection.csv"),results);
    }
}




