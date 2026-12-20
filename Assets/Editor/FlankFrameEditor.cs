using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
public static partial class FlankFrameEditor{
 public const string Dir="Assets/FlankFrameLab/",Main=Dir+"Trial.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_FLANK_FRAME");
 static MeshFilter Owner(string key)=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f=>f.name==key&&f.GetComponent<MeshRenderer>()&&f.GetComponent<MeshRenderer>().enabled);
 static T Store<T>(T obj,string name) where T:UnityEngine.Object{
   string dest=Dir+name+".asset";var old=AssetDatabase.LoadAssetAtPath<T>(dest);if(old){EditorUtility.CopySerialized(obj,old);UnityEngine.Object.DestroyImmediate(obj);return old;}AssetDatabase.CreateAsset(obj,dest);return obj;
 }
 static string FaceKey(string a,string b,string c)=>new[]{a+";"+b+";"+c,b+";"+c+";"+a,c+";"+a+";"+b}.OrderBy(k=>k,StringComparer.Ordinal).First();
 static Mesh Retain(MeshFilter filter,HashSet<string> expected,out int removed){
   var mesh=filter.sharedMesh;using var snap=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);var d=snap[0];
   using var pos=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);d.GetVertices(pos);
   var keep=new List<int[]>();removed=0;
   for(int sub=0;sub<d.subMeshCount;sub++){
    using var index=new NativeArray<int>(d.GetSubMesh(sub).indexCount,Allocator.Temp);d.GetIndices(index,sub);var list=new List<int>();
    for(int i=0;i<index.Length;i+=3){
      int a=index[i],b=index[i+1],c=index[i+2];var center=filter.transform.TransformPoint((pos[a]+pos[b]+pos[c])/3);
      if(Mathf.Abs(center.x)<=17.51f&&Mathf.Abs(center.x)>=3.49f&&center.z>29.9f&&center.z<46.2f&&center.y>=11.74f&&center.y<=12.56f){
       string Corner(int j){var p=filter.transform.TransformPoint(pos[j]);return Mathf.RoundToInt(p.x*1000)+","+Mathf.RoundToInt((p.z+148)*1000)+","+Mathf.RoundToInt(p.y*1000);}
       if(expected.Remove(FaceKey(Corner(a),Corner(c),Corner(b)))){removed++;continue;}
      }
      list.Add(a);list.Add(b);list.Add(c);
    }keep.Add(list.ToArray());
   }
   if(expected.Count!=0||!keep.Any(k=>k.Length>0))throw new Exception("unexpected source "+filter.name+" removed "+removed+" missing "+expected.Count+" first "+expected.FirstOrDefault());
   // Copy raw vertex streams including texture phase, tangents and packed normals on all untouched triangles.
   var writable=Mesh.AllocateWritableMeshData(1);var dst=writable[0];dst.SetVertexBufferParams(d.vertexCount,mesh.GetVertexAttributes());
   for(int stream=0;stream<mesh.vertexBufferCount;stream++)dst.GetVertexData<byte>(stream).CopyFrom(d.GetVertexData<byte>(stream));
   dst.SetIndexBufferParams(keep.Sum(k=>k.Length),IndexFormat.UInt32);var output=dst.GetIndexData<uint>();int n=0;
   foreach(var list in keep)foreach(int i in list)output[n++]=(uint)i;
   dst.subMeshCount=d.subMeshCount;n=0;for(int i=0;i<keep.Count;i++){dst.SetSubMesh(i,new SubMeshDescriptor(n,keep[i].Length),MeshUpdateFlags.DontRecalculateBounds);n+=keep[i].Length;}
   var result=new Mesh{name="FF1 remainder "+filter.name};Mesh.ApplyAndDisposeWritableMeshData(writable,result);result.bounds=mesh.bounds;return Store(result,result.name);
 }
 static Mesh ReadMesh(string key,string file){
   using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models",file+".bin")));int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var light=new Vector2[nv];var ix=new int[ni];
   for(int i=0;i<nv;i++){
    float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),nx=rd.ReadSingle(),ny=rd.ReadSingle(),nz=rd.ReadSingle();
    v[i]=new(x,z,y-148);n[i]=new(nx,nz,ny);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());light[i]=new(rd.ReadSingle(),rd.ReadSingle());
   }
   for(int i=0;i<ni;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
   if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("trailing "+file);
   var m=new Mesh{name="FF1 "+key,indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=n,uv=uv,uv2=light,triangles=ix};m.RecalculateBounds();m.RecalculateTangents();
   if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(key+" tangent");return Store(m,m.name);
 }
}
