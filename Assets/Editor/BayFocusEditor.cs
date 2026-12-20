using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BayFocusEditor {
 public const string Dir="Assets/BayFocusLab/",Main=Dir+"Study.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_BAY_FOCUS");
 static T Store<T>(T item,string name) where T:UnityEngine.Object{
  string path=Dir+name+".asset";var previous=AssetDatabase.LoadAssetAtPath<T>(path);
  if(!previous){AssetDatabase.CreateAsset(item,path);return item;}
  EditorUtility.CopySerialized(item,previous);UnityEngine.Object.DestroyImmediate(item);return previous;
 }
 public static void Prepare(){
  var scene=EditorSceneManager.OpenScene(GardenWalkEditor.Main);
  if(!EditorSceneManager.SaveScene(scene,Main,true))throw new Exception("scene copy");
  scene=EditorSceneManager.OpenScene(Main);var root=GameObject.Find("MP1 | central bay finish");
  var maps=new System.Collections.Generic.Dictionary<string,Texture2D>();
  foreach(var pair in new[]{("Body",128),("Stand",64),("Shaft",160),("Foot",128),("Floor",128)}){
    int n=pair.Item2;var data=File.ReadAllBytes(Path.Combine(Root,"Models",pair.Item1+"-finished.half"));
    if(data.Length!=n*n*8)throw new Exception(pair.Item1);
    var tex=new Texture2D(n,n,TextureFormat.RGBAHalf,false,true){name="F1 "+pair.Item1,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
    tex.LoadRawTextureData(data);tex.Apply(false,true);maps.Add(pair.Item1,Store(tex,tex.name));
  }
  var inventory=new System.Collections.Generic.List<string>();
  foreach(var mr in root.GetComponentsInChildren<MeshRenderer>()){
    string k=mr.name.Substring(4);var src=mr.sharedMaterial;
    if(src.shader.name!="VanTu/Interior/Central bay localized")throw new Exception(mr.name+" "+src.shader.name);
    var m=new Material(src){name="F1 "+k+" finish"};
    m.SetVector("_Radiance0",src.GetVector("_Radiance0")*(560f/235f));
    if(maps.TryGetValue(k=="Pavers"||k=="Border"?"Floor":k,out var tex))m.SetTexture("_Transfer",tex);
    mr.sharedMaterial=Store(m,m.name);inventory.Add(mr.name+" "+AssetDatabase.GetAssetPath(src));
  }
  EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/materials.txt"),inventory);
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true));
 }
}
