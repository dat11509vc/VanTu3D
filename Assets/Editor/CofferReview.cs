using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static partial class CofferReview {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current/";
 const string ScenePath="Assets/NorthPorchStudy/MP1Visit.unity";
 static MeshFilter Find(string name)=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Single(f=>f.name==name&&f.GetComponent<MeshRenderer>().enabled);
 public static void Survey(){
  if(File.Exists(Root+"coffer-roof.csv"))throw new Exception("Preserve roof survey");EditorSceneManager.OpenScene(ScenePath);var rows=new List<string>{"name,mesh,material,vertices,triangles"};
  var fs=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(f=>f.name.StartsWith("RoofLow__")&&f.GetComponent<MeshRenderer>()&&f.GetComponent<MeshRenderer>().enabled).ToArray();if(fs.Length<4)throw new Exception("Roof inventory incomplete");
  foreach(var f in fs){if(f.transform.localToWorldMatrix!=Matrix4x4.identity)throw new Exception("Expected identity");string file=Root+"coffer-source-"+f.name+".bin";if(File.Exists(file))throw new Exception("Preserve "+file);var d=PlinthContinuityEditor.Read(f.sharedMesh);PlinthContinuityEditor.Write(d,file);rows.Add($"{f.name},{AssetDatabase.GetAssetPath(f.sharedMesh)},{string.Join("|",f.GetComponent<MeshRenderer>().sharedMaterials.Select(AssetDatabase.GetAssetPath))},{d.v.Length},{d.ix.Sum(a=>a.Length)/3}");}
  File.WriteAllLines(Root+"coffer-roof.csv",rows);EditorApplication.Exit(0);
 }
}
