using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class LotusMiddleLifecycle {
 const string Key="lotus.middle.lifecycle";static IEnumerator task;static int frame;static double end;
 static LotusMiddleLifecycle(){EditorApplication.update+=Tick;}
 public static void Run(){LotusMiddleEditor.ConfigureTest();EditorSceneManager.OpenScene(LotusMiddleEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Done(int code){LotusMiddleEditor.RestoreTest();SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+150;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}catch(Exception e){Debug.LogException(e);Done(5);}}
 static IEnumerator Go(UXApp app){
 app.enabled=false;var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();var eye=new GameObject("Lifecycle observer").transform;eye.position=new(0,1.65f,4-148);pond.observer=eye;
 var records=new List<string>{"stage,bound,loads,releases,middle_components,enabled_far,middle_meshes_loaded_editor"};var bandRows=new List<string>{"cycle,distance,expected,actual,triangles"};
 void Record(string id){var count=Resources.FindObjectsOfTypeAll<Mesh>().Count(m=>AssetDatabase.GetAssetPath(m).StartsWith(LotusMiddleEditor.Dir)&&AssetDatabase.GetAssetPath(m).EndsWith(".asset"));records.Add($"{id},{pond.Bound},{pond.loads},{pond.releases},{UnityEngine.Object.FindObjectsByType<LotusMiddleBand>(FindObjectsSortMode.None).Length},{pond.distant.Count(r=>r.enabled)},{count}");}
 for(int i=0;i<30;i++)yield return null;Record("spawn");
 for(int cycle=0;cycle<2;cycle++){
 eye.position=new(-37,1.65f,62-148);while(!pond.Bound)yield return null;var band=UnityEngine.Object.FindAnyObjectByType<LotusMiddleBand>();if(!band||band.targets.Length!=7)throw new Exception("detail binding");for(int i=0;i<5;i++)yield return null;Record("load-"+cycle);
 int idx=Array.FindIndex(band.targets,m=>m.name=="EastLanding");var source=band.full[idx].bounds;var worldCentre=band.targets[idx].transform.TransformPoint(source.center);float x=worldCentre.x+source.extents.x;bool near=false;
 foreach(float d in new[]{10f,5.9f,4.1f,3.9f,4.1f,5.9f,6.1f,5.9f,4.1f,3.9f}){
 eye.position=new(x+d,worldCentre.y,worldCentre.z);pond.Evaluate(eye.position);band.referenceOnly=false;band.Evaluate(eye.position);near=d<(near?6:4);bool high=band.targets[idx].sharedMesh==band.full[idx];if(high!=near)throw new Exception("hysteresis "+d);bandRows.Add(FormattableString.Invariant($"{cycle},{d:F2},{near},{high},{band.targets[idx].sharedMesh.GetIndexCount(0)/3}"));yield return null;
 }
 band.enabled=false;if(!band.targets.Select((f,i)=>f.sharedMesh==band.full[i]).All(x=>x))throw new Exception("disable restore");band.enabled=true;
 eye.position=new(0,1.65f,4-148);while(pond.Bound||SceneManager.GetSceneByName(PondResidency.Addon).isLoaded)yield return null;
 double t=EditorApplication.timeSinceStartup+3;while(EditorApplication.timeSinceStartup<t)yield return null;
 if(pond.distant.Any(x=>!x.enabled)||UnityEngine.Object.FindObjectsByType<LotusMiddleBand>(FindObjectsSortMode.None).Length!=0)throw new Exception("unload restore");Record("release-"+cycle);
 }
 if(pond.loads!=2||pond.releases!=2)throw new Exception("unexpected loads/releases");
 File.WriteAllLines(Path.Combine(LotusMiddleEditor.Root,"Reports/lifecycle.csv"),records);File.WriteAllLines(Path.Combine(LotusMiddleEditor.Root,"Reports/hysteresis.csv"),bandRows);
 }
}
