using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
public static partial class PorchEditor {
    static Color LinearDiffuse(Material m){
        var tex=m.GetTexture("_BaseMap");var tint=m.GetColor("_BaseColor").linear;if(!tex)return tint;
        var rt=RenderTexture.GetTemporary(32,32,0,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
        var prev=RenderTexture.active;Graphics.Blit(tex,rt);RenderTexture.active=rt;
        var im=new Texture2D(32,32,TextureFormat.RGBAFloat,false,true);im.ReadPixels(new Rect(0,0,32,32),0,0);im.Apply();
        var pixels=im.GetPixels();var sum=Color.black;foreach(var pixel in pixels)sum+=pixel;sum/=pixels.Length;
        UnityEngine.Object.DestroyImmediate(im);RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);return sum*tint;
    }
    static bool Reflector(Material m){return m&&new[]{"Paving","Stone","Granite","Ashlar","Nosing0","Nosing1","Nosing2","Nosing3"}.Contains(m.name);}
    public static void Export(){
        EditorSceneManager.OpenScene(Base);var limits=new Bounds(new Vector3(0,14,33),new Vector3(160,60,160));
        var rows=new List<string>{"mesh,material,vertices,triangles,red_linear,green_linear,blue_linear"};
        var cache=new Dictionary<Material,Color>();using var wr=new BinaryWriter(File.Create(Path.Combine(Root,"Models/casters.bin")));
        foreach(var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
            if(!mr.enabled||!mr.bounds.Intersects(limits)||mr.GetComponentInParent<LODGroup>()||mr.GetComponentInParent<CourseVisibility>()||mr.gameObject.layer==2)continue;
            var mf=mr.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;var mesh=mf.sharedMesh;
            using var data=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);var md=data[0];
            using var v=new NativeArray<Vector3>(md.vertexCount,Allocator.Temp);md.GetVertices(v);
            wr.Write(v.Length);foreach(var local in v){var w=mr.transform.TransformPoint(local);wr.Write(w.x);wr.Write(w.y);wr.Write(w.z);}
            wr.Write(md.subMeshCount);var mats=mr.sharedMaterials;
            for(int s=0;s<md.subMeshCount;s++){
                var mat=mats[Math.Min(s,mats.Length-1)];var color=Color.black;if(Reflector(mat)&&!cache.TryGetValue(mat,out color))cache[mat]=color=LinearDiffuse(mat);
                wr.Write(color.r);wr.Write(color.g);wr.Write(color.b);
                var sub=md.GetSubMesh(s);if(sub.topology!=MeshTopology.Triangles)throw new Exception(mesh.name);
                using var ix=new NativeArray<int>(sub.indexCount,Allocator.Temp);md.GetIndices(ix,s,true);wr.Write(ix.Length);foreach(var i in ix)wr.Write(i);
                rows.Add(FormattableString.Invariant($"{mr.name},{mat.name},{v.Length},{ix.Length/3},{color.r:F5},{color.g:F5},{color.b:F5}"));
            }
        }File.WriteAllLines(Path.Combine(Root,"Reports/casters.csv"),rows);
    }
}
