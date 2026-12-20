using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;

[InitializeOnLoad] public static class RoofPatchAudit {
 const string Key="roof.patch.audit"; static int waits;
 static RoofPatchAudit(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/EaveResponseStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){
  if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
  try {
   var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready||++waits<30)return;
   var c=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();
   var rows=new List<string>{"station,patch,cx,cy,cz,sx,sy,sz,distance_to_bounds_m,threshold_m,enabled_after_inspect,active_in_hierarchy"};
   foreach(var sample in new[]{("axis",new Vector3(0,1.65f,-41)),("court",new Vector3(23,1.65f,-8)),("flank",new Vector3(42,1.65f,6)),("front_porch",new Vector3(0,5.28f,19)),("east_porch",new Vector3(25,5.28f,34)),("west_porch",new Vector3(-25,5.28f,34))}){
    c.Inspect(sample.Item2);
    foreach(var p in c.patches){var b=p.bounds;rows.Add(FormattableString.Invariant($"{sample.Item1},{p.name},{b.center.x},{b.center.y},{b.center.z},{b.size.x},{b.size.y},{b.size.z},{Mathf.Sqrt(b.SqrDistance(sample.Item2))},35,{p.enabled},{p.gameObject.activeInHierarchy}"));}
   }
   File.WriteAllLines(RoofReadability.Root+"/Reports/patch-distances.csv",rows);
   SessionState.EraseBool(Key);EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}
 }
}
