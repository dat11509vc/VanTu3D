using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
public static class EntryCost {
 public static void Inspect(){
  var common=AssetDatabase.GetDependencies(LakesideBellEditor.Scenes,true).ToHashSet();
  var sc=EditorSceneManager.OpenScene(EntryEditor.Main);
  var root=sc.GetRootGameObjects().Single(g=>g.name=="MP1 | central bay finish");
  var meshes=root.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh).Distinct().ToArray();
  var materials=root.GetComponentsInChildren<MeshRenderer>().SelectMany(m=>m.sharedMaterials).Distinct().ToArray();
  var textures=materials.SelectMany(m=>m.GetTexturePropertyNames().Select(k=>m.GetTexture(k))).OfType<Texture>().Distinct().ToArray();
  var output=new List<string>{"kind,asset,path,used_in_v21,editor_native_bytes,triangles,width,height"};
  foreach(var m in meshes)output.Add($"mesh,{m.name},{AssetDatabase.GetAssetPath(m)},{common.Contains(AssetDatabase.GetAssetPath(m))},{Profiler.GetRuntimeMemorySizeLong(m)},{Enumerable.Range(0,m.subMeshCount).Sum(i=>(long)m.GetIndexCount(i))/3},,");
  foreach(var t in textures)output.Add($"texture,{t.name},{AssetDatabase.GetAssetPath(t)},{common.Contains(AssetDatabase.GetAssetPath(t))},{Profiler.GetRuntimeMemorySizeLong(t)},,{t.width},{t.height}");
  foreach(var m in materials)output.Add($"material,{m.name},{AssetDatabase.GetAssetPath(m)},{common.Contains(AssetDatabase.GetAssetPath(m))},{Profiler.GetRuntimeMemorySizeLong(m)},,,");
  if(root.GetComponentsInChildren<Light>(true).Length!=0)throw new Exception("unexpected realtime light");
  File.WriteAllLines(Path.Combine(EntryEditor.Root,"Reports","local-cost.csv"),output);
 }
}
