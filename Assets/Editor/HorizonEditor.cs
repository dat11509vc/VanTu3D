using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static partial class HorizonEditor{
 public const string Dir="Assets/PondHorizonStudy/",Main=Dir+"MP1Visit.unity";
 public static void Prepare(){
  var baseScene=EditorSceneManager.OpenScene(EastShadeEditor.Main);
  if(!EditorSceneManager.SaveScene(baseScene,Main,true))throw new IOException(Main);
  var scene=EditorSceneManager.OpenScene(Main);var mr=GameObject.Find("Pond__Water").GetComponent<MeshRenderer>();
  var original=mr.sharedMaterial;var old=AssetDatabase.GetAssetPath(original.GetTexture("_Horizon"));
  if(old!="Assets/LakesideBell/Horizon.png" || AssetDatabase.GetAssetPath(original.shader)!="Assets/CourtyardSky/Water.shader")throw new Exception("different baseline: "+old);
  foreach(var stage in new[]{"legacy88","v46","A","B"}){
   var dst=Dir+stage+".png";
   if(!AssetDatabase.LoadAssetAtPath<Texture2D>(dst)&&!AssetDatabase.CopyAsset(old,dst))throw new IOException(dst);
   File.Copy(Path.Combine(Root,"Modules",stage+".png"),dst,true);AssetDatabase.ImportAsset(dst,ImportAssetOptions.ForceUpdate);
   var mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+stage+".mat");
   if(!mat){mat=new Material(original);AssetDatabase.CreateAsset(mat,Dir+stage+".mat");}
   mat.SetTexture("_Horizon",AssetDatabase.LoadAssetAtPath<Texture2D>(dst));EditorUtility.SetDirty(mat);if(stage=="v46")mr.sharedMaterial=mat;
  }
  EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 }
}
