using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static class PorchJointSurvey {
 public const string Root="D:/SOURCE/VanTu3D/Docs/Programme/PorchJoinery";
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/EaveResponseStudy/MP1Visit.unity");
  var rows=new List<string>{"object,mesh,material,vertices,triangles,minx,miny,minz,maxx,maxy,maxz"};
  foreach(var name in new[]{"Facade__Wood","Facade__Redwood","Front_Timber","Front_Redwood"}){
   var r=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(x=>x.name==name&&x.enabled);
   if(r.localToWorldMatrix!=Matrix4x4.identity)throw new Exception("matrix not identity "+name);
   var mesh=r.GetComponent<MeshFilter>().sharedMesh;var d=PlinthContinuityEditor.Read(mesh);PlinthContinuityEditor.Write(d,Root+"/Models/"+name+".bin");
   var b=r.bounds;rows.Add(FormattableString.Invariant($"{name},{AssetDatabase.GetAssetPath(mesh)},{AssetDatabase.GetAssetPath(r.sharedMaterial)},{mesh.vertexCount},{d.ix.Sum(a=>a.Length)/3},{b.min.x},{b.min.y},{b.min.z},{b.max.x},{b.max.y},{b.max.z}"));
  }File.WriteAllLines(Root+"/Reports/sources.csv",rows);EditorApplication.Exit(0);
 }
}
