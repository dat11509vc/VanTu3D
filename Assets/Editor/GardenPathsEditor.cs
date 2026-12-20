using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class GardenPathsEditor {
 public const string Dir="Assets/GardenPathsLab/",Main=Dir+"Paths.unity";
 public static void Dependencies(){System.IO.File.WriteAllLines(System.IO.Path.Combine(Environment.GetEnvironmentVariable("VT_GARDEN_PATHS"),"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true));}
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(GardenCameraEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception(Main);
  sc=EditorSceneManager.OpenScene(Main);var narrow=new GameObject("Garden paths | narrow");
  var full=new GameObject("Garden paths | SC1 paving");
  var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/AncestorStudy/Court brick.mat");
  if(!mat)throw new Exception("brick material");
  foreach(int sign in new[]{-1,1}){
   string side=sign<0?"West":"East";
   var existing=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/SouthCourtStudy/SC1_"+side+"__Brick.asset");
   if(!existing)throw new Exception(side);
   void Add(GameObject parent,Mesh mesh){var o=new GameObject(mesh.name);o.transform.SetParent(parent.transform,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;}
   Add(full,existing);
   // A shared line of brickwork continues across the 90-degree turn and stops at the existing stone paths.
   var vs=new List<Vector3>();var uv=new List<Vector2>();var idx=new List<int>();
   foreach(var (l,h,b,t) in new[]{(6f,28.5f,10f,13f),(28.5f,31.5f,10f,38f)}){
    int n=vs.Count;float x=Math.Min(sign*l,sign*h),X=Math.Max(sign*l,sign*h);
    foreach(var q in new[]{new Vector2(x,b),new(X,b),new(X,t),new(x,t)}){vs.Add(new(q.x,.003f,q.y-148));uv.Add(q/1.32f);}
    idx.AddRange(new[]{n,n+2,n+1,n,n+3,n+2});
   }
   var m=new Mesh{name="GardenRibbon"+side};m.SetVertices(vs);m.SetUVs(0,uv);m.SetTriangles(idx,0);m.RecalculateNormals();m.RecalculateTangents();
   AssetDatabase.CreateAsset(m,Dir+m.name+".asset");Add(narrow,m);
  }
  full.SetActive(false);EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
 }
}
