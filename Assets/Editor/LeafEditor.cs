using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
public static class LeafEditor {
 public const string Dir="Assets/LeafDistanceStudy/", Main=Dir+"MP1Visit.unity";
 public static List<(MeshFilter filter,Mesh old,Mesh fresh)> Pairs(){var pairs=new List<(MeshFilter,Mesh,Mesh)>();foreach(var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){
 var lod=g.GetLODs();if(lod.Length!=2)continue;
 var high=lod[0].renderers.FirstOrDefault(r=>r.name.StartsWith("Grove_")&&r.name.EndsWith("_0_Sprigs"));
 var far=lod[1].renderers.FirstOrDefault(r=>r.name.StartsWith("Grove_")&&r.name.EndsWith("_1_Sprigs"));if(!high||!far)continue;
 if(high.transform.localToWorldMatrix!=far.transform.localToWorldMatrix)throw new Exception("foliage transforms differ "+g.name);
 if(!high.sharedMaterials.SequenceEqual(far.sharedMaterials))throw new Exception("materials differ");
 var f=far.GetComponent<MeshFilter>();var old=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/ApproachGrove/"+far.name+".asset");pairs.Add((f,old,high.GetComponent<MeshFilter>().sharedMesh));
 }return pairs;}
 public static void Prepare(){Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(HorizonEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);sc=EditorSceneManager.OpenScene(Main);
 var rows=new List<string>{"group,old,new,old_triangles,new_triangles,old_vertex,new_vertex,old_memory_editor,new_memory_editor,lod_size"};foreach(var p in Pairs()){
 rows.Add(FormattableString.Invariant($"{p.filter.transform.parent.name},{AssetDatabase.GetAssetPath(p.old)},{AssetDatabase.GetAssetPath(p.fresh)},{p.old.GetIndexCount(0)/3},{p.fresh.GetIndexCount(0)/3},{p.old.vertexCount},{p.fresh.vertexCount},{Profiler.GetRuntimeMemorySizeLong(p.old)},{Profiler.GetRuntimeMemorySizeLong(p.fresh)},{p.filter.GetComponentInParent<LODGroup>().size:F5}"));p.filter.sharedMesh=p.fresh;}
 File.WriteAllLines(Path.Combine(LeafSurvey.Root,"Reports/changes.csv"),rows);EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(LeafSurvey.Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true));
 EditorApplication.Exit(0);}
}
