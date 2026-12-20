using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static class FrameFinishIntegration {
 public static void Run(){
  const string dir="Assets/FrameFinishStudy/",path=dir+"MP1Visit.unity";
  if(File.Exists(path))throw new Exception("Integrated scene already exists; no overwrite");
  var scene=EditorSceneManager.OpenScene("Assets/HighFrameStudy/MP1Visit.unity");
  var root=GameObject.Find("R35 exterior");var wood=root.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Facade__Wood"&&r.enabled);
  if(AssetDatabase.GetAssetPath(wood.sharedMaterial)!="Assets/HighFrameStudy/High frame.mat"||wood.bounds.max.y>18.5f)throw new Exception("high frame scope changed");
  var red=root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Facade__Redwood"&&f.GetComponent<MeshRenderer>().enabled);
  if(AssetDatabase.GetAssetPath(red.sharedMesh)!="Assets/R31/Facade__Redwood.asset")throw new Exception("mesh baseline changed");
  var corrected=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PorchJointStudy/BeamGrain.asset");if(!corrected||corrected.vertexCount!=907)throw new Exception("UV source missing");red.sharedMesh=corrected;
  Directory.CreateDirectory(dir);if(!EditorSceneManager.SaveScene(scene,path,true))throw new Exception("save integrated scene");AssetDatabase.SaveAssets();
  File.WriteAllText("E:/VanTuEvidence/HighFrameResponse/integration.json","{\"scene\":\""+path+"\",\"high_frame_material\":\"Assets/HighFrameStudy/High frame.mat\",\"corner_uv_mesh\":\"Assets/PorchJointStudy/BeamGrain.asset\",\"mesh_vertices\":907,\"scope\":\"Two existing renderer references changed on a copy. Source production v50 retained.\"}");EditorApplication.Exit(0);
 }
}
