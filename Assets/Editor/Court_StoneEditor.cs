using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
public static partial class StoneEditor {
    static Texture2D Map(string role,bool bump,bool low=false){
        var k=role+(bump?"Normal":"");string path=Dir+(low?"Distant ":"")+k+".png";File.Copy(Path.Combine(Root,"Models/"+(low?"Distant ":"")+k+".png"),path,true);AssetDatabase.ImportAsset(path);
        var im=(TextureImporter)AssetImporter.GetAtPath(path);im.sRGBTexture=!bump;im.textureType=bump?TextureImporterType.NormalMap:TextureImporterType.Default;im.alphaSource=bump?TextureImporterAlphaSource.None:TextureImporterAlphaSource.FromInput;im.alphaIsTransparency=false;
        im.npotScale=role=="Face"?TextureImporterNPOTScale.ToNearest:TextureImporterNPOTScale.None;im.wrapMode=role=="Flight"||role=="Face"?TextureWrapMode.Clamp:TextureWrapMode.Repeat;im.anisoLevel=6;im.filterMode=FilterMode.Trilinear;im.mipmapEnabled=true;im.maxTextureSize=low?(role=="Flight"?512:256):(role=="Face"?1024:4096);
        var a=im.GetPlatformTextureSettings("Android");a.overridden=true;a.name="Android";a.maxTextureSize=low?(role=="Flight"?512:256):(role=="Face"?1024:4096);a.format=TextureImporterFormat.ASTC_6x6;im.SetPlatformTextureSettings(a);im.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Texture2D Lookup(string key,bool contact){
        string path=Dir+key+".png";File.Copy(Path.Combine(Root,"Models/"+key+".png"),path,true);AssetDatabase.ImportAsset(path);
        var im=(TextureImporter)AssetImporter.GetAtPath(path);im.sRGBTexture=false;im.npotScale=contact?TextureImporterNPOTScale.ToNearest:TextureImporterNPOTScale.None;im.wrapMode=contact?TextureWrapMode.Clamp:TextureWrapMode.Repeat;im.mipmapEnabled=true;im.anisoLevel=4;
        var a=im.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.format=TextureImporterFormat.ASTC_6x6;im.SetPlatformTextureSettings(a);im.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Dictionary<string,Material> Finishes(){
        var roles=new Dictionary<string,Material>();var micro=Lookup("Mineral",false);var contact=Lookup("PorchContact",true);
        var shader=Shader.Find("VanTu/MP1/Worked stone");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("stone shader");
        foreach(string kind in new[]{"Flight","Pavement","Face","Trim"}){
            var col=Map(kind,false);var normal=Map(kind,true);
            int n=kind=="Flight"?4:1;
            for(int i=0;i<n;i++){
                var mat=new Material(shader);string id=n==4?kind+i:kind;
                mat.name=id;mat.SetTexture("_Mineral",micro);
                var metric=kind=="Flight"?new Vector2(18,19.2f):kind=="Pavement"?new Vector2(6.4f,5.2f):kind=="Face"?new Vector2(4.16f,1.88f):new Vector2(2.8f,2.8f);
                mat.SetTextureScale("_Mineral",metric/.52f);if(kind=="Pavement"){mat.SetTexture("_Contact",contact);mat.EnableKeyword("_PORCH_CONTACT");}
                mat.SetTexture("_BaseMap",col);mat.SetTexture("_BumpMap",normal);mat.SetFloat("_BumpScale",.88f);mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_SmoothnessTextureChannel",1);mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");mat.SetFloat("_Smoothness",1);mat.SetFloat("_Metallic",0);
                float shade=n==4?new[]{.89f,.98f,1.05f,1.12f}[i]:1;mat.color=new Color(shade,shade,shade,1);AssetDatabase.CreateAsset(mat,Dir+id+".mat");roles[id]=mat;
            }
        }return roles;
    }
    // Disconnected quarry blocks in the two original R36 batches get independent dressed margins.
    static Bounds[] Components(Vector3[] pos,List<int[]> subs){
        var parent=Enumerable.Range(0,pos.Length).ToArray();int Find(int v){while(parent[v]!=v){parent[v]=parent[parent[v]];v=parent[v];}return v;}
        void Join(int a,int b){parent[Find(b)]=Find(a);}
        var locations=new Dictionary<Vector3,int>();for(int i=0;i<pos.Length;i++){if(locations.TryGetValue(pos[i],out int previous))Join(i,previous);else locations[pos[i]]=i;}
        foreach(var ix in subs)for(int i=0;i<ix.Length;i+=3){Join(ix[i],ix[i+1]);Join(ix[i],ix[i+2]);}
        var boxes=new Dictionary<int,Bounds>();for(int i=0;i<pos.Length;i++){int id=Find(i);if(!boxes.TryGetValue(id,out var box))box=new Bounds(pos[i],Vector3.zero);box.Encapsulate(pos[i]);boxes[id]=box;}
        return Enumerable.Range(0,pos.Length).Select(i=>boxes[Find(i)]).ToArray();
    }
    static string Role(string name,int sub,Vector3 n,Bounds box){
        if(name=="R28 A | dressed stone"&&Mathf.Abs(n.x)<.38f&&n.y>=-.03f&&n.z<.1f)return "Flight"+sub;
        bool floor=name=="MAIN_PLINTH"||name=="Porch floor band"||name.Contains("flush approach")||name.Contains("threshold transition");
        if(floor&&n.y>.75f)return "Pavement";
        if(name.StartsWith("Stonework_")&&box.size.y>.7f&&box.size.y<1.02f&&Mathf.Abs(n.y)<.18f&&(Mathf.Abs(n.x)>.97f||Mathf.Abs(n.z)>.97f))return "Face";
        return "Trim";
    }
    static Vector2 MapUV(string role,string name,Vector3 p,Vector3 n,Bounds b){
        if(role.StartsWith("Flight"))return new Vector2((p.x+9)/18,(p.z-.84f+p.y+.18f)/19.2f);
        if(role=="Pavement")return new Vector2((p.x+.80f)/6.4f,(p.z-16)/5.2f);
        bool side=Mathf.Abs(n.x)>Mathf.Abs(n.z);float q=side?p.z:p.x;
        if(role=="Face"){
            float width=side?b.size.z:b.size.x;if(width<.2f)return new Vector2(.12f+p.y*.12f,.33f+q*.003f);
            float s=(q-(side?b.min.z:b.min.x))/width,t=(p.y-b.min.y)/b.size.y;
            int id=Math.Abs(Mathf.RoundToInt(b.center.x*137+b.center.y*159+b.center.z*49))%4;
            return new Vector2((id%2+.006f+.988f*Mathf.Clamp01(s))*.5f,(id/2+.01f+.98f*Mathf.Clamp01(t))*.5f);
        }
        if(Mathf.Abs(n.y)>.70f)return new Vector2(p.x,p.z)/2.8f;
        return new Vector2(q,p.y)/2.8f;
    }
    static bool Target(MeshRenderer mr){
        if(!mr.enabled||!mr.transform.parent)return false;string p=mr.transform.parent.name;
        return (p=="R29 measured route"||p=="R35 exterior"||p=="R36 exterior workshop")&&mr.sharedMaterials.All(m=>m&&new[]{"Stone","Ashlar","Granite","Nosing0","Nosing1","Nosing2","Nosing3"}.Contains(m.name));
    }
    static void Write3(BinaryWriter w,Vector3 v){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
    static void Refinish(MeshRenderer mr,int serial,Dictionary<string,Material> library,BinaryWriter wr,List<string> rows){
        var mf=mr.GetComponent<MeshFilter>();var original=mf.sharedMesh;using var snap=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(original);var data=snap[0];
        using var nv=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);using var nn=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);data.GetVertices(nv);data.GetNormals(nn);
        var pos=nv.ToArray();var normals=nn.ToArray();var world=pos.Select(mr.transform.TransformPoint).ToArray();var nm=mr.localToWorldMatrix.inverse.transpose;var subs=new List<int[]>();
        for(int j=0;j<data.subMeshCount;j++){using var buf=new NativeArray<int>(data.GetSubMesh(j).indexCount,Allocator.Temp);data.GetIndices(buf,j,true);subs.Add(buf.ToArray());}
        var bounds=Components(world,subs);var vv=new List<Vector3>();var ns=new List<Vector3>();var uv=new List<Vector2>();var srcIds=new List<int>();var groups=new Dictionary<string,List<int>>();var cache=new Dictionary<(Vector3,Vector3,Vector2),int>();int repaired=0;int faceCount=0;
        for(int j=0;j<subs.Count;j++){
            var ids=subs[j];for(int k=0;k<ids.Length;k+=3){
                int a=ids[k],b=ids[k+1],c=ids[k+2];var n=Vector3.Cross(world[b]-world[a],world[c]-world[a]).normalized;
                var role=Role(mr.name,j,n,bounds[a]);var un=new[]{a,b,c}.Select(i=>MapUV(role,mr.name,world[i],n,bounds[a])).ToArray();
                var s=un[1]-un[0];var t=un[2]-un[0];if(Mathf.Abs(s.x*t.y-s.y*t.x)<1e-11f){
                    role="Trim";Vector3 u=Vector3.Cross(n,Mathf.Abs(n.y)<.8f?Vector3.up:Vector3.right).normalized;var v=Vector3.Cross(n,u);
                    for(int l=0;l<3;l++){var p=world[ids[k+l]];un[l]=new Vector2(Vector3.Dot(u,p),Vector3.Dot(v,p))/2.8f;}repaired++;
                }
                if(!groups.TryGetValue(role,out var group))groups[role]=group=new List<int>();
                for(int l=0;l<3;l++){int i=ids[k+l];var key=(pos[i],normals[i],un[l]);if(!cache.TryGetValue(key,out int id)){id=vv.Count;cache.Add(key,id);vv.Add(pos[i]);ns.Add(normals[i]);uv.Add(un[l]);srcIds.Add(i);}group.Add(id);
                    if(vv[id]!=pos[i]||ns[id]!=normals[i])throw new Exception("corner changed");}faceCount++;
            }
        }
        var mesh=new Mesh{name="Dressed "+original.name,indexFormat=vv.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(vv);mesh.SetNormals(ns);mesh.SetUVs(0,uv);mesh.subMeshCount=groups.Count;int sub=0;foreach(var g in groups)mesh.SetTriangles(g.Value,sub++);
        mesh.RecalculateTangents();mesh.RecalculateBounds();if(mesh.tangents.Any(v=>!float.IsFinite(v.x+v.y+v.z+v.w))||(mesh.bounds.center-original.bounds.center).magnitude>.001f)throw new Exception(mr.name+" mesh gate");
        wr.Write(mr.name);wr.Write(vv.Count);for(int i=0;i<vv.Count;i++){Write3(wr,world[srcIds[i]]);Write3(wr,nm.MultiplyVector(ns[i]).normalized);wr.Write(uv[i].x);wr.Write(uv[i].y);}
        wr.Write(groups.Count);foreach(var g in groups){wr.Write(g.Key);wr.Write(g.Value.Count);foreach(int i in g.Value)wr.Write(i);}
        AssetDatabase.CreateAsset(mesh,Dir+"Surface"+serial+".asset");mf.sharedMesh=mesh;mr.sharedMaterials=groups.Keys.Select(k=>library[k]).ToArray();
        rows.Add($"{mr.name},{original.name},{mesh.name},{faceCount},{pos.Length},{vv.Count},{string.Join("|",groups.Keys)},{repaired}");
    }
    public static void Prepare(){
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var scene=EditorSceneManager.OpenScene(Base);var mats=Finishes();var rows=new List<string>{"renderer,oldmesh,newmesh,triangles,oldverts,newverts,sets,remapped_uv"};
        var list=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(Target).OrderBy(m=>m.name,StringComparer.Ordinal).ToArray();
        if(list.Length<18||!list.Any(m=>m.name=="R28 A | dressed stone"))throw new Exception("route missing");
        using(var wr=new BinaryWriter(File.Create(Path.Combine(Root,"Models/surfaces.bin")))){wr.Write(list.Length);for(int i=0;i<list.Length;i++)Refinish(list[i],i,mats,wr,rows);}
        var ids=mats.Keys.OrderBy(k=>k,StringComparer.Ordinal).ToArray();var low=new Dictionary<string,Material>();var maps=new Dictionary<string,Texture2D>();
        foreach(string id in ids){
            string role=id.StartsWith("Flight")?"Flight":id;if(!maps.ContainsKey(role)){maps[role]=Map(role,false,true);maps[role+"Normal"]=Map(role,true,true);}
            var mat=new Material(mats[id]);mat.SetTexture("_BaseMap",maps[role]);mat.SetTexture("_BumpMap",maps[role+"Normal"]);AssetDatabase.CreateAsset(mat,Dir+"Distant "+id+".mat");low[id]=mat;
        }
        Directory.CreateDirectory(Dir+"Resources");AssetDatabase.Refresh();var palette=ScriptableObject.CreateInstance<StonePalette>();palette.finishes=ids.Select(k=>mats[k]).ToArray();string asset=Dir+"Resources/StoneCourtDetail.asset";AssetDatabase.CreateAsset(palette,asset);
        var root=new GameObject("MP1 | stone finish residency");var manager=root.AddComponent<StoneFinishStream>();manager.eye=UnityEngine.Object.FindAnyObjectByType<VanTu.UX00R02B.UXApp>().view.transform;
        manager.surfaces=list.Select(m=>{var ix=m.sharedMaterials.Select(v=>Array.FindIndex(ids,k=>mats[k]==v)).ToArray();var fallback=ix.Select(i=>low[ids[i]]).ToArray();m.sharedMaterials=fallback;return new StoneFinishStream.Surface{target=m,low=fallback,highIndices=ix};}).ToArray();
        File.WriteAllLines(Path.Combine(Root,"Reports/changes.csv"),rows);EditorSceneManager.SaveScene(scene,Main);AssetDatabase.SaveAssets();
        var mainDeps=AssetDatabase.GetDependencies(Main,true);if(mainDeps.Contains(asset)||ids.Any(id=>mainDeps.Contains(Dir+id+".mat")))throw new Exception("detailed stone loaded by scene");File.WriteAllLines(Path.Combine(Root,"Reports/main-deps.txt"),mainDeps);File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),mainDeps.Union(AssetDatabase.GetDependencies(asset,true)).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)));
    }
    public static void Build(){
        var t=NamedBuildTarget.Android;var paths=new[]{Main,East,Pond};EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.Android.bundleVersionCode=7;PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=paths,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Stone_ARM64.apk")}).summary;
        File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded)throw new Exception("APK build");
    }
}
