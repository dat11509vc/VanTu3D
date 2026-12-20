using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
public static class ExitEditor {
 public const string Main="Assets/ExitWalkLab/Trial.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_EXIT_WALK");
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(RearHallEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);sc=EditorSceneManager.OpenScene(Main);
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();var fix=app.view.gameObject.AddComponent<HallCameraClearance>();fix.controller=app;
  fix.obstacles=new[]{"CB1 Body","CB1 Stand"}.Select(k=>GameObject.Find(k).GetComponent<MeshFilter>()).ToArray();
  EditorSceneManager.SaveScene(sc);File.WriteAllLines(Path.Combine(Root,"Reports/bounds.txt"),fix.obstacles.Select(m=>m.name+" "+m.GetComponent<MeshRenderer>().bounds));
 }
}
