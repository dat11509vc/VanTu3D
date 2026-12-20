using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Profiling;
public static class LotusMiddleEditor {
 public const string Dir="Assets/LotusMiddleStudy/",Main=Dir+"MP1Visit.unity",Detail=Dir+"LotusDetail.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_LOTUS_MIDDLE");
 public static void Prepare(){
 Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var meshes=new Dictionary<string,Mesh>();var rows=new List<string>{"name,vertices,triangles,memory_editor,vertex_index_bytes,minimum_tangent_length"};
 using(var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules/middle.bin")))){
 int groups=rd.ReadInt32();for(int j=0;j<groups;j++){
 string key=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var ids=new int[ni];
 for(int i=0;i<nv;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();v[i]=new(x,z,y-148);n[i]=new(a,c,b);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());}
 for(int i=0;i<ni;i+=3){ids[i]=rd.ReadInt32();ids[i+2]=rd.ReadInt32();ids[i+1]=rd.ReadInt32();}
 var m=new Mesh{name=key+" middle",vertices=v,normals=n,uv=uv,triangles=ids};m.RecalculateBounds();m.RecalculateTangents();if(m.tangents.Any(t=>!float.IsFinite(t.sqrMagnitude)))throw new Exception("invalid tangent "+key);
 float min=m.tangents.Min(t=>new Vector3(t.x,t.y,t.z).magnitude);if(min<.9f)throw new Exception("zero tangent "+key);m.UploadMeshData(true);string path=Dir+key+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);m=old;}else AssetDatabase.CreateAsset(m,path);
 meshes[key]=m;rows.Add(FormattableString.Invariant($"{key},{nv},{ni/3},{Profiler.GetRuntimeMemorySizeLong(m)},{nv*48+ni*2},{min:F6}"));
 }if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("trailing input");}
 var sc=EditorSceneManager.OpenScene("Assets/LotusPond/LotusDetail.unity");if(!EditorSceneManager.SaveScene(sc,Detail,true))throw new IOException(Detail);sc=EditorSceneManager.OpenScene(Detail);
 var root=sc.GetRootGameObjects().Single();var band=root.AddComponent<LotusMiddleBand>();band.targets=root.GetComponentsInChildren<MeshFilter>().OrderBy(x=>x.name).ToArray();band.full=band.targets.Select(x=>x.sharedMesh).ToArray();band.middle=band.targets.Select(x=>meshes[x.name]).ToArray();EditorSceneManager.SaveScene(sc);
 sc=EditorSceneManager.OpenScene(LeafEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);
 AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/mesh-unity.csv"),rows);File.WriteAllLines(Path.Combine(Root,"Reports/dependencies.txt"),AssetDatabase.GetDependencies(new[]{Main,Detail},true));EditorApplication.Exit(0);
 }
 // Only the test player build-list chooses which LotusDetail scene the unchanged loader sees.
 public static void ConfigureTest(){
  string file=Path.Combine(Root,"Reports/build-settings-before.txt");if(File.Exists(file))throw new Exception("Unrestored previous test settings");
  File.Copy("ProjectSettings/EditorBuildSettings.asset",file);EditorBuildSettings.scenes=GableApproachEditor.Scenes.Select(p=>new EditorBuildSettingsScene(p==GableApproachEditor.Product?Main:p=="Assets/LotusPond/LotusDetail.unity"?Detail:p,true)).ToArray();
 }
 public static void RestoreTest(){string file=Path.Combine(Root,"Reports/build-settings-before.txt");if(File.Exists(file)){File.Copy(file,"ProjectSettings/EditorBuildSettings.asset",true);File.Move(file,Path.Combine(Root,"Reports/build-settings-restored-"+DateTime.UtcNow.Ticks+".txt"));}}
}
