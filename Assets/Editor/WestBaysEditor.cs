using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;
using System;
using System.Linq;
using System.IO;

public static class WestBaysEditor {
 public const string Dir="Assets/WestBays/",Main=Dir+"MP1Visit.unity",Close=Dir+"W1Frame.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,Close};
 public static string Root=>Environment.GetEnvironmentVariable("VT_WEST_BAYS");
 public static void ConfigureScenes()=>EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(NorthElevationEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException("copy v18");sc=EditorSceneManager.OpenScene(Main);
  var root=new GameObject("MP1 | west gallery W1");var stream=root.AddComponent<WestBayStream>();stream.visitor=UnityEngine.Object.FindAnyObjectByType<UXApp>().actor.transform;stream.display=root.AddComponent<LODGroup>();stream.display.enabled=false;
  stream.distant=new[]{"Clay","Granite","Timber"}.Select(k=>GameObject.Find("GALLERY_W__"+k).GetComponent<MeshRenderer>()).ToArray();
  var obsolete=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.name.StartsWith("contact GALLERY_W column")&&b.bounds.center.z>=-25.01f&&b.bounds.center.z<=-9.99f).ToArray();
  if(obsolete.Length!=8||obsolete.Any(b=>!b.enabled))throw new Exception("previous contacts");foreach(var c in obsolete)c.enabled=false;
  var src=EditorSceneManager.OpenScene(WestEditor.Main,OpenSceneMode.Additive);
  var kit=src.GetRootGameObjects().Single(o=>o.name=="West gallery | three bays under review");SceneManager.MoveGameObjectToScene(kit,sc);EditorSceneManager.CloseScene(src,true);
  var colliders=kit.GetComponentsInChildren<Collider>(true);if(colliders.Length!=16)throw new Exception("W1 contacts "+colliders.Length);
  foreach(var c in colliders)c.transform.SetParent(root.transform,true);
  var near=kit.GetComponentsInChildren<MeshRenderer>(true);if(near.Length!=11)throw new Exception("W1 finish groups "+near.Length);
  // W1 and NT1 use identical fired floor maps. Reuse the signed MP1 material after comparing the authoring sources.
  var tile=near.Single(n=>n.name=="Gallery__Pavers");var original=tile.sharedMaterial;var shared=AssetDatabase.LoadAssetAtPath<Material>("Assets/AncestorStudy/Court brick.mat");
  foreach(string k in new[]{"_BaseMap","_BumpMap"}){
   string a=AssetDatabase.GetAssetPath(original.GetTexture(k)),b=AssetDatabase.GetAssetPath(shared.GetTexture(k));if(!File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b)))throw new Exception("paver source mismatch");
  }
  // Smoothness and relief scale belong to the approved W1. Keep its settings while sharing only texture storage.
  var floor=new Material(original){name="W1 fired floor"};floor.SetTexture("_BaseMap",shared.GetTexture("_BaseMap"));floor.SetTexture("_BumpMap",shared.GetTexture("_BumpMap"));string mp=Dir+"W1 fired floor.mat";var old=AssetDatabase.LoadAssetAtPath<Material>(mp);
  if(old){EditorUtility.CopySerialized(floor,old);UnityEngine.Object.DestroyImmediate(floor);floor=old;}else AssetDatabase.CreateAsset(floor,mp);tile.sharedMaterial=floor;
  var addon=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.MoveGameObjectToScene(kit,addon);kit.name="W1 | three bays and seats";kit.SetActive(false);
  foreach(var o in near)o.enabled=true;EditorSceneManager.SaveScene(addon,Close);EditorSceneManager.CloseScene(addon,true);EditorSceneManager.SaveScene(sc);ConfigureScenes();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  ConfigureScenes();var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.productName!="Vân Tự MP1"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("release config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=19;AssetDatabase.SaveAssets();var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_WestBays_v19_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);if(b.result!=BuildResult.Succeeded||b.totalErrors>0)throw new Exception("v19 build");}
  catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
