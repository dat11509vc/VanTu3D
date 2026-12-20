using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Profiling;
using VanTu.UX00R02B;

public static class CourseEditor {
    const string Dir="Assets/RoofCourses/";
    static string Root=>CourseViews.Root;
    static readonly List<string> qa=new();
    static Texture2D Map(string name,bool linear=false,bool normal=false) {
        string path=Dir+name+".png";File.Copy(Path.Combine(Root,"Models/"+name+".png"),path,true);AssetDatabase.ImportAsset(path);
        var im=(TextureImporter)AssetImporter.GetAtPath(path);im.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;im.sRGBTexture=!linear&&!normal;im.mipmapEnabled=true;im.npotScale=TextureImporterNPOTScale.None;im.wrapMode=TextureWrapMode.Repeat;im.anisoLevel=4;
        var a=im.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.format=TextureImporterFormat.ASTC_6x6;im.SetPlatformTextureSettings(a);im.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static void Shell(MeshFilter mf,Material tile,Material deck,float w,float h) {
        var m=mf.sharedMesh;var v=m.vertices;var normal=m.normals;var uv=m.uv;var old=m.triangles;var pts=new List<Vector3>();var ns=new List<Vector3>();var st=new List<Vector2>();var map=new Dictionary<(int,int),int>();var faces=new[]{new List<int>(),new List<int>()};
        for(int i=0;i<old.Length;i+=3){
            int a=old[i],b=old[i+1],c=old[i+2];var norm=Vector3.Cross(v[b]-v[a],v[c]-v[a]).normalized;var center=(v[a]+v[b]+v[c])/3;bool wood=norm.y<.05f;bool end=w-Mathf.Abs(center.x)<h-Mathf.Abs(center.z-34);
            bool edge=wood&&Mathf.Abs(norm.y)<.05f;if(edge)end=Mathf.Abs(norm.x)>Mathf.Abs(norm.z);
            foreach(int vi in new[]{a,b,c}){
                var key=(vi,wood?(end?1:2)+(edge?2:0):0);
                if(!map.TryGetValue(key,out int k)){k=pts.Count;map[key]=k;pts.Add(v[vi]);ns.Add(normal[vi]);st.Add(!wood?uv[vi]:new Vector2((edge?v[vi].y:end?v[vi].x:v[vi].z)/1.04f,(end?v[vi].z:v[vi].x)/4.7f));}
                faces[wood?1:0].Add(k);if(pts[k]!=v[vi])throw new Exception("Shell vertex changed");
            }
        }
        int invalid=0;foreach(var tris in faces)for(int i=0;i<tris.Count;i+=3){var u=st[tris[i+1]]-st[tris[i]];var v2=st[tris[i+2]]-st[tris[i]];if(Mathf.Abs(u.x*v2.y-u.y*v2.x)<1e-11f)invalid++;}
        if(invalid>0)throw new Exception(m.name+" collapsed UV "+invalid);
        if(faces.Any(t=>t.Count==0)||faces.Sum(t=>t.Count)!=old.Length)throw new Exception("Shell partition");
        var mm=new Mesh{name=m.name+" | timber lining"};mm.SetVertices(pts);mm.SetNormals(ns);mm.SetUVs(0,st);mm.subMeshCount=2;for(int i=0;i<2;i++)mm.SetTriangles(faces[i],i);mm.RecalculateTangents();mm.RecalculateBounds();mm.UploadMeshData(true);AssetDatabase.CreateAsset(mm,Dir+mf.name+".asset");mf.sharedMesh=mm;mf.GetComponent<MeshRenderer>().sharedMaterials=new[]{tile,deck};qa.Add($"shell {mf.name} top={faces[0].Count/3} lining_and_edge={faces[1].Count/3} changed_positions=0");
    }
    // All source indices and winding survive partitioning. Merge only matching position, UV, normal and bed projection.
    static IEnumerable<MeshRenderer> Patches(R35TileLod lod,Transform owner,Material tile){
        var original=lod.shell;var m=original.sharedMesh;var v=m.vertices;var n=m.normals;var uv=m.uv;var indices=m.triangles;var delta=new Vector3[v.Length];var dn=new Vector3[v.Length];m.GetBlendShapeFrameVertices(0,0,delta,dn,new Vector3[v.Length]);
        var centres=new Dictionary<Vector3,List<Vector3>>();for(int i=0;i<v.Length;i++){if(!centres.TryGetValue(v[i],out var list))centres[v[i]]=list=new List<Vector3>();if(!list.Contains(n[i]))list.Add(n[i]);}
        var groups=new Dictionary<(int,int),List<int>>();for(int i=0;i<indices.Length;i+=3){var center=(v[indices[i]]+v[indices[i+1]]+v[indices[i+2]])/3;var key=(Mathf.FloorToInt(center.x/8),Mathf.FloorToInt((center.z-34)/8));if(!groups.TryGetValue(key,out var list))groups[key]=list=new List<int>();list.Add(indices[i]);list.Add(indices[i+1]);list.Add(indices[i+2]);}
        int vert=0,tri=0;long memory=0;float normalMin=1;
        foreach(var entry in groups){
            var mv=new List<Vector3>();var mn=new List<Vector3>();var mu=new List<Vector2>();var seat=new List<Vector4>();var ix=new List<int>();var cache=new Dictionary<(Vector3,Vector3,Vector2,Vector4),int>();var sourceIndex=new Dictionary<int,int>();
            foreach(var i in entry.Value){
                if(!sourceIndex.TryGetValue(i,out int j)){
                    var sum=Vector3.zero;foreach(var h in centres[v[i]])if(Vector3.Dot(n[i],h)>.94f)sum+=h;
                    var smooth=sum.normalized;var bed=(n[i]+dn[i]).normalized;
                    // Hit normals from the stock morph are geometric normals on the receiving roof.
                    if(bed.sqrMagnitude<.5f)bed=n[i];var attr=new Vector4(delta[i].y,bed.x,bed.y,bed.z);
                    var key=(v[i],smooth,uv[i],attr);if(!cache.TryGetValue(key,out j)){j=mv.Count;cache.Add(key,j);mv.Add(v[i]);mn.Add(smooth);mu.Add(uv[i]);seat.Add(attr);}sourceIndex[i]=j;
                }
                if(mv[j]!=v[i]||mu[j]!=uv[i])throw new Exception("Tile attribute drift");ix.Add(j);
            }
            for(int i=0;i<ix.Count;i+=3){var a=ix[i];var b=ix[i+1];var c=ix[i+2];var d=Vector3.Cross(mv[b]-mv[a],mv[c]-mv[a]);if(d.sqrMagnitude<=0)throw new Exception("Degenerate triangle");d/=d.magnitude;normalMin=Mathf.Min(normalMin,Vector3.Dot(d,mn[a]),Vector3.Dot(d,mn[b]),Vector3.Dot(d,mn[c]));}
            string name=m.name.Replace("TileNear","")+entry.Key.Item1+"_"+entry.Key.Item2;var mesh=new Mesh{name=name,indexFormat=mv.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(mv);mesh.SetNormals(mn);mesh.SetUVs(0,mu);mesh.SetUVs(1,seat);mesh.SetTriangles(ix,0);mesh.RecalculateTangents();if(mesh.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(name+" tangent");mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(new Vector3(0,.24f,0));mesh.bounds=bounds;mesh.UploadMeshData(true);
            AssetDatabase.CreateAsset(mesh,Dir+name+".asset");var g=new GameObject(name);g.transform.SetParent(owner,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=g.AddComponent<MeshRenderer>();mr.sharedMaterial=tile;vert+=mv.Count;tri+=ix.Count/3;memory+=Profiler.GetRuntimeMemorySizeLong(mesh);yield return mr;
        }
        qa.Add($"near {m.name} sectors={groups.Count} triangles={tri} vertices_before={v.Length} after={vert} bytes_old_editor={Profiler.GetRuntimeMemorySizeLong(m)} bytes_new_editor={memory} min_corner_dot={normalMin}");
        if(tri!=indices.Length/3||normalMin<=0)throw new Exception("Topology or normal "+m.name);
    }
    public static void Prepare(){
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(CourseViews.Base);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var src=AssetDatabase.LoadAssetAtPath<Material>("Assets/R35/Tile.mat");
        var col=Map("CourseColor");var bump=Map("CourseNormal",true,true);var height=Map("CourseHeight",true);var boards=Map("BoardColor");
        var ceramic=new Material(src);ceramic.name="Fired clay";ceramic.SetTexture("_BaseMap",col);ceramic.SetTexture("_BumpMap",bump);ceramic.SetFloat("_BumpScale",.7f);ceramic.SetTexture("_ParallaxMap",height);ceramic.SetFloat("_Parallax",.0025f);ceramic.EnableKeyword("_PARALLAXMAP");AssetDatabase.CreateAsset(ceramic,Dir+"Ceramic.mat");
        var shader=Shader.Find("VanTu/Courses/Seated ceramic");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Course shader import");var near=new Material(ceramic);near.shader=shader;near.SetTexture("_BareFace",Map("BareFace"));AssetDatabase.CreateAsset(near,Dir+"Relief.mat");
        var deck=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/R35/Wood.mat"));deck.SetTexture("_BaseMap",boards);deck.DisableKeyword("_NORMALMAP");deck.SetColor("_BaseColor",Color.white);deck.SetFloat("_Smoothness",.34f);AssetDatabase.CreateAsset(deck,Dir+"Lining.mat");
        var hall=GameObject.Find("R35 exterior");foreach(var (k,w,h) in new[]{("Low",30.1f,20.1f),("Mid",21.64f,15.14f),("Top",13.9f,8.4f)})Shell(hall.transform.Find("Roof"+k+"__Tile").GetComponent<MeshFilter>(),ceramic,deck,w,h);
        var manager=new GameObject("Roof course visibility");var list=new List<MeshRenderer>();
        var old=UnityEngine.Object.FindObjectsByType<R35TileLod>(FindObjectsSortMode.None);if(old.Length!=3)throw new Exception("Expected 3 tiers");
        foreach(var lod in old){list.AddRange(Patches(lod,manager.transform,near));UnityEngine.Object.DestroyImmediate(lod.gameObject);}
        var vis=manager.AddComponent<CourseVisibility>();vis.eye=app.view;vis.patches=list.ToArray();vis.Inspect(app.view.transform.position);
        EditorSceneManager.SaveScene(sc,CourseViews.Main);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/import.txt"),qa);File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(CourseViews.Main,true).Union(AssetDatabase.GetDependencies(CourseViews.Near,true)));
    }
    public static void Build(){
        var t=NamedBuildTarget.Android;EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(CourseViews.Main,true),new EditorBuildSettingsScene(CourseViews.Near,true)};PlayerSettings.Android.bundleVersionCode=4;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var res=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{CourseViews.Main,CourseViews.Near},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Courses_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),res.result+" errors="+res.totalErrors+" warnings="+res.totalWarnings);if(res.result!=BuildResult.Succeeded)throw new Exception("Build");
    }
}
