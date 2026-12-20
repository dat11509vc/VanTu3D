using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;

public static class NorthHallEditor {
 public const string Dir="Assets/NorthHall/", Main=Dir+"MP1Visit.unity",Close=Dir+"NT1Close.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,Close};
 public static string Root=>Environment.GetEnvironmentVariable("VT_NORTH_HALL");
 public static void ConfigureScenes()=>EditorBuildSettings.scenes=Scenes.Select(s=>new EditorBuildSettingsScene(s,true)).ToArray();
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(HallPostsEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException("copy of v16");sc=EditorSceneManager.OpenScene(Main);
  var src=EditorSceneManager.OpenScene(ToEditor.Main,OpenSceneMode.Additive);var nt=src.GetRootGameObjects().Single(o=>o.name=="NT1 | rear court proposal");
  SceneManager.MoveGameObjectToScene(nt,sc);EditorSceneManager.CloseScene(src,true);
  foreach(var t in nt.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("NT1 | rear grove")).ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
  nt.name="MP1 | NT1 north hall and approaches";var near=nt.transform.Find("House close");var far=nt.transform.Find("House distant");var lod=nt.GetComponent<LODGroup>();lod.enabled=false;lod.SetLODs(Array.Empty<LOD>());
  var residency=nt.AddComponent<NorthHallResidency>();residency.visitor=UnityEngine.Object.FindAnyObjectByType<UXApp>().actor.transform;residency.group=lod;residency.far=far.GetComponentsInChildren<MeshRenderer>(true);foreach(var f in residency.far)f.enabled=true;
  // Keep exact stair, ramp and landing collision permanently available, even during a rapid return.
  foreach(var collider in near.GetComponentsInChildren<MeshCollider>(true)){
   var old=collider.transform;var copy=new GameObject("Permanent contact "+old.name);copy.layer=old.gameObject.layer;copy.transform.SetParent(nt.transform,false);copy.transform.SetPositionAndRotation(old.position,old.rotation);copy.transform.localScale=old.lossyScale;copy.AddComponent<MeshCollider>().sharedMesh=collider.sharedMesh;UnityEngine.Object.DestroyImmediate(collider);
  }
  near.SetParent(null,true);var addon=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.MoveGameObjectToScene(near.gameObject,addon);near.name="NT1 | close exterior";near.gameObject.SetActive(false);
  foreach(var f in near.GetComponentsInChildren<MeshRenderer>(true))f.enabled=true;
  if(near.GetComponentsInChildren<Collider>(true).Length!=0||nt.transform.Find("Rear__Brick")==null)throw new Exception("residency split");
  EditorSceneManager.SaveScene(addon,Close);EditorSceneManager.CloseScene(addon,true);EditorSceneManager.SaveScene(sc);
  ConfigureScenes();AssetDatabase.SaveAssets();var deps=AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k);
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),deps);
 }
 public static void Build(){
  ConfigureScenes();var target=NamedBuildTarget.Android;
  if(PlayerSettings.GetApplicationIdentifier(target)!="com.vantu.mp1.arrival"||PlayerSettings.productName!="Vân Tự MP1"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("wrong production identity or ABI");
  int old=PlayerSettings.Android.bundleVersionCode;try{
   PlayerSettings.Android.bundleVersionCode=17;AssetDatabase.SaveAssets();
   var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_NorthHall_v17_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings);if(result.result!=BuildResult.Succeeded||result.totalErrors!=0)throw new Exception("v17 APK");
  } catch {PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
