using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using Unity.Collections;
public static partial class RidgeEditor {
 struct Corner {
  public Vector3 p,n;public Vector4 t;public Vector2 uv;
  public static Corner Mix(Corner a,Corner b,float k)=>new Corner{p=Vector3.Lerp(a.p,b.p,k),n=Vector3.Lerp(a.n,b.n,k).normalized,t=Vector4.Lerp(a.t,b.t,k),uv=Vector2.Lerp(a.uv,b.uv,k)};
 }
 static void OutboardFaces(MeshFilter owner){
  var mesh=owner.sharedMesh;using var input=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);var m=input[0];
  using var v=new NativeArray<Vector3>(m.vertexCount,Allocator.Temp);m.GetVertices(v);
  using var n=new NativeArray<Vector3>(m.vertexCount,Allocator.Temp);m.GetNormals(n);
  using var t=new NativeArray<Vector4>(m.vertexCount,Allocator.Temp);m.GetTangents(t);
  using var uv=new NativeArray<Vector2>(m.vertexCount,Allocator.Temp);m.GetUVs(0,uv);
  var verts=new List<Vector3>();var normals=new List<Vector3>();var tan=new List<Vector4>();var sts=new List<Vector2>();var index=new List<int>();int matched=0;float area=0;
  for(int s=0;s<m.subMeshCount;s++){
   using var ix=new NativeArray<int>(m.GetSubMesh(s).indexCount,Allocator.Temp);m.GetIndices(ix,s);
   for(int i=0;i<ix.Length;i+=3){
    var a=v[ix[i]];var b=v[ix[i+1]];var c=v[ix[i+2]];
    if(Mathf.Abs(a.y-b.y)>.0001f||Mathf.Abs(a.y-c.y)>.0001f||Mathf.Min(Mathf.Abs(a.y-23.96f),Mathf.Abs(a.y-24.56f))>.0001f)continue;
    if(Mathf.Abs(Mathf.Min(a.x,b.x,c.x)+10.5f)>.0001f||Mathf.Abs(Mathf.Max(a.x,b.x,c.x)-10.5f)>.0001f)continue;
    float lo=Mathf.Min(a.z,b.z,c.z)+148,hi=Mathf.Max(a.z,b.z,c.z)+148;
    if(Mathf.Abs(hi-lo-.5f)>.0001f||Mathf.Min(Mathf.Abs(lo-176.75f),Mathf.Abs(lo-186.75f))>.0001f)continue;
    matched++;var tri=new Corner[3];for(int j=0;j<3;j++){int k=ix[i+j];tri[j]=new Corner{p=v[k],n=n[k],t=t[k],uv=uv[k]};}
    foreach(int sign in new[]{-1,1}){
     var cut=new List<Corner>();
     for(int j=0;j<3;j++){var l=tri[j];var r=tri[(j+1)%3];bool before=l.p.x*sign>=3.5f,after=r.p.x*sign>=3.5f;
      if(before)cut.Add(l);if(before!=after)cut.Add(Corner.Mix(l,r,(sign*3.5f-l.p.x)/(r.p.x-l.p.x)));}
     int off=verts.Count;foreach(var pt in cut){verts.Add(pt.p);normals.Add(pt.n);tan.Add(pt.t);sts.Add(pt.uv);}
     for(int k=1;k<cut.Count-1;k++){index.Add(off);index.Add(off+k);index.Add(off+k+1);area+=Vector3.Cross(cut[k].p-cut[0].p,cut[k+1].p-cut[0].p).magnitude*.5f;}
    }
   }
  }
  if(matched!=8||index.Count!=72||Mathf.Abs(area-28)>.0001f)throw new Exception($"beam hull {matched} {area}");
  var wing=new Mesh{name="Long beam outboard skin"};wing.SetVertices(verts);wing.SetNormals(normals);wing.SetTangents(tan);wing.SetUVs(0,sts);wing.SetTriangles(index,0);wing.RecalculateBounds();wing.UploadMeshData(true);
  var o=new GameObject("RL | outboard top and soffit");o.transform.SetPositionAndRotation(owner.transform.position,owner.transform.rotation);o.transform.localScale=owner.transform.lossyScale;
  o.AddComponent<MeshFilter>().sharedMesh=Store(wing,wing.name);var source=owner.GetComponent<MeshRenderer>();if(source.sharedMaterials.Length!=1)throw new Exception("owner finishes");var rend=o.AddComponent<MeshRenderer>();rend.sharedMaterial=source.sharedMaterial;
  rend.shadowCastingMode=source.shadowCastingMode;rend.receiveShadows=source.receiveShadows;var block=new MaterialPropertyBlock();source.GetPropertyBlock(block);rend.SetPropertyBlock(block);
  File.WriteAllText(Path.Combine(Root,"Reports/outboard.txt"),$"matched {matched}; triangles {index.Count/3}; area {area:F6} m2; source {AssetDatabase.GetAssetPath(mesh)}");
 }
}
