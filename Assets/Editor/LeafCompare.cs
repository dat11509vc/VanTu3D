using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VanTu.UX00R02B;
[InitializeOnLoad] public static class LeafCompare {
 const string Key="leaf-compare";static IEnumerator task;static int frame;static double end;
 static LeafCompare(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene(LeafEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{
 if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+170;}
 if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}
 catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(4);}}
 static IEnumerator Go(UXApp app){
 for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
 var cam=new GameObject("plant comparison").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
 UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
 var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;
 var pairs=LeafEditor.Pairs();var main=GameObject.Find("Canopy 3").GetComponent<LODGroup>();var centre=main.transform.TransformPoint(main.localReferencePoint);
 float range=main.size*Mathf.Max(main.transform.lossyScale.x,main.transform.lossyScale.y)*QualitySettings.lodBias/(2*Mathf.Tan(55*Mathf.Deg2Rad/2)*main.GetLODs()[0].screenRelativeTransitionHeight);
 var log=new List<string>{FormattableString.Invariant($"range={range:F6};size={main.size:F6};bias={QualitySettings.lodBias:F3};centre={centre}")};
 foreach(var (id,d) in new[]{("near",range*.88f),("edge",range),("far",range*1.12f),("wide",range*1.4f)}){
 cam.transform.position=new(centre.x,1.65f,centre.z-d);cam.transform.LookAt(centre);course.Inspect(cam.transform.position);
 double settle=EditorApplication.timeSinceStartup+2;while(EditorApplication.timeSinceStartup<settle)yield return null;
 foreach(bool port in new[]{false,true}){
 foreach(var version in new[]{"old","fresh","high"}){
 foreach(var p in pairs){p.filter.sharedMesh=version=="old"?p.old:p.fresh; p.filter.GetComponentInParent<LODGroup>().ForceLOD(version=="high"?0:-1);}
 LeafSurvey.Photo(cam,id+"-"+version,port);
 }
 // Force both levels at exactly the same position; isolates switching from camera motion.
 foreach(int lvl in new[]{0,1})foreach(var version in new[]{"old","fresh"}){
 foreach(var p in pairs){p.filter.sharedMesh=version=="old"?p.old:p.fresh;p.filter.GetComponentInParent<LODGroup>().ForceLOD(lvl);}
 LeafSurvey.Photo(cam,id+"-"+version+"-lod"+lvl,port);
 }
 }
 log.Add(FormattableString.Invariant($"{id},{cam.transform.position.x:F4},{cam.transform.position.z+148:F4},{cam.transform.position.y:F4},{d:F4}"));
 foreach(var p in pairs)p.filter.GetComponentInParent<LODGroup>().ForceLOD(-1);
 }
 File.WriteAllLines(Path.Combine(LeafSurvey.Root,"Reports/cameras.txt"),log);
 }
}
