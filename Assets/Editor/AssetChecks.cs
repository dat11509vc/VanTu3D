#if ARCHIVED_R33_PROOF
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;

public static partial class R30Editor
{
    [Serializable] class HallQ {
        public string scene,device;
        public int groups,triangles,vertices,zeroArea,invalidNormal,invalidTangent,zeroUV,opposedShadeNormals,renderersInScene,colliders,materialSlots;
        public long editorMeshBytes,editorTextureBytes;
        public List<string> flagged=new();
    }
    public static void AuditAssets(){
        var sc=EditorSceneManager.OpenScene(HallPath);var q=new HallQ{scene=sc.path,device=SystemInfo.graphicsDeviceName};
        var hall=GameObject.Find("R31 · Dai Hung Bao Dien");var renderers=hall.GetComponentsInChildren<MeshRenderer>();q.groups=renderers.Length;
        q.renderersInScene=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Count(x=>x.enabled);
        q.colliders=UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Count(x=>x.enabled);
        foreach(var mr in renderers){
            var m=mr.GetComponent<MeshFilter>().sharedMesh;var v=m.vertices;var n=m.normals;var uv=m.uv;var tan=m.tangents;var ids=m.triangles;
            q.editorMeshBytes+=Profiler.GetRuntimeMemorySizeLong(m);q.vertices+=v.Length;q.triangles+=ids.Length/3;q.materialSlots+=mr.sharedMaterials.Length;
            int zero=0,opposed=0,uvBad=0;
            for(int i=0;i<v.Length;i++){
                if(!float.IsFinite(n[i].sqrMagnitude) || n[i].sqrMagnitude<.98f)q.invalidNormal++;
                if(i>=tan.Length || !float.IsFinite(tan[i].sqrMagnitude) || ((Vector3)tan[i]).sqrMagnitude<.9f)q.invalidTangent++;
            }
            for(int i=0;i<ids.Length;i+=3){
                int a=ids[i],b=ids[i+1],c=ids[i+2];var normal=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                if(normal.sqrMagnitude<1e-20f)zero++;
                if(Vector3.Dot(normal.normalized,(n[a]+n[b]+n[c]).normalized)<-.05f)opposed++;
                Vector2 ab=uv[b]-uv[a],ac=uv[c]-uv[a];if(Mathf.Abs(ab.x*ac.y-ab.y*ac.x)<1e-12f)uvBad++;
            }
            q.zeroArea+=zero;q.opposedShadeNormals+=opposed;q.zeroUV+=uvBad;
            if(zero+opposed+uvBad>0)q.flagged.Add(mr.name+" zero="+zero+" opposed="+opposed+" UV="+uvBad);
        }
        foreach(var path in Directory.GetFiles("Assets/R31","*.png"))q.editorTextureBytes+=Profiler.GetRuntimeMemorySizeLong(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        File.WriteAllText(Path.Combine(Root,"Reports/unity_assets.json"),JsonUtility.ToJson(q,true));EditorApplication.Exit(0);
    }
}

#endif
