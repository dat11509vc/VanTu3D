using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
public static partial class CBEditor{
 public const string Dir="Assets/CentralBayLab/",Main=Dir+"Study.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_CENTRAL_BAY");
 static MeshFilter Owner(string key)=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f=>f.name==key&&f.GetComponent<MeshRenderer>()&&f.GetComponent<MeshRenderer>().enabled);
 static T Store<T>(T obj,string name) where T:UnityEngine.Object{
   string dest=Dir+name+".asset";var old=AssetDatabase.LoadAssetAtPath<T>(dest);if(old){EditorUtility.CopySerialized(obj,old);UnityEngine.Object.DestroyImmediate(obj);return old;}AssetDatabase.CreateAsset(obj,dest);return obj;
 }
 static Mesh Retain(MeshFilter filter,out int removed){
   var mesh=filter.sharedMesh;using var snap=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);var d=snap[0];
   using var pos=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);d.GetVertices(pos);
   var keep=new List<int[]>();removed=0;
   for(int sub=0;sub<d.subMeshCount;sub++){
    using var index=new NativeArray<int>(d.GetSubMesh(sub).indexCount,Allocator.Temp);d.GetIndices(index,sub);var list=new List<int>();
    for(int i=0;i<index.Length;i+=3){
      int a=index[i],b=index[i+1],c=index[i+2];var p=filter.transform.TransformPoint((pos[a]+pos[b]+pos[c])/3);float y=p.z+148;
      bool inPost=Math.Abs(p.x)<18.27f&&Math.Abs(p.x)>2.72f&&Math.Abs(Mathf.Repeat(p.x+21f,7)-3.5f)<.77f&&(Math.Abs(y-178.4f)<.77f||Math.Abs(y-185.6f)<.77f||Math.Abs(y-193.8f)<.77f);
      if(filter.name=="Hall__Plaster"){
        var pts=new[]{a,b,c}.Select(q=>filter.transform.TransformPoint(pos[q])).ToArray();
        inPost=new[]{-1,1}.Any(sg=>pts.All(pt=>Mathf.Abs(pt.x-sg*23.79f)<.002f))||pts.All(pt=>Mathf.Abs(pt.z+148-197.29f)<.002f);
      }
      if(inPost){removed++;continue;}list.Add(a);list.Add(b);list.Add(c);
    }keep.Add(list.ToArray());
   }
   if(removed<(filter.name=="Hall__Plaster"?6:540)||!keep.Any(k=>k.Length>0))throw new Exception("unexpected source "+filter.name+" removed "+removed);
   // Copy raw vertex streams including texture phase, tangents and packed normals on all untouched triangles.
   var writable=Mesh.AllocateWritableMeshData(1);var dst=writable[0];dst.SetVertexBufferParams(d.vertexCount,mesh.GetVertexAttributes());
   for(int stream=0;stream<mesh.vertexBufferCount;stream++)dst.GetVertexData<byte>(stream).CopyFrom(d.GetVertexData<byte>(stream));
   dst.SetIndexBufferParams(keep.Sum(k=>k.Length),IndexFormat.UInt32);var output=dst.GetIndexData<uint>();int n=0;
   foreach(var list in keep)foreach(int i in list)output[n++]=(uint)i;
   dst.subMeshCount=d.subMeshCount;n=0;for(int i=0;i<keep.Count;i++){dst.SetSubMesh(i,new SubMeshDescriptor(n,keep[i].Length),MeshUpdateFlags.DontRecalculateBounds);n+=keep[i].Length;}
   var result=new Mesh{name="Retained "+filter.name};Mesh.ApplyAndDisposeWritableMeshData(writable,result);result.bounds=mesh.bounds;return Store(result,result.name);
 }
 public static void CheckOwners(){
   EditorSceneManager.OpenScene(HallPostsEditor.Main);var log=new List<string>();
   foreach(string key in new[]{"Hall__Redwood","Hall__Stone","Hall__Plaster"}){var f=Owner(key);var retained=Retain(f,out int cut);log.Add(key+" removed "+cut+" original "+AssetDatabase.GetAssetPath(f.sharedMesh)+" retained "+retained.name);}
   File.WriteAllLines(Path.Combine(Root,"Reports/owners.txt"),log);
 }
}