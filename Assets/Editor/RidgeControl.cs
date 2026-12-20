using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static partial class RidgeEditor {
 public const string Prior=Dir+"AimAtMiddle.unity";
 public static void PriorAim(){
  var sc=EditorSceneManager.OpenScene(Main);if(!EditorSceneManager.SaveScene(sc,Prior,true))throw new IOException(Prior);
  sc=EditorSceneManager.OpenScene(Prior);var old=EditorSceneManager.OpenScene(UpperEditor.Main,OpenSceneMode.Additive);
  foreach(string key in new[]{"UF1 | central timber rise","UF1 lamp Bronze","UF1 lamp Dark","UF1 lamp Glass"}){
   MeshFilter Find(UnityEngine.SceneManagement.Scene s)=>s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshFilter>()).Single(f=>f.name==key);
   var src=Find(old);var dst=Find(sc);dst.sharedMesh=src.sharedMesh;dst.GetComponent<Renderer>().sharedMaterial=src.GetComponent<Renderer>().sharedMaterial;
  }
  EditorSceneManager.CloseScene(old,true);EditorSceneManager.SaveScene(sc);
 }
}
