using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

public static partial class EastLightEditor{
    // Sample the project's textures after sRGB decoding, with the same tint conversion as the renderer.
    static Color Average(Material mat){
        var rt=RenderTexture.GetTemporary(64,64,0,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
        var prev=RenderTexture.active;Graphics.Blit(mat.GetTexture("_BaseMap"),rt);RenderTexture.active=rt;
        var im=new Texture2D(64,64,TextureFormat.RGBAFloat,false,true);im.ReadPixels(new Rect(0,0,64,64),0,0);im.Apply();var pixels=im.GetPixels();var sum=Color.clear;foreach(var pix in pixels)sum+=pix;
        UnityEngine.Object.DestroyImmediate(im);RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);return sum/pixels.Length*mat.GetColor("_BaseColor").linear;
    }
    static string Hash(byte[] bytes){using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    static Mesh Partition(MeshFilter filter,byte[] tags,List<string> log){
        var old=filter.sharedMesh;using var snapshot=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(old);var md=snapshot[0];
        if(md.subMeshCount!=1||md.GetSubMesh(0).indexCount!=tags.Length*3)throw new Exception(filter.name);
        using var source=new NativeArray<int>(tags.Length*3,Allocator.Temp);md.GetIndices(source,0,true);
        var indices=source.ToArray();var raw=new byte[indices.Length*4];Buffer.BlockCopy(indices,0,raw,0,raw.Length);
        if(Hash(raw)!=File.ReadAllText(Path.Combine(Root,"Models/index-"+filter.name+".sha")).Trim())throw new Exception("triangle ordering "+filter.name);
        var copy=new Mesh{name=filter.name,indexFormat=old.indexFormat};if(old.HasVertexAttribute(VertexAttribute.Color)||old.vertexBufferCount>3)throw new Exception("existing vertex color or streams");
        copy.SetVertexBufferParams(md.vertexCount,old.GetVertexAttributes().Concat(new[]{new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,old.vertexBufferCount)}).ToArray());
        byte[] light=File.ReadAllBytes(Path.Combine(Root,"Models/light-"+filter.name+".rgba"));if(light.Length!=md.vertexCount*4)throw new Exception("light length");
        copy.SetVertexBufferData(light,0,0,light.Length,old.vertexBufferCount);
        for(int i=0;i<old.vertexBufferCount;i++){var bytes=md.GetVertexData<byte>(i);copy.SetVertexBufferData(bytes,0,0,bytes.Length,i);}
        var keep=new List<int>();var cut=new List<int>();for(int i=0;i<tags.Length;i++){
            var list=tags[i]==1?cut:tags[i]==0?keep:throw new Exception("finish id");for(int j=0;j<3;j++)list.Add(indices[i*3+j]);}
        copy.subMeshCount=cut.Count>0?2:1;copy.SetTriangles(keep,0,false);if(cut.Count>0)copy.SetTriangles(cut,1,false);copy.bounds=old.bounds;copy.UploadMeshData(true);AssetDatabase.CreateAsset(copy,Dir+filter.name+" split.asset");
        using var check=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(copy);var dst=check[0];if(dst.vertexCount!=md.vertexCount||copy.bounds!=old.bounds)throw new Exception("bounds/vertices");
        for(int i=0;i<old.vertexBufferCount;i++)if(Hash(md.GetVertexData<byte>(i).ToArray())!=Hash(dst.GetVertexData<byte>(i).ToArray()))throw new Exception("vertex attributes");
        if(Hash(light)!=Hash(dst.GetVertexData<byte>(old.vertexBufferCount).ToArray()))throw new Exception("irradiance stream");
        foreach(var (sub,expected) in new[]{(0,keep),(1,cut)}.Where(pair=>pair.Item2.Count>0)){using var rebuilt=new NativeArray<int>(dst.GetSubMesh(sub).indexCount,Allocator.Temp);dst.GetIndices(rebuilt,sub,true);if(!expected.SequenceEqual(rebuilt.ToArray()))throw new Exception("triangle stream");}
        log.Add($"{filter.name},{md.vertexCount},{tags.Length},{cut.Count/3},{Hash(raw)}");return copy;
    }
    public static void Joinery(){
        var honey=AssetDatabase.LoadAssetAtPath<Material>("Assets/R36/Core Honey.mat");var target=Average(honey);
        var log=new List<string>{"mesh,vertices,source_triangles,finish_triangles,source_index_sha256"};var palette=new List<string>{"lod,target_linear_R,target_G,target_B,source_R,source_G,source_B,verified_R,verified_G,verified_B"};
        foreach(var (path,close) in new[]{(East,true),(Main,false)}){
            var scene=EditorSceneManager.OpenScene(path);var wood=AssetDatabase.LoadAssetAtPath<Material>(Dir+(close?"Carved wood":"Proxy wood")+".mat");var initial=Average(wood);var trim=new Material(wood);
            var ratio=new Color(target.r/initial.r,target.g/initial.g,target.b/initial.b,1);trim.SetColor("_BaseColor",ratio.gamma);
            AssetDatabase.CreateAsset(trim,Dir+(close?"Framed leaves":"Proxy leaves")+".mat");var actual=Average(trim);
            palette.Add(FormattableString.Invariant($"{close},{target.r:F6},{target.g:F6},{target.b:F6},{initial.r:F6},{initial.g:F6},{initial.b:F6},{actual.r:F6},{actual.g:F6},{actual.b:F6}"));
            var renderers=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>(true)).Where(m=>m.sharedMaterial==wood).ToList();if(renderers.Count!=(close?3:1))throw new Exception(path);
            foreach(var m in renderers){
                var tags=File.ReadAllBytes(Path.Combine(Root,"Models/finish-"+m.name+".u8"));
                var f=m.GetComponent<MeshFilter>();f.sharedMesh=Partition(f,tags,log);if(tags.Contains((byte)1))m.sharedMaterials=new[]{wood,trim};
            }EditorSceneManager.SaveScene(scene);
        }AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/mesh.txt"),log);File.WriteAllLines(Path.Combine(Root,"Reports/palette.csv"),palette);
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
}
