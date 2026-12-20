#if ARCHIVED_R33_PROOF
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static partial class R30Editor {
 public static void Measure(){
    EditorSceneManager.OpenScene(File.Exists("Assets/R31/MainHall.unity")?"Assets/R31/MainHall.unity":"Assets/R30/Approach.unity");
    SessionState.SetBool("R30CameraReview",false);
    SessionState.SetFloat("R30T",(float)EditorApplication.timeSinceStartup+300);
    SessionState.SetBool("R30Run",true);EditorApplication.EnterPlaymode();
 }
}

#endif
