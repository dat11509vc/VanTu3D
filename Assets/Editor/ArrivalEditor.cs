using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Profiling;
using VanTu.UX00R02B;

public static class ArrivalEditor {
    static string Root=>Environment.GetEnvironmentVariable("ARRIVAL_ROOT");
    const string Dir="Assets/ArrivalMP1/"; const string Scene=Dir+"Walk.unity";
    static List<string> ledger=new List<string>();
    static Dictionary<string,Mesh> Meshes(){
        var result=new Dictionary<string,Mesh>();using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/approach.bin")));
        int count=rd.ReadInt32();for(int j=0;j<count;j++){
            string key=System.Text.Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int vc=rd.ReadInt32(),ic=rd.ReadInt32();
            var v=new Vector3[vc];var n=new Vector3[vc];var uv=new Vector2[vc];var idx=new int[ic];
            for(int i=0;i<vc;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle();v[i]=new Vector3(x,z,y-148);
                x=rd.ReadSingle();y=rd.ReadSingle();z=rd.ReadSingle();n[i]=new Vector3(x,z,y);uv[i]=new Vector2(rd.ReadSingle(),rd.ReadSingle());}
            for(int i=0;i<ic;i+=3){idx[i]=rd.ReadInt32();idx[i+2]=rd.ReadInt32();idx[i+1]=rd.ReadInt32();}
            if(key=="Path__Stone")continue;
            var m=new Mesh{name=key,indexFormat=vc>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=n,uv=uv,triangles=idx};m.RecalculateTangents();m.RecalculateBounds();
            if(m.tangents.Any(q=>!float.IsFinite(q.x+q.y+q.z+q.w)))throw new Exception("Tangent "+key);
            AssetDatabase.CreateAsset(m,Dir+key+".asset");result.Add(key,m);
        }return result;
    }
    static void Capture(Camera cam,int w,int h,string file){
        var rt=new RenderTexture(w,h,24);rt.Create();var old=cam.targetTexture;var prev=RenderTexture.active;cam.targetTexture=rt;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Root,"Views/"+file+".png"),tex.EncodeToPNG());
        ledger.Add(file+" EditorStats drawCalls="+UnityStats.drawCalls+" setpass="+UnityStats.setPassCalls+" tris="+UnityStats.triangles);
        RenderTexture.active=prev;cam.targetTexture=old;rt.Release();UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
    }
    [Serializable] public class Shape{public string name;public float[] lo,hi;}
    [Serializable] public class Shapes{public Shape[] items;}
    static Material Finish(string key){
        string src=key switch {"Clay"=>"Tile","Timber" or "Bark"=>"Wood","Lime"=>"Plaster",_=>"Stone"};
        var m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/R35/"+src+".mat"));
        if(key=="Paving"||key=="Grass"){
            string name=key=="Grass"?"turf":"court";string p=Dir+name+".png";File.Copy(Path.Combine(Root,"Models/"+name+".png"),p,true);AssetDatabase.ImportAsset(p);
            var imp=(TextureImporter)AssetImporter.GetAtPath(p);imp.sRGBTexture=true;imp.mipmapEnabled=true;imp.anisoLevel=4;imp.wrapMode=TextureWrapMode.Repeat;
            var a=imp.GetPlatformTextureSettings("Android");a.overridden=true;a.name="Android";a.format=TextureImporterFormat.ASTC_6x6;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(p));m.SetColor("_BaseColor",Color.white);
        }else{
            var tint=key switch{"Leaf"=>new Color(.39f,.62f,.33f),"LeafSun"=>new Color(.54f,.71f,.39f),"Water"=>new Color(.22f,.47f,.42f),"Bark"=>new Color(.63f,.66f,.61f),"Lime"=>new Color(1.12f,1.11f,1.04f),"Clay"=>new Color(.98f,.93f,.88f),_=>Color.white};m.color*=tint;
        }
        if(key.StartsWith("Leaf")||key=="Water"||key=="Grass"){m.DisableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",key=="Water"?.51f:.16f);m.SetFloat("_BumpScale",key=="Water"?.14f:.26f);}
        AssetDatabase.CreateAsset(m,Dir+key+".mat");return m;
    }
    static void Photos(Camera source,string tag){
        var c=new GameObject("Temporary inspection camera").AddComponent<Camera>();c.CopyFrom(source);
        c.GetUniversalAdditionalCameraData().renderPostProcessing=source.GetUniversalAdditionalCameraData().renderPostProcessing;
        var views=new (string,Vector3,Vector3,float)[]{
            ("threshold",new(0,1.65f,-144),new(0,6,-121),27),("gate",new(0,1.65f,-119),new(0,12,32),28),
            ("axis",new(-4,1.65f,-78),new(0,9,31),28),("yard",new(0,1.65f,-40),new(0,14.1f,30),29),
            ("east",new(34,1.65f,-44),new(52,5,-22),29),("gallery",new(-48,1.70f,-39),new(-48,2,7),27),
            ("pond",new(-38,1.65f,-89),new(-60,1,-76),28)};
        foreach(var (name,p,t,lens) in views){ArrivalShadow.Apply(activePipeline,p.z);c.transform.position=p;c.transform.LookAt(t);
            foreach(var lod in UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None))lod.Apply(p);
            foreach(bool portrait in new[]{false,true}){int w=portrait?504:896,h=portrait?896:504;c.aspect=(float)w/h;c.fieldOfView=2*Mathf.Atan(18f/lens/(portrait?1:c.aspect))*Mathf.Rad2Deg;Capture(c,w,h,tag+"_"+name+(portrait?"_port":"_land"));}}
        foreach(var lod in UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None))lod.Apply(source.transform.position);
        UnityEngine.Object.DestroyImmediate(c.gameObject);
    }
    static UniversalRenderPipelineAsset activePipeline;
    public static void Run(){
        var scene=EditorSceneManager.OpenScene("Assets/ProgrammeProof/ExteriorContact.unity");var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var pipePath=Dir+"ApproachPipeline.asset";
        if(!AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipePath))AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(app.proofPipeline),pipePath);
        activePipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipePath);
        app.proofPipeline=activePipeline;QualitySettings.renderPipeline=activePipeline;GraphicsSettings.defaultRenderPipeline=activePipeline;
        app.view.farClipPlane=300f;Photos(app.view,"hall");
        var parent=new GameObject("MP1 | arrival review");var mats=new Dictionary<string,Material>();var all=Meshes();
        foreach(var kv in all){string key=kv.Key.Split(new[]{"__"},StringSplitOptions.None)[1];if(!mats.ContainsKey(key))mats[key]=Finish(key);
            var go=new GameObject(kv.Key);go.transform.SetParent(parent.transform,false);go.AddComponent<MeshFilter>().sharedMesh=kv.Value;go.AddComponent<MeshRenderer>().sharedMaterial=mats[key];
            if(kv.Key=="Pond__Granite"){go.layer=10;go.AddComponent<MeshCollider>().sharedMesh=kv.Value;}}
        var ground=GameObject.Find("Site datum surface").GetComponent<MeshRenderer>();if(!ground.enabled)throw new Exception("Ground reference is disabled");ground.sharedMaterial=Finish("Grass");
        // The scenery skirt supplies ground under an orbit camera outside the test boundary.
        // It has no collider. Keep the actual walking extent on the surveyed 180 x 240 m site.
        var apron=new GameObject("Unplayable neutral ground beyond MP1");apron.transform.SetParent(parent.transform,false);
        var distant=new Mesh{name="Backdrop"};distant.vertices=new[]{new Vector3(-800,-.15f,-780),new Vector3(-800,-.15f,820),new Vector3(800,-.15f,820),new Vector3(800,-.15f,-780)};
        distant.uv=new[]{new Vector2(0,0),new Vector2(0,300),new Vector2(300,300),new Vector2(300,0)};distant.triangles=new[]{0,1,2,0,2,3};distant.RecalculateNormals();distant.RecalculateTangents();
        AssetDatabase.CreateAsset(distant,Dir+"Backdrop.asset");apron.AddComponent<MeshFilter>().sharedMesh=distant;var ar=apron.AddComponent<MeshRenderer>();ar.sharedMaterial=ground.sharedMaterial;ar.shadowCastingMode=ShadowCastingMode.Off;
        void Limit(string name,Vector3 pos,Vector3 size){var o=new GameObject("Review boundary "+name);o.transform.SetParent(parent.transform,false);o.layer=10;o.transform.position=pos;o.AddComponent<BoxCollider>().size=size;}
        Limit("south",new(0,1.5f,-148.25f),new(181,3,.5f));Limit("north",new(0,1.5f,92.25f),new(181,3,.5f));Limit("west",new(-90.25f,1.5f,-28),new(.5f,3,241));Limit("east",new(90.25f,1.5f,-28),new(.5f,3,241));
        var shapes=JsonUtility.FromJson<Shapes>(File.ReadAllText(Path.Combine(Root,"Models/colliders.json")));
        foreach(var item in shapes.items){
            Vector3 lo=new(item.lo[0],item.lo[2],item.lo[1]-148),hi=new(item.hi[0],item.hi[2],item.hi[1]-148);
            var o=new GameObject("contact "+item.name);o.transform.SetParent(parent.transform,false);o.layer=10;o.transform.position=(lo+hi)/2;o.AddComponent<BoxCollider>().size=hi-lo;
        }
        app.actor.enabled=false;app.actor.transform.position=new Vector3(0,.05f,-144);app.actor.enabled=true;
        var shadows=parent.AddComponent<ArrivalShadow>();shadows.eye=app.view;shadows.settings=activePipeline;ArrivalShadow.Apply(activePipeline,-144);EditorUtility.SetDirty(activePipeline);
        Physics.SyncTransforms();EditorSceneManager.SaveScene(scene,Scene);AssetDatabase.SaveAssets();Photos(app.view,"mp1");
        File.WriteAllLines(Path.Combine(Root,"Reports/cameras.txt"),ledger);
        ArrivalShadow.Apply(activePipeline,-144);EditorUtility.SetDirty(activePipeline);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scene,true));Walk();
    }
    public static void Walk(){
        EditorSceneManager.OpenScene(Scene);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var cc=app.actor;var stair=cc.GetComponent<R32Stairs>();stair.Select(stair.method);Physics.IgnoreLayerCollision(cc.gameObject.layer,12,true);Physics.SyncTransforms();
        var motor=new LocalMotor(cc);var lines=new List<string>{"waypoint,x,y,z,seconds,reached,min_y,max_y"};bool pass=true;
        foreach(var target in new (string name,Vector2 pos)[]{("gate",new(0,-119)),("procession",new(0,-64)),("forecourt",new(0,-40)),("door",new(0,27)),("down",new(0,-4)),("crosswalk 99",new(0,-49)),("west junction",new(-48,-49)),("gallery entry",new(-48,-40)),("gallery inside",new(-48,-33)),("west junction 2",new(-48,-49)),("back on axis",new(0,-49)),("gate return",new(0,-144))}){
            float lo=cc.transform.position.y,hi=lo;int ticks=0;
            for(;ticks<3000;ticks++){var p=cc.transform.position;var d=target.pos-new Vector2(p.x,p.z);if(d.magnitude<.13f)break;
                motor.SetIntent(d.normalized,0);motor.Tick(1f/60);lo=Mathf.Min(lo,cc.transform.position.y);hi=Mathf.Max(hi,cc.transform.position.y);if(lo< -1)break;}
            motor.HardStop();var end=cc.transform.position;bool ok=Vector2.Distance(target.pos,new(end.x,end.z))<.13f && lo>-.1f;pass&=ok;
            lines.Add(FormattableString.Invariant($"{target.name},{end.x:F3},{end.y:F3},{end.z:F3},{ticks/60f:F2},{ok},{lo:F3},{hi:F3}"));}
        File.WriteAllLines(Path.Combine(Root,"Reports/walk.csv"),lines);
        var boundsLog=new List<string>();
        foreach(var test in new (Vector2 p,Vector2 dir)[]{(new(0,-146),Vector2.down),(new(0,90),Vector2.up),(new(-88,0),Vector2.left),(new(88,0),Vector2.right)}){
            cc.enabled=false;cc.transform.position=new Vector3(test.p.x,.05f,test.p.y);cc.enabled=true;Physics.SyncTransforms();motor.HardStop();motor.SetIntent(test.dir,0);
            for(int i=0;i<120;i++)motor.Tick(1f/60);var end=cc.transform.position;float travel=Vector2.Dot(new Vector2(end.x,end.z)-test.p,test.dir);
            bool safe=travel>1&&travel<2&&end.y>-.1f;boundsLog.Add("direction="+test.dir+" end="+end.ToString("F3")+" blocked before edge="+safe);if(!safe)throw new Exception("perimeter failed");}
        File.WriteAllLines(Path.Combine(Root,"Reports/limits.txt"),boundsLog);if(!pass)Debug.LogWarning("Route requires diagnosis");
    }
}




