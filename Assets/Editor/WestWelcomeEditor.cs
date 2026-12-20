using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class WestWelcomeEditor {
 public const string Dir="Assets/WestWelcome/",Main=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close,WestBaysEditor.Close};
 public static string Root=>Environment.GetEnvironmentVariable("VT_WEST_WELCOME");
 public static void ConfigureScenes()=>EditorBuildSettings.scenes=Scenes.Select(k=>new EditorBuildSettingsScene(k,true)).ToArray();
 public static void Prepare(){
  var scene=EditorSceneManager.OpenScene(InnerTiesEditor.Main);
  if(!EditorSceneManager.SaveScene(scene,Main,true))throw new Exception("base copy");scene=EditorSceneManager.OpenScene(Main);
  var render=GameObject.Find("WELCOME__Lime").GetComponent<MeshRenderer>();var contact=GameObject.Find("contact WELCOME service body").GetComponent<Collider>();
  if(!render.enabled||!contact.enabled)throw new Exception("base body");render.enabled=false;contact.enabled=false;
  var study=EditorSceneManager.OpenScene(WelcomeEditor.Main,OpenSceneMode.Additive);
  var sw=study.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<WelcomeComparison>(true)).Single();var porch=sw.porch;
  porch.transform.SetParent(null,true);SceneManager.MoveGameObjectToScene(porch,scene);porch.name="MP1 | west visitor porch";porch.SetActive(true);EditorSceneManager.CloseScene(study,true);
  var boxes=porch.GetComponentsInChildren<BoxCollider>();if(boxes.Length!=26)throw new Exception("contact count");
  // The seven post shoes, walls and furniture share the already installed camera solver.
  var fix=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();var bounds=fix.gateEnvelopes.ToList();
  foreach(var box in boxes.Where(q=>q.bounds.max.y>.7f))bounds.Add(box.bounds);
  bounds.Add(new Bounds(new Vector3(-55.44f,2.10f,26.40f-148),new Vector3(.78f,1.24f,1.83f)));
  fix.gateEnvelopes=bounds.ToArray();ReadingLamp(porch);LineSoffit();EditorSceneManager.SaveScene(scene);
  ConfigureScenes();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  ConfigureScenes();var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.productName!="Vân Tự MP1"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("release config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=34;AssetDatabase.SaveAssets();var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_WestWelcome_v34_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);if(b.result!=BuildResult.Succeeded||b.totalErrors>0)throw new Exception("v34 build");
  }catch{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();throw;}
 }
}
