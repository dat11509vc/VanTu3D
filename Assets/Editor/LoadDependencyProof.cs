using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.Profiling;
public static class LoadDependencyProof {
 public static void Run(){
  const string root="E:/VanTuEvidence/SceneLoadAudit";
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  string baseline="Assets/InnerRoofStudy/MP1Visit.unity",candidate="Assets/LoadAuditCandidate/MP1Visit.unity";
  var a=AssetDatabase.GetDependencies(baseline,true);var b=AssetDatabase.GetDependencies(candidate,true);
  File.WriteAllLines(root+"/unity-baseline-dependencies.txt",a);File.WriteAllLines(root+"/unity-candidate-dependencies.txt",b);
  var removed=a.Except(b).Where(p=>p!=baseline).OrderBy(p=>p).ToArray();var added=b.Except(a).Where(p=>p!=candidate).ToArray();
  var expected=new[]{"Assets/R31/TileNearLOWER__Burnt.asset","Assets/R31/TileNearMIDDLE__Burnt.asset","Assets/R31/TileNearUPPER__Burnt.asset"}.OrderBy(p=>p).ToArray();
  if(!removed.SequenceEqual(expected)||added.Length!=0)throw new Exception("Unexpected dependency delta "+string.Join(";",removed)+" added "+string.Join(";",added));
  var rows=new List<string>{"asset,vertices,index_count,readable,profiler_native_object_bytes"};
  foreach(string path in removed){
   var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh)throw new Exception("Missing mesh "+path);long indices=0;for(int i=0;i<mesh.subMeshCount;i++)indices+=mesh.GetIndexCount(i);
   rows.Add($"{path},{mesh.vertexCount},{indices},{mesh.isReadable},{Profiler.GetRuntimeMemorySizeLong(mesh)}");
  }
  File.WriteAllLines(root+"/unity-mesh-metrics.csv",rows);
  File.WriteAllText(root+"/unity-dependency-complete.txt",$"Source closure {a.Length}; candidate closure {b.Length}; exactly three obsolete mesh assets removed from serialized dependency closure. Empty scene, no Play Mode, no visual or device test. Native object metrics are Editor headless observations, not Android memory savings.\n");
 }
}
