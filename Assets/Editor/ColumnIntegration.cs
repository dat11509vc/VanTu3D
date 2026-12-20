using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static partial class ColumnReview {
 public static void Prepare(){
  if(File.Exists(Root+"column-jobs.csv"))throw new Exception("Preserve preparation");EditorSceneManager.OpenScene(ScenePath);
  var rows=new List<string>{"key,old_path,old_guid,new_path,new_guid"};
  foreach(var(name,key)in new[]{("Facade__Redwood","facade"),("Hall__Redwood","hall")}){
   var f=Find(name);string oldPath=AssetDatabase.GetAssetPath(f.sharedMesh),path="Assets/FrameCircuitStudy/"+key+" column normals.asset";if(File.Exists(path))throw new Exception("Preserve "+path);var m=Candidate(key,f.sharedMesh);AssetDatabase.CreateAsset(m,path);AssetDatabase.SaveAssets();Equal(PlinthContinuityEditor.Load(Root+"column-normal-candidate-"+key+".bin"),PlinthContinuityEditor.Read(AssetDatabase.LoadAssetAtPath<Mesh>(path)));rows.Add($"{key},{oldPath},{AssetDatabase.AssetPathToGUID(oldPath)},{path},{AssetDatabase.AssetPathToGUID(path)}");
  }
  File.WriteAllLines(Root+"column-jobs.csv",rows);using var sha=System.Security.Cryptography.SHA256.Create();File.WriteAllText(Root+"column-scene-before.sha256",BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(ScenePath))).Replace("-","").ToLowerInvariant());EditorApplication.Exit(0);
 }
}
