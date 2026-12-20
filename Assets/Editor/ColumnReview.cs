using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static partial class ColumnReview {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current/";
 const string ScenePath="Assets/NorthPorchStudy/MP1Visit.unity";
 static MeshFilter Find(string name)=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Single(f=>f.name==name&&f.GetComponent<MeshRenderer>().enabled);
 static int[] Bits(PlinthContinuityEditor.Data d,int k)=>new[]{d.v[k].x,d.v[k].y,d.v[k].z,d.n[k].x,d.n[k].y,d.n[k].z,d.t[k].x,d.t[k].y,d.t[k].z,d.t[k].w,d.uv[k].x,d.uv[k].y}.Select(BitConverter.SingleToInt32Bits).ToArray();
 public static void Survey(){
  if(File.Exists(Root+"column-sources.csv"))throw new Exception("Preserve column survey");EditorSceneManager.OpenScene(ScenePath);
  var rows=new List<string>{"name,mesh,material,vertices,triangles,identity"};
  foreach(var pair in new[]{("Facade__Redwood","facade"),("Hall__Redwood","hall"),("CB1 Shaft","central"),("SP1 Shaft","side")}){
   var f=Find(pair.Item1);bool identity=f.transform.localToWorldMatrix==Matrix4x4.identity;if(!identity)throw new Exception("Expected world coordinate mesh "+pair.Item1);
   var m=f.sharedMesh;var attributes=m.GetVertexAttributes();if(attributes.Any(a=>!new[]{UnityEngine.Rendering.VertexAttribute.Position,UnityEngine.Rendering.VertexAttribute.Normal,UnityEngine.Rendering.VertexAttribute.Tangent,UnityEngine.Rendering.VertexAttribute.TexCoord0}.Contains(a.attribute))){rows.Add($"{pair.Item1},{AssetDatabase.GetAssetPath(m)},SKIPPED_EXTRA_ATTRIBUTES,{m.vertexCount},0,{identity}");continue;}var d=PlinthContinuityEditor.Read(m);string output=Root+"column-source-"+pair.Item2+".bin";if(File.Exists(output)){var old=PlinthContinuityEditor.Load(output);if(d.v.Length!=old.v.Length||d.ix.Length!=old.ix.Length)throw new Exception("Existing source length");for(int k=0;k<d.v.Length;k++)if(!Bits(d,k).SequenceEqual(Bits(old,k)))throw new Exception("Existing source changed");for(int k=0;k<d.ix.Length;k++)if(!d.ix[k].SequenceEqual(old.ix[k]))throw new Exception("Existing indices changed");}else PlinthContinuityEditor.Write(d,output);rows.Add($"{pair.Item1},{AssetDatabase.GetAssetPath(m)},{AssetDatabase.GetAssetPath(f.GetComponent<MeshRenderer>().sharedMaterial)},{m.vertexCount},{d.ix.Sum(a=>a.Length)/3},{identity}");
  }File.WriteAllLines(Root+"column-sources.csv",rows);EditorApplication.Exit(0);
 }
}
