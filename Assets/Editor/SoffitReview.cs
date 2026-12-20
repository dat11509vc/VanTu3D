using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static partial class SoffitReview {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current/";
 const string ScenePath="Assets/NorthPorchStudy/MP1Visit.unity";
 static MeshFilter Find(string name)=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Single(f=>f.name==name&&f.GetComponent<MeshRenderer>().enabled);
 public static void Survey(){
  if(File.Exists(Root+"soffit-sources.csv"))throw new Exception("Preserve survey");EditorSceneManager.OpenScene(ScenePath);var rows=new List<string>{"name,mesh,material,vertices,triangles,identity"};
  foreach(var name in new[]{"Facade__Wood","Facade__Honey","Hall__Wood"}){
   var f=Find(name);if(f.transform.localToWorldMatrix!=Matrix4x4.identity)throw new Exception("World geometry required");var m=f.sharedMesh;string path=Root+"soffit-source-"+name+".bin";var d=PlinthContinuityEditor.Read(m);if(File.Exists(path)){var old=PlinthContinuityEditor.Load(path);if(d.v.Length!=old.v.Length||d.ix.Length!=old.ix.Length)throw new Exception("Survey length");for(int k=0;k<d.v.Length;k++)if(!d.v[k].Equals(old.v[k])||!d.n[k].Equals(old.n[k])||!d.t[k].Equals(old.t[k])||!d.uv[k].Equals(old.uv[k]))throw new Exception("Survey attributes");for(int k=0;k<d.ix.Length;k++)if(!d.ix[k].SequenceEqual(old.ix[k]))throw new Exception("Survey indices");}else PlinthContinuityEditor.Write(d,path);rows.Add($"{name},{AssetDatabase.GetAssetPath(m)},{string.Join("|",f.GetComponent<MeshRenderer>().sharedMaterials.Select(AssetDatabase.GetAssetPath))},{m.vertexCount},{d.ix.Sum(a=>a.Length)/3},True");
  }File.WriteAllLines(Root+"soffit-sources.csv",rows);EditorApplication.Exit(0);
 }
}
