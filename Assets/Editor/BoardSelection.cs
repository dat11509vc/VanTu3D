using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class BoardSelection {
 public static void Save(){
  string dst=BoardEditor.Dir+"PlanedPorch.unity";
  var sc=EditorSceneManager.OpenScene(BoardEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,dst,true))throw new IOException(dst);
  sc=EditorSceneManager.OpenScene(dst);
  var mf=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Facade__Wood"&&f.GetComponent<MeshRenderer>().enabled);
  mf.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(BoardEditor.Dir+"Facade verified ledger copy.asset");
  var meshes=Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None);
  var boards=meshes.Single(f=>f.name=="Porch study | planed boards");boards.gameObject.SetActive(true);
  var high=meshes.Single(f=>f.name=="Porch study | jointed ceiling boards");Object.DestroyImmediate(high.gameObject);
  if(!mf.sharedMesh||boards.sharedMesh.triangles.Length/3!=1176)throw new IOException("board set");
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
 }
}
