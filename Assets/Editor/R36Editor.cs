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

public static class R36Editor {
    static string Root=>Environment.GetEnvironmentVariable("R36_ROOT");
    const string Dir="Assets/R36/";
    static List<string> ledger=new List<string>();
    static Dictionary<string,Mesh> Meshes(){
        var result=new Dictionary<string,Mesh>();using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules/exterior.meshbin")));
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
        RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Root,"Renders/"+file+".png"),tex.EncodeToPNG());
        ledger.Add(file+" EditorStats drawCalls="+UnityStats.drawCalls+" setpass="+UnityStats.setPassCalls+" tris="+UnityStats.triangles);
        RenderTexture.active=prev;cam.targetTexture=old;rt.Release();UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
    }
    static void Shots(Camera source,string label){
        var cam=new GameObject("Inspection").AddComponent<Camera>();cam.CopyFrom(source);
        var aux=cam.GetUniversalAdditionalCameraData();aux.renderPostProcessing=source.GetUniversalAdditionalCameraData().renderPostProcessing;
        var views=new (string,Vector3,Vector3,float)[]{("san",new Vector3(0.00000f,1.65000f,-40.00000f),new Vector3(0.00000f,14.10000f,30.00000f),29),("cheo",new Vector3(13.00000f,1.65000f,-5.00000f),new Vector3(0.00000f,8.50000f,22.00000f),33),("hien",new Vector3(-2.10000f,5.28000f,16.80000f),new Vector3(0.65000f,8.85000f,22.90000f),24),("cua",new Vector3(-0.90000f,5.28000f,20.30000f),new Vector3(0.55000f,6.34000f,24.60000f),25),("goc",new Vector3(-29.60000f,16.00000f,8.50000f),new Vector3(-27.80000f,15.80000f,16.20000f),35),("go",new Vector3(-1.00000f,9.56000f,15.95000f),new Vector3(-3.01000f,10.85000f,18.60000f),33),("tay",new Vector3(-44.00000f,1.65000f,20.00000f),new Vector3(-23.00000f,8.40000f,34.00000f),28),("dong",new Vector3(45.00000f,1.65000f,32.00000f),new Vector3(24.00000f,8.00000f,36.00000f),28),("hoigoc",new Vector3(39.00000f,1.65000f,71.00000f),new Vector3(11.00000f,10.00000f,44.00000f),29),("hau",new Vector3(0.00000f,1.65000f,83.00000f),new Vector3(0.00000f,10.40000f,44.00000f),29)};
        var lods=UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None);
        foreach(var s in views){cam.transform.position=s.Item2;cam.transform.LookAt(s.Item3);
            foreach(var lod in lods)ledger.Add(s.Item1+" "+lod.name+" distance="+lod.Apply(s.Item2)+" seat="+lod.shell.GetBlendShapeWeight(0)+" enabled="+lod.shell.enabled);
            foreach(bool vert in new[]{false,true}){int w=vert?504:896,h=vert?896:504;cam.aspect=(float)w/h;cam.fieldOfView=2*Mathf.Atan(18f/s.Item4/(vert?1:cam.aspect))*Mathf.Rad2Deg;
                Capture(cam,w,h,"Unity_"+label+"_"+s.Item1+(vert?"_port":"_land"));}
            if(label=="R36"&&s.Item1=="goc"&&lods.Length>0){cam.aspect=16f/9;cam.fieldOfView=2*Mathf.Atan(18f/35/cam.aspect)*Mathf.Rad2Deg;
                foreach(int weight in new[]{0,50,100,101}){foreach(var l in lods){l.shell.enabled=weight<=100;l.shell.SetBlendShapeWeight(0,Mathf.Min(weight,100));}Capture(cam,896,504,"LOD_"+weight);}}
        }
        foreach(var l in lods)l.Apply(source.transform.position);
        UnityEngine.Object.DestroyImmediate(cam.gameObject);
    }
    static Material Finish(string key){
        var defs=new Dictionary<string,(string,Vector3)>{
        {"Timber",("Wood",new(1.28f,1.16f,1.02f))},{"Redwood",("Redwood",new(1.55f,1.21f,1.10f))},{"Honey",("Honey",new(1.34f,1.17f,.98f))},{"Deepwood",("Wood",new(.47f,.41f,.36f))},{"Lime",("Plaster",new(1.76f,1.61f,1.37f))},{"Granite",("Stone",new(.81f,.80f,.76f))},{"Ashlar",("Stone",new(1.12f,1.09f,1.02f))},{"Bronze",("Bronze",new(1.12f,1.05f,.91f))},{"Brass",("Bronze",new(1.70f,1.42f,1.01f))},{"Terra",("Burnt",new(1.38f,1.18f,1f))},{"Oxide",("Coping",new(1.32f,1.03f,.79f))},{"Crest",("Coping",new(1.78f,1.63f,1.37f))}};
        var (source,ratio)=defs[key];var mat=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/R35/"+source+".mat"));var c=mat.GetColor("_BaseColor");
        mat.SetColor("_BaseColor",new Color(c.r*Mathf.Pow(ratio.x,1/2.2f),c.g*Mathf.Pow(ratio.y,1/2.2f),c.b*Mathf.Pow(ratio.z,1/2.2f)));
        if(source=="Wood"||source=="Honey"||source=="Redwood") {mat.SetFloat("_EnvironmentReflections",0);mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");}
        AssetDatabase.CreateAsset(mat,Dir+key+".mat");return mat;
    }
    static Mesh Compact(Mesh src){
        var v=src.vertices;var n=src.normals;var uv=src.uv;var dp=new Vector3[v.Length];var dn=new Vector3[v.Length];var dt=new Vector3[v.Length];src.GetBlendShapeFrameVertices(0,0,dp,dn,dt);
        var vv=new List<Vector3>();var nn=new List<Vector3>();var tt=new List<Vector2>();var dd=new List<Vector3>();var destNormal=new List<Vector3>();var remap=new int[v.Length];
        var buckets=new Dictionary<(Vector3,Vector2),List<int>>();
        for(int i=0;i<v.Length;i++){var key=(v[i],uv[i]);if(!buckets.TryGetValue(key,out var bucket)){bucket=new List<int>();buckets.Add(key,bucket);}
            int to=-1;foreach(int j in bucket)if(Vector3.Dot(n[i],nn[j].normalized)>.965f && (dp[i]-dd[j]).sqrMagnitude<1e-10f){to=j;break;}
            if(to<0){to=vv.Count;bucket.Add(to);vv.Add(v[i]);nn.Add(n[i]);tt.Add(uv[i]);dd.Add(dp[i]);destNormal.Add(n[i]+dn[i]);}
            else{nn[to]+=n[i];destNormal[to]+=n[i]+dn[i];}remap[i]=to;}
        var normal=nn.Select(q=>q.normalized).ToArray();var mesh=new Mesh{name=src.name+" welded",indexFormat=vv.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(vv);mesh.normals=normal;mesh.SetUVs(0,tt);mesh.triangles=src.triangles.Select(i=>remap[i]).ToArray();
        mesh.bindposes=src.bindposes;mesh.boneWeights=Enumerable.Repeat(new BoneWeight{boneIndex0=0,weight0=1},vv.Count).ToArray();
        mesh.AddBlendShapeFrame("Bed",100,dd.ToArray(),destNormal.Select((q,i)=>q.normalized-normal[i]).ToArray(),null);mesh.RecalculateTangents();mesh.RecalculateBounds();
        ledger.Add("near "+src.name+" vertices "+v.Length+" -> "+vv.Count+" triangles "+mesh.triangles.Length/3+" position/UV keys exact");AssetDatabase.CreateAsset(mesh,Dir+src.name+"_seated.asset");return mesh;
    }
    static void RoofMaps(Material mat){
        foreach(string t in new[]{"Color","Normal"}){string path=Dir+"Roof"+t+".png";File.Copy(Path.Combine(Root,"Modules/Roof"+t+".png"),path,true);AssetDatabase.ImportAsset(path);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=t=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=t=="Color";imp.mipmapEnabled=true;imp.anisoLevel=4;
            var a=imp.GetPlatformTextureSettings("Android");a.overridden=true;a.name="Android";a.format=TextureImporterFormat.ASTC_6x6;imp.SetPlatformTextureSettings(a);imp.SaveAndReimport();mat.SetTexture(t=="Color"?"_BaseMap":"_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));}
    }
    public static void Run(){
        var sc=EditorSceneManager.OpenScene("Assets/R35/Exterior.unity");var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
        Shots(app.view,"R35");Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var art=new GameObject("R36 exterior workshop");
        var meshes=Meshes();var mats=new Dictionary<string,Material>();
        foreach(var kv in meshes){var key=kv.Key.Split(new[]{"__"},StringSplitOptions.None)[1];if(!mats.ContainsKey(key))mats[key]=Finish(key);var g=new GameObject(kv.Key);g.transform.SetParent(art.transform,false);g.AddComponent<MeshFilter>().sharedMesh=kv.Value;var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=mats[key];
            if(key=="Terra"){
                var group=g.AddComponent<LODGroup>();group.fadeMode=LODFadeMode.CrossFade;group.animateCrossFading=false;
                var l=new LOD(.42f,new Renderer[]{renderer});l.fadeTransitionWidth=.42f;group.SetLODs(new[]{l});group.RecalculateBounds();group.size=kv.Key.StartsWith("Lower")?14f:kv.Key.StartsWith("Middle")?12f:10.5f;
            }}
        var field=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/R35/Tile.mat"));RoofMaps(field);AssetDatabase.CreateAsset(field,Dir+"Roof field.mat");
        var coping=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/R35/Coping.mat"));var c0=coping.GetColor("_BaseColor");coping.SetColor("_BaseColor",new Color(c0.r*1.38f,c0.g*1.32f,c0.b*1.17f));AssetDatabase.CreateAsset(coping,Dir+"Bed mineral.mat");
        var core=GameObject.Find("R35 exterior");foreach(var mr in core.GetComponentsInChildren<Renderer>(true)){
            if(mr.name.EndsWith("__Coping"))mr.sharedMaterial=coping;
            if(mr.name.EndsWith("__Tile"))mr.sharedMaterial=field;
            if(mr is SkinnedMeshRenderer sk){sk.sharedMesh=Compact(sk.sharedMesh);sk.localBounds=sk.sharedMesh.bounds;}
            if(mr.sharedMaterial && new[]{"Wood","Redwood","Honey"}.Contains(mr.sharedMaterial.name)){
                var key="Core "+mr.sharedMaterial.name;if(!mats.ContainsKey(key)){var mat=new Material(mr.sharedMaterial);
                mat.SetFloat("_EnvironmentReflections",0);mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");AssetDatabase.CreateAsset(mat,Dir+key+".mat");mats[key]=mat;}mr.sharedMaterial=mats[key];}
        }
        R36Receiver.Install(core,Root);
        var merged=R36StaticBatch.Fold(art);
        var artMeshes=core.GetComponentsInChildren<MeshFilter>(true).Select(m=>m.sharedMesh).Concat(core.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(m=>m.sharedMesh)).Concat(art.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh)).Where(m=>m).Distinct().ToArray();
        var rs=core.GetComponentsInChildren<Renderer>(true).Concat(art.GetComponentsInChildren<Renderer>(true)).ToArray();var tex=rs.SelectMany(m=>m.sharedMaterials).Where(m=>m).SelectMany(m=>m.GetTexturePropertyNames().Select(p=>m.GetTexture(p))).Where(t=>t).Distinct().ToArray();
        ledger.Add("hall renderers="+rs.Length+" mesh triangles="+artMeshes.Sum(m=>m.triangles.Length/3)+" verts="+artMeshes.Sum(m=>m.vertexCount)+" mesh bytes="+artMeshes.Sum(m=>Profiler.GetRuntimeMemorySizeLong(m))+" texture bytes="+tex.Sum(t=>Profiler.GetRuntimeMemorySizeLong(t)));
        ledger.Add("lighting space="+QualitySettings.activeColorSpace+" ambient="+RenderSettings.ambientMode+" color="+RenderSettings.ambientLight+" shadowBias="+RenderSettings.sun.shadowBias+" normalBias="+RenderSettings.sun.shadowNormalBias+" exposure/post="+app.view.GetUniversalAdditionalCameraData().renderPostProcessing);
        foreach(var m in merged){m.UploadMeshData(true);EditorUtility.SetDirty(m);}ledger.Add("static batches released CPU copy="+merged.Count);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(sc,Dir+"Exterior.unity");Shots(app.view,"R36");File.WriteAllLines(Path.Combine(Root,"Reports/unity.txt"),ledger);
        var cc=app.actor.GetComponent<CharacterController>();cc.enabled=false;app.actor.transform.position=new Vector3(0,.05f,-40);cc.enabled=true;var stair=cc.GetComponent<R32Stairs>();stair.Select(stair.method);Physics.IgnoreLayerCollision(cc.gameObject.layer,12,true);Physics.SyncTransforms();var motor=new LocalMotor(cc);
        foreach(var dir in new[]{Vector2.up,Vector2.down}){motor.SetIntent(dir,0);for(int i=0;i<1220;i++)motor.Tick(1f/60);ledger.Add("walk "+dir+" -> "+cc.transform.position.ToString("F3"));motor.HardStop();}
        File.WriteAllLines(Path.Combine(Root,"Reports/unity.txt"),ledger);
    }
}


