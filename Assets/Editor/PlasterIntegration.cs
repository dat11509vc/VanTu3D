using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Security.Cryptography;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static partial class PlasterReview {
 public static void Prepare(){
  if(File.Exists(Root+"plaster-jobs.csv")||!File.Exists(Root+"plaster-walk-complete.txt"))throw new Exception("Integration preflight");
  const string scenePath="Assets/NorthPorchStudy/MP1Visit.unity";
  var scene=EditorSceneManager.OpenScene(scenePath);var expected=new Dictionary<string,string>{
   {"Hall__Plaster","Assets/RearScreenLab/Retained.asset"},{"Facade__Plaster","Assets/R31/Facade__Plaster.asset"},
   {"Front_Lime","Assets/R36/Fold_Front_Lime.asset"},{"Roofs_Lime","Assets/R36/Fold_Roofs_Lime.asset"},{"Returns_Lime","Assets/GableApproach/Closed return infill.asset"}};
  var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
  var targets=all.Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&expected.ContainsKey(r.name)&&r.TryGetComponent<MeshFilter>(out var f)&&AssetDatabase.GetAssetPath(f.sharedMesh)==expected[r.name]).ToArray();
  if(targets.Length!=5||targets.Select(r=>r.name).Distinct().Count()!=5)throw new Exception("Unambiguous five targets required: "+string.Join(";",targets.Select(r=>r.name)));
  var old=new[]{"Assets/R35/Plaster.mat","Assets/R36/Lime.mat"}.Select(AssetDatabase.LoadAssetAtPath<Material>).ToArray();
  if(targets.Any(r=>r.sharedMaterials.Count(m=>old.Contains(m))!=1))throw new Exception("Exactly one material slot per target");
  var paths=new[]{"Assets/FrameCircuitStudy/Hall plaster original tone.mat","Assets/FrameCircuitStudy/Hall plaster warm tone.mat"};if(paths.Any(File.Exists))throw new Exception("Preserve prepared materials");
  SessionState.SetBool(Key+".trowel",true);var map=new Dictionary<Material,Material>();
  for(int i=0;i<2;i++){var m=new Material(old[i]);ConfigureMaterial(m,old[i]);m.name=Path.GetFileNameWithoutExtension(paths[i]);m.SetTexture("_MainTex",m.GetTexture("_BaseMap"));m.SetTexture("_MetallicGlossMap",null);AssetDatabase.CreateAsset(m,paths[i]);map.Add(old[i],m);}
  AssetDatabase.SaveAssets();
  var rows=new List<string>{"renderer_id,name,mesh,slot,old_guid,new_guid,new_material"};
  foreach(var r in targets){var id=GlobalObjectId.GetGlobalObjectIdSlow(r);if(id.targetObjectId==0)throw new Exception("No renderer file ID");var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)if(map.ContainsKey(mats[i]))rows.Add($"{id.targetObjectId},{r.name},{expected[r.name]},{i},{AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(mats[i]))},{AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(map[mats[i]]))},{AssetDatabase.GetAssetPath(map[mats[i]])}");}
  using var hash=SHA256.Create();File.WriteAllText(Root+"plaster-scene-before.sha256",BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(scenePath))).Replace("-","").ToLowerInvariant());
  File.WriteAllLines(Root+"plaster-jobs.csv",rows);EditorApplication.Exit(0);
 }
}
