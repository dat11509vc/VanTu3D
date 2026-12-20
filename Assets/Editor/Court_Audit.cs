using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Collections;
public static partial class StoneEditor {
    static void Canonical(BinaryWriter w,Vector3 v){w.Write(v.x==0?0f:v.x);w.Write(v.y==0?0f:v.y);w.Write(v.z==0?0f:v.z); }
    static string SurfaceHash(Mesh m){
        using var snap=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(m);var data=snap[0];
        using var p=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);using var n=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
        data.GetVertices(p);data.GetNormals(n);var faces=new List<string>();
        for(int j=0;j<data.subMeshCount;j++){
            using var ids=new NativeArray<int>(data.GetSubMesh(j).indexCount,Allocator.Temp);data.GetIndices(ids,j,true);
            for(int k=0;k<ids.Length;k+=3){
                using var ms=new MemoryStream(72);using var w=new BinaryWriter(ms);for(int v=0;v<3;v++){Canonical(w,p[ids[k+v]]);Canonical(w,n[ids[k+v]]);}faces.Add(Convert.ToBase64String(ms.ToArray()));
            }
        }
        faces.Sort(StringComparer.Ordinal);using var sha=SHA256.Create();using var buf=new MemoryStream();foreach(string f in faces){var bytes=Convert.FromBase64String(f);buf.Write(bytes,0,bytes.Length);}return BitConverter.ToString(sha.ComputeHash(buf.ToArray())).Replace("-","");
    }
    public static void Audit(){
        EditorSceneManager.OpenScene(Base);var baseline=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(Target).ToDictionary(o=>o.name,o=>SurfaceHash(o.GetComponent<MeshFilter>().sharedMesh));
        EditorSceneManager.OpenScene(Main);var stream=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();var rows=new List<string>{"renderer,original_sha256,trial_sha256"};
        foreach(var s in stream.surfaces){string n=s.target.name,h=SurfaceHash(s.target.GetComponent<MeshFilter>().sharedMesh);if(baseline[n]!=h)throw new Exception(n);rows.Add($"{n},{baseline[n]},{h}");}
        if(rows.Count!=baseline.Count+1)throw new Exception("missing geometry");
        File.WriteAllLines(Path.Combine(Root,"Reports/geometry-hashes.csv"),rows);
        var textures=new List<string>{"name,width,height,mips,format,astc_est_bytes,editor_bytes"};foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{Dir.TrimEnd('/')})){
            var tx=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));var imp=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tx));if(imp.GetPlatformTextureSettings("Android").format!=TextureImporterFormat.ASTC_6x6)throw new Exception(tx.name);
            long size=0;for(int m=0;m<tx.mipmapCount;m++){int w=Math.Max(1,tx.width>>m),h=Math.Max(1,tx.height>>m);size+=16*((w+5)/6)*((h+5)/6);}
            textures.Add($"{tx.name},{tx.width},{tx.height},{tx.mipmapCount},{tx.graphicsFormat},{size},{Profiler.GetRuntimeMemorySizeLong(tx)}");
        }File.WriteAllLines(Path.Combine(Root,"Reports/textures.csv"),textures);
    }
}
