using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
public static partial class ContinuityEditor {
 public const string Dir="Assets/PorchContinuity/",Main=Dir+"MP1Visit.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_PORCH_CONTINUITY");
 public static readonly int[] Bays={-21,-14,14,21};
 public static bool InPanel(Vector3 p,int bay,float y,float Y)=>Mathf.Abs(p.x-bay)<=3.2004f&&p.y>=11.6496f&&p.y<=11.7504f&&p.z+148>=y-.0004f&&p.z+148<=Y+.0004f;
 public static void Inspect(){
  EditorSceneManager.OpenScene(LotusMiddleEditor.Main);
  var all=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshFilter>(true);
  var wood=all.Single(f=>f.name=="Facade__Wood"&&f.GetComponent<MeshRenderer>().enabled);
  var honey=all.Single(f=>f.name=="Facade__Honey"&&f.GetComponent<MeshRenderer>().enabled);
  if(wood.transform.localToWorldMatrix!=Matrix4x4.identity||honey.transform.localToWorldMatrix!=Matrix4x4.identity)throw new Exception("world transform changed");
  using var snap=MeshUtility.AcquireReadOnlyMeshData(wood.sharedMesh);var d=snap[0];using var v=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);d.GetVertices(v);using var ix=new NativeArray<int>(d.GetSubMesh(0).indexCount,Allocator.Temp);d.GetIndices(ix,0,true);
  var rows=new List<string>{"bay,y,Y,faces,minimum_x,maximum_x,minimum_y,maximum_y,minimum_z,maximum_z"};
  foreach(int bay in Bays)foreach(var(y,Y) in new[]{(166.27f,170.13f),(170.27f,173.13f)}){
   var ids=new List<int>();for(int i=0;i<ix.Length;i+=3)if(Enumerable.Range(0,3).All(j=>InPanel(v[ix[i+j]],bay,y,Y)))ids.AddRange(new[]{ix[i],ix[i+1],ix[i+2]});
   if(ids.Count!=36)throw new Exception($"bay {bay} y {y} expected 12 faces, actual {ids.Count/3}");
   var a=ids.Select(i=>v[i]).ToArray();rows.Add(FormattableString.Invariant($"{bay},{y},{Y},{ids.Count/3},{a.Min(p=>p.x)},{a.Max(p=>p.x)},{a.Min(p=>p.z)+148},{a.Max(p=>p.z)+148},{a.Min(p=>p.y)},{a.Max(p=>p.y)}"));
  }
  File.WriteAllLines(Path.Combine(Root,"Reports/stock.csv"),rows);
  File.WriteAllLines(Path.Combine(Root,"Reports/source-paths.txt"),new[]{AssetDatabase.GetAssetPath(wood.sharedMesh),AssetDatabase.GetAssetPath(honey.sharedMesh),AssetDatabase.GetAssetPath(honey.GetComponent<MeshRenderer>().sharedMaterial)});
  EditorApplication.Exit(0);
 }
}
