using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.Profiling;
public static class R36PairMetrics {
    public static void Run(){
        var rows=new List<string>();var reference=new Dictionary<string,(Vector3[],Vector3[],Vector2[],int[])>();
        foreach(string version in new[]{"R35","R36"}){
            EditorSceneManager.OpenScene("Assets/"+version+"/Exterior.unity");
            var roots=version=="R35"?new[]{GameObject.Find("R35 exterior")}:new[]{GameObject.Find("R35 exterior"),GameObject.Find("R36 exterior workshop")};
            var rr=roots.SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).ToArray();
            var meshes=rr.Select(r=>r is SkinnedMeshRenderer sk?sk.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh).Distinct().ToArray();
            var tex=rr.SelectMany(q=>q.sharedMaterials).SelectMany(m=>m.GetTexturePropertyNames().Select(n=>m.GetTexture(n))).Where(t=>t).Distinct().ToArray();
            rows.Add(version+" renderers="+rr.Length+" tri="+meshes.Sum(m=>Enumerable.Range(0,m.subMeshCount).Sum(i=>(long)m.GetIndexCount(i)/3))+" mesh bytes="+meshes.Sum(m=>Profiler.GetRuntimeMemorySizeLong(m))+" textures="+tex.Length+" tex bytes="+tex.Sum(t=>Profiler.GetRuntimeMemorySizeLong(t)));
            foreach(var skin in rr.OfType<SkinnedMeshRenderer>()){
                var m=skin.sharedMesh;var pts=m.vertices;var uv=m.uv;var n=m.normals;var idx=m.triangles;
                if(version=="R35"){reference[skin.name]=(pts,n,uv,idx);continue;}
                var (p0,n0,t0,i0)=reference[skin.name];float pos=0,uvDiff=0,minDot=1;int opposed=0;var tangent=m.tangents;
                int bad=tangent.Count(v=>!float.IsFinite(v.x+v.y+v.z+v.w));if(i0.Length!=idx.Length)throw new Exception("triangle count");
                for(int k=0;k<idx.Length;k++){
                    int a=i0[k],b=idx[k];pos=Mathf.Max(pos,(pts[b]-p0[a]).magnitude);uvDiff=Mathf.Max(uvDiff,(uv[b]-t0[a]).magnitude);minDot=Mathf.Min(minDot,Vector3.Dot(n[b],n0[a]));
                    int f=k-k%3;var face=Vector3.Cross(pts[idx[f+1]]-pts[idx[f]],pts[idx[f+2]]-pts[idx[f]]);if(Vector3.Dot(face,n[b])<=0)opposed++;
                }
                rows.Add(skin.name+" position max="+pos+" UV max="+uvDiff+" normal drift max deg="+Mathf.Acos(Mathf.Clamp(minDot,-1,1))*Mathf.Rad2Deg+" opposed="+opposed+" nonfinite tangents="+bad);
            }
        }
        File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("R36_ROOT"),"Reports/paired_editor_memory.txt"),rows);
    }
}

