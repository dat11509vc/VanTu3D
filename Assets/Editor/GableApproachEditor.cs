using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine.Rendering;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class GableApproachEditor {
 public const string Dir="Assets/GableApproach/",Main="Assets/GableApproach/Approach.unity", Module="Exterior return | infill study";
 public static string Root=>Environment.GetEnvironmentVariable("VT_GABLE_APPROACH");
 [Serializable] public class Box {public float x,X,y,Y,z,Z;}
 [Serializable] public class Shell {public Box[] contacts;}
 sealed class Piece {public Vector3[] v,n; public Vector2[] uv; public int[] ids;}
 static Dictionary<string,Piece> Read(string name){
  using var file=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules",name)));var result=new Dictionary<string,Piece>();
  int groups=file.ReadInt32();
  for(int g=0;g<groups;g++){var key=Encoding.UTF8.GetString(file.ReadBytes(file.ReadInt32()));int count=file.ReadInt32(),ni=file.ReadInt32();var mesh=new Piece{v=new Vector3[count],n=new Vector3[count],uv=new Vector2[count],ids=new int[ni]};
   for(int i=0;i<count;i++){var x=file.ReadSingle();var y=file.ReadSingle();var z=file.ReadSingle();mesh.v[i]=new(x,z,y-148);var a=file.ReadSingle();var b=file.ReadSingle();var c=file.ReadSingle();mesh.n[i]=new(a,c,b);mesh.uv[i]=new(file.ReadSingle(),file.ReadSingle());}
   for(int i=0;i<ni;i+=3){mesh.ids[i]=file.ReadInt32();mesh.ids[i+2]=file.ReadInt32();mesh.ids[i+1]=file.ReadInt32();}result.Add(key,mesh);
  }if(file.BaseStream.Position!=file.BaseStream.Length)throw new IOException(name);return result;
 }
 static MeshRenderer Place(Transform parent,string label,Dictionary<string,Piece> pieces,string[] keys,Material[] materials,Vector3 origin){
  if(materials.Any(m=>!m))throw new Exception("missing material: "+label);
  var m=new Mesh{name=label,indexFormat=IndexFormat.UInt32};var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var sub=new List<int[]>();var offsets=new List<int>();
  foreach(var k in keys){var part=pieces[k];int start=vertices.Count;vertices.AddRange(part.v.Select(v=>v-origin));normals.AddRange(part.n);uv.AddRange(part.uv);if(part.ids.Any(i=>i<0||i>=part.v.Length))throw new Exception("section indices "+k);sub.Add(part.ids);offsets.Add(start);}
  if(keys.All(k=>pieces[k].v.Length<=65535))m.indexFormat=IndexFormat.UInt16;
  m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uv);m.subMeshCount=sub.Count;for(int i=0;i<sub.Count;i++)m.SetTriangles(sub[i],i,false,offsets[i]);
  for(int i=0;i<sub.Count;i++)if(!m.GetTriangles(i,true).SequenceEqual(sub[i].Select(index=>index+offsets[i])))throw new Exception("base vertex round trip "+label);m.RecalculateBounds();m.RecalculateTangents();
  if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(label+" invalid tangents");m.UploadMeshData(true);
  var path=Dir+label+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);m=old;}else AssetDatabase.CreateAsset(m,path);
  var o=new GameObject(label);o.transform.SetParent(parent,false);o.transform.position=origin;o.AddComponent<MeshFilter>().sharedMesh=m;
  var renderer=o.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;return renderer;
 }
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(PorchBoardsEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);
  sc=EditorSceneManager.OpenScene(Main);
  var returns=GameObject.Find("R36 exterior workshop");
  MeshFilter Filter(string m)=>returns.transform.Find("Returns_"+m).GetComponent<MeshFilter>();
  var lime=Filter("Lime");if(lime.transform.localToWorldMatrix!=Matrix4x4.identity)throw new Exception("return transform");
  // The north elevation already owns its own meshes on v44. Compare the remaining triangle soup before retiring it.
  string[] Surface(Mesh mesh){
   using var data=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
   var m=data[0];using var vs=new Unity.Collections.NativeArray<Vector3>(m.vertexCount,Unity.Collections.Allocator.Temp);
   using var ix=new Unity.Collections.NativeArray<int>(m.GetSubMesh(0).indexCount,Unity.Collections.Allocator.Temp);m.GetVertices(vs);m.GetIndices(ix,0,true);
   var list=new List<string>();string Point(Vector3 p)=>FormattableString.Invariant($"{p.x:R}/{p.y:R}/{p.z:R}");
   for(int i=0;i<ix.Length;i+=3)list.Add(string.Join("|",new[]{Point(vs[ix[i]]),Point(vs[ix[i+1]]),Point(vs[ix[i+2]])}.OrderBy(x=>x)));
   return list.OrderBy(x=>x).ToArray();
  }
  var old=Surface(lime.sharedMesh);
  var expected=new[]{"East","West"}.SelectMany(n=>Surface(AssetDatabase.LoadAssetAtPath<Mesh>("Assets/R36/"+n+"__Lime.asset"))).OrderBy(x=>x).ToArray();
  if(!old.SequenceEqual(expected))throw new Exception($"surface mismatch {old.Length} vs {expected.Length}");
  lime.GetComponent<MeshRenderer>().enabled=false;
  File.WriteAllText(Path.Combine(Root,"Reports/original.txt"),$"{old.Length} triangles equal East + West originals. North is managed separately.");  var root=new GameObject(Module);
  var pack=Read("exterior.meshbin");
  foreach(var key in pack.Keys.OrderBy(k=>k)){
   var mat=Filter(key.Split(new[]{"__"},StringSplitOptions.None)[1]).GetComponent<MeshRenderer>().sharedMaterial;
   var obj=Place(root.transform,key,pack,new[]{key},new[]{mat},Vector3.zero);
   if(key.Contains("Wall")){obj.gameObject.layer=10;obj.gameObject.AddComponent<MeshCollider>().sharedMesh=obj.GetComponent<MeshFilter>().sharedMesh;}
  }
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
 }
 public const string Product=Dir+"MP1Visit.unity";
 public static readonly string[] Scenes=PorchBoardsEditor.Scenes.Select(p=>p==PorchBoardsEditor.Main?Product:p).ToArray();
 public static void Integrate(){
  var sc=EditorSceneManager.OpenScene(PorchBoardsEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Product,true))throw new IOException(Product);sc=EditorSceneManager.OpenScene(Product);
  var f=GameObject.Find("R36 exterior workshop").transform.Find("Returns_Lime").GetComponent<MeshFilter>();
  var mat=f.GetComponent<MeshRenderer>().sharedMaterial;var parts=Read("returns.meshbin");var keys=parts.Keys.OrderBy(k=>k).ToArray();
  var packed=new Piece{v=keys.SelectMany(k=>parts[k].v).ToArray(),n=keys.SelectMany(k=>parts[k].n).ToArray(),uv=keys.SelectMany(k=>parts[k].uv).ToArray()};
  int offset=0;var ids=new List<int>();foreach(var key in keys){ids.AddRange(parts[key].ids.Select(i=>i+offset));offset+=parts[key].v.Length;}
  packed.ids=ids.ToArray();
  var mesh=Place(f.transform.parent,"Closed return infill",new Dictionary<string,Piece>{{"Both",packed}},new[]{"Both"},new[]{mat},Vector3.zero);
  f.sharedMesh=mesh.GetComponent<MeshFilter>().sharedMesh;UnityEngine.Object.DestroyImmediate(mesh.gameObject);
  // The assembly already has walk barriers for posts, shutters and walls. Add the outward splayed rim as an exact collision receiver.
  if(f.GetComponent<Collider>())throw new Exception("inherited collider on return batch");
  f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
  EditorSceneManager.SaveScene(sc);EditorBuildSettings.scenes=Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 } public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=45;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_GableApproach_v45_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }finally{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();}
 }
}

