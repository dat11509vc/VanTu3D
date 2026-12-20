using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
public static class GateWingsEditor{
 public const string Dir="Assets/GateWingsLab/",Main=Dir+"Trial.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_GATE_WINGS");
 public static readonly string[] Scenes=new[]{Main}.Concat(DepartureEditor.Scenes.Skip(1)).ToArray();
 public static void Prepare(){
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(DepartureEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);sc=EditorSceneManager.OpenScene(Main);
  var origin=EditorSceneManager.OpenScene(SouthEditor.Main,OpenSceneMode.Additive);
  var group=origin.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="SC1 | two garden wings");
  group.SetParent(null,true);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(group.gameObject,sc);group.gameObject.SetActive(true);
  EditorSceneManager.CloseScene(origin,true);group.name="SC1 | garden walls only";
  foreach(string side in new[]{"East","West"}){var floor=group.Find("SC1_"+side+"__Brick");if(!floor)throw new Exception("brick selection");UnityEngine.Object.DestroyImmediate(floor.gameObject);}
  var lods=group.GetComponentsInChildren<LODGroup>(true);
  if(lods.Length!=2||lods.Any(l=>l.GetLODs().Length!=2||l.GetLODs().Any(x=>x.renderers.Length!=1||!x.renderers[0])))throw new Exception("lattice LOD");
  var boxes=group.GetComponentsInChildren<BoxCollider>(true);if(boxes.Any(c=>!c.enabled||c.gameObject.layer!=10))throw new Exception("contact scope");
  var meshes=group.GetComponentsInChildren<MeshFilter>(true);if(meshes.Length!=10)throw new Exception("wing surfaces");
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/walls.txt"),meshes.Select(f=>f.name+" "+f.sharedMesh.GetIndexCount(0)/3).Concat(new[]{"contacts "+boxes.Length}));
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;string id=PlayerSettings.GetApplicationIdentifier(t),label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
  try{PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.gatewings");PlayerSettings.productName="Vân Tự · Hai cánh tam quan";PlayerSettings.Android.bundleVersionCode=1;
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ABI");
   var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_GateWings_SC1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);if(b.result!=BuildResult.Succeeded)throw new Exception("build");}
  finally{PlayerSettings.productName=label;PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.Android.bundleVersionCode=code;AssetDatabase.SaveAssets();}
 }
}
