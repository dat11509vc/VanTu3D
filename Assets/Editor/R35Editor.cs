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

public static class R35Editor {
    static string Root=>Environment.GetEnvironmentVariable("R35_ROOT");
    const string Dir="Assets/R35/";
    static List<string> ledger=new List<string>();
    static string Family(string key)=>key switch {"Tile"=>"Tile","Wood"=>"Wood","Redwood" or "Honey"=>"Joinery","Bronze"=>"Bronze",_=>"Stone"};
    static Material Finish(string key){
        string name=Dir+key+".mat";var original=AssetDatabase.LoadAssetAtPath<Material>("Assets/R31/"+key+".mat");
        var m=new Material(original);m.name=key;var family=Family(key);
        foreach(var t in new[]{("_BaseMap","Color"),("_BumpMap","Normal"),("_MetallicGlossMap","URP")})
            m.SetTexture(t.Item1,AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+family+t.Item2+".png"));
        if(key=="Bronze")m.SetColor("_BaseColor",Color.white);
        m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_BumpScale",.77f);m.SetFloat("_Smoothness",1);
        AssetDatabase.CreateAsset(m,name);return m;
    }
    static void Textures(){
        foreach(var p in Directory.GetFiles(Path.Combine(Root,"Source/Textures"),"*.png")){
            if(p.EndsWith("Mask.png"))continue;
            string file=Dir+Path.GetFileName(p);File.Copy(p,file,true);AssetDatabase.ImportAsset(file);
            var imp=(TextureImporter)AssetImporter.GetAtPath(file);
            imp.sRGBTexture=file.EndsWith("Color.png");imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Repeat;
            imp.textureType=file.EndsWith("Normal.png")?TextureImporterType.NormalMap:TextureImporterType.Default;
            var a=imp.GetPlatformTextureSettings("Android");a.overridden=true;a.name="Android";a.format=TextureImporterFormat.ASTC_6x6;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();
        }
    }
    static Dictionary<string,Mesh> Meshes(){
        var result=new Dictionary<string,Mesh>();using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Source/approach.meshbin")));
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
    static void Morph(GameObject ob,Mesh m,Mesh baseMesh,Material mat,Camera cam){
        var surface=new GameObject("sampling surface");var collider=surface.AddComponent<MeshCollider>();collider.sharedMesh=baseMesh;Physics.SyncTransforms();
        var v=m.vertices;var n=m.normals;var delta=new Vector3[v.Length];var dn=new Vector3[v.Length];int misses=0;float maximum=0;
        for(int i=0;i<v.Length;i++){var ray=new Ray(new Vector3(v[i].x,40,v[i].z),Vector3.down);
            if(!collider.Raycast(ray,out var hit,48)){misses++;continue;}
            delta[i]=Vector3.up*(hit.point.y+.0015f-v[i].y);dn[i]=hit.normal-n[i];maximum=Mathf.Max(maximum,Mathf.Abs(delta[i].y));}
        UnityEngine.Object.DestroyImmediate(surface);m.AddBlendShapeFrame("Bed",100,delta,dn,null);
        var bone=new GameObject("Local origin").transform;bone.SetParent(ob.transform,false);m.bindposes=new[]{Matrix4x4.identity};
        m.boneWeights=Enumerable.Repeat(new BoneWeight{boneIndex0=0,weight0=1},v.Length).ToArray();
        var skin=ob.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=m;skin.bones=new[]{bone};skin.rootBone=bone;skin.localBounds=m.bounds;skin.updateWhenOffscreen=true;skin.sharedMaterial=mat;
        var lod=ob.AddComponent<R35TileLod>();lod.shell=skin;lod.eye=cam;ledger.Add("morph "+m.name+" missed="+misses+" max vertical correction m="+maximum);
    }
    static void Capture(Camera cam,int w,int h,string file){
        var rt=new RenderTexture(w,h,24);rt.Create();var old=cam.targetTexture;var prev=RenderTexture.active;cam.targetTexture=rt;
        var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
        RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Root,"Renders/"+file+".png"),tex.EncodeToPNG());
        ledger.Add(file+" EditorStats drawCalls="+UnityStats.drawCalls+" setpass="+UnityStats.setPassCalls+" tris="+UnityStats.triangles);
        RenderTexture.active=prev;cam.targetTexture=old;rt.Release();UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
    }
    static void Shots(Camera source,string label){
        var cam=new GameObject("Inspection").AddComponent<Camera>();cam.CopyFrom(source);
        var aux=cam.GetUniversalAdditionalCameraData();aux.renderPostProcessing=source.GetUniversalAdditionalCameraData().renderPostProcessing;
        var views=new (string,Vector3,Vector3,float)[]{("san",new(0,1.65f,-40),new(0,14.1f,30),29),("cheo",new(13,1.65f,-5),new(0,8.5f,22),33),("hien",new(-2.1f,5.28f,16.8f),new(.65f,8.85f,22.9f),24),("cua",new(-.9f,5.28f,20.3f),new(.55f,6.34f,24.6f),25),("goc",new(-29.6f,16,8.5f),new(-27.8f,15.8f,16.2f),35),("go",new(-1,9.56f,15.95f),new(-3.01f,10.85f,18.6f),33)};
        var lods=UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None);
        foreach(var s in views){cam.transform.position=s.Item2;cam.transform.LookAt(s.Item3);
            foreach(var lod in lods)ledger.Add(s.Item1+" "+lod.name+" distance="+lod.Apply(s.Item2)+" seat="+lod.shell.GetBlendShapeWeight(0)+" enabled="+lod.shell.enabled);
            foreach(bool vert in new[]{false,true}){int w=vert?504:896,h=vert?896:504;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/s.Item4/(vert?1:cam.aspect))*Mathf.Rad2Deg;
                Capture(cam,w,h,"Unity_"+label+"_"+s.Item1+(vert?"_port":"_land"));}
            if(s.Item1=="goc"&&lods.Length>0){cam.aspect=16f/9;cam.fieldOfView=2*Mathf.Atan(18f/35/cam.aspect)*Mathf.Rad2Deg;
                foreach(int weight in new[]{0,50,100,101}){foreach(var l in lods){l.shell.enabled=weight<=100;l.shell.SetBlendShapeWeight(0,Mathf.Min(weight,100));}Capture(cam,896,504,"LOD_"+weight);}}
        }
        foreach(var l in lods)l.Apply(source.transform.position);
        UnityEngine.Object.DestroyImmediate(cam.gameObject);
    }
    public static void Run(){
        var scene=EditorSceneManager.OpenScene("Assets/R34/Experience.unity");var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        Shots(app.view,"R31");Directory.CreateDirectory(Dir);AssetDatabase.Refresh();Textures();var mats=new Dictionary<string,Material>();var meshes=Meshes();
        var hall=scene.GetRootGameObjects().Single(g=>g.name.Contains("Dai Hung Bao Dien"));var old=hall.GetComponentsInChildren<MeshRenderer>();var coll=UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
        foreach(var mr in old){mr.enabled=false;var group=mr.GetComponent<LODGroup>();if(group)group.enabled=false;}
        var active=new GameObject("R35 exterior");foreach(var kv in meshes){
            string key=kv.Key.Split(new[]{"__"},StringSplitOptions.None)[1];if(!mats.ContainsKey(key))mats[key]=Finish(key);
            var ob=new GameObject(kv.Key);ob.transform.SetParent(active.transform,false);
            if(kv.Key.StartsWith("TileNear")){var tier=kv.Key.Contains("LOWER")?"Low":kv.Key.Contains("MIDDLE")?"Mid":"Top";Morph(ob,kv.Value,meshes["Roof"+tier+"__Tile"],mats[key],app.view);}
            else {ob.AddComponent<MeshFilter>().sharedMesh=kv.Value;ob.AddComponent<MeshRenderer>().sharedMaterial=mats[key];}
        }
        // UVs belong to a new render mesh. The R29 tread collider and R32 proxy keep their original references.
        var route=GameObject.Find("R29 measured route");
        int stoneId=0;
        foreach(var mr in route.GetComponentsInChildren<MeshRenderer>()){
            if(!mr.enabled)continue;var mf=mr.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
            var original=mf.sharedMesh;var src=original.vertices;var sub=new List<List<int>>();var materials=new List<Material>();
            var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();
            for(int j=0;j<original.subMeshCount;j++){
                var ids=new List<int>();sub.Add(ids);var indices=original.GetTriangles(j);
                for(int i=0;i<indices.Length;i+=3){var normal=Vector3.Cross(src[indices[i+1]]-src[indices[i]],src[indices[i+2]]-src[indices[i]]).normalized;
                    for(int k=0;k<3;k++){var p=src[indices[i+k]];var g=mf.transform.TransformPoint(p);ids.Add(v.Count);v.Add(p);n.Add(normal);
                        uv.Add(Mathf.Abs(normal.y)>.55f?new(g.x/2.8f,g.z/4.2f):Mathf.Abs(normal.x)>.55f?new(g.z/2.8f,g.y/4.2f):new(g.x/2.8f,g.y/4.2f));}}
                var mat=mats["Stone"];
                if(original.subMeshCount==4){var step=new Material(mat);step.color=mat.color*new[]{.89f,.98f,1.05f,1.12f}[j];AssetDatabase.CreateAsset(step,Dir+"Nosing"+j+".mat");mat=step;}materials.Add(mat);
            }
            var m=new Mesh{name=original.name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.subMeshCount=sub.Count;for(int j=0;j<sub.Count;j++)m.SetTriangles(sub[j],j);
            m.RecalculateTangents();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+"Paving"+(stoneId++)+".asset");mf.sharedMesh=m;mr.sharedMaterials=materials.ToArray();
        }

        ledger.Add("colliders before="+coll.Length+" after="+UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length+" | groups="+meshes.Count+" tris="+meshes.Values.Sum(m=>m.triangles.Length/3)+" mesh Editor bytes="+meshes.Values.Sum(m=>Profiler.GetRuntimeMemorySizeLong(m))+" textures Editor bytes="+mats.Values.SelectMany(m=>m.GetTexturePropertyNames().Select(n=>m.GetTexture(n))).Where(t=>t).Distinct().Sum(t=>Profiler.GetRuntimeMemorySizeLong(t)));
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene,Dir+"Exterior.unity");Shots(app.view,"R35");        // Unsaved proof after scene serialization. Use the archived motor and the real colliders.
        var cc=app.actor.GetComponent<CharacterController>();cc.enabled=false;app.actor.transform.position=new Vector3(0,.05f,-40);cc.enabled=true;
        var stair=cc.GetComponent<R32Stairs>();stair.Select(stair.method);Physics.IgnoreLayerCollision(cc.gameObject.layer,12,true);Physics.SyncTransforms();var motor=new LocalMotor(cc);
        foreach(var leg in new[]{(Vector2.up,1220),(Vector2.down,1220)}){
            motor.SetIntent(leg.Item1,0);float maxY=-100;for(int i=0;i<leg.Item2;i++){motor.Tick(1f/60);maxY=Mathf.Max(maxY,cc.transform.position.y);if(i%240==0)ledger.Add("walk step="+i+" position="+cc.transform.position.ToString("F3"));}
            ledger.Add("walk leg="+leg.Item1+" endpoint="+cc.transform.position.ToString("F3")+" max height="+maxY);motor.HardStop();
        }

File.WriteAllLines(Path.Combine(Root,"Reports/unity.txt"),ledger);
    }
}




