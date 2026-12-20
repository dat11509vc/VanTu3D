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
public static class NorthCornersEditor {
 public const string Dir="Assets/NorthCorners/",Main="Assets/NorthCorners/MP1Visit.unity", Module="MP1 | north enclosure";
 public static string Root=>Environment.GetEnvironmentVariable("VT_NORTH_CORNERS");
 [Serializable] public class Box {public float x,X,y,Y,z,Z;}
 [Serializable] public class Shell {public Box[] contacts;}
 public static readonly string[] Scenes=EastWorksEditor.Scenes.Select(p=>p==EastWorksEditor.Main?Main:p).ToArray();
 [Serializable] public class Shape{public string tag;public float x,X,y,Y,h;}
 [Serializable] public class Layout{public Shape[] contacts;}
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
 static Material Finish(string key){
  var path=Dir+key+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
  foreach(var suffix in new[]{"color","normal"}){
   var dest=Dir+key+"-"+suffix+".png";File.Copy(Path.Combine(Root,"Modules",key+"-"+suffix+".png"),dest,true);AssetDatabase.ImportAsset(dest);
   var importer=(TextureImporter)AssetImporter.GetAtPath(dest);importer.textureType=suffix=="normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
   importer.sRGBTexture=suffix=="color";importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Repeat;importer.anisoLevel=4;
   var a=importer.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.format=TextureImporterFormat.ASTC_6x6;importer.SetPlatformTextureSettings(a);importer.SaveAndReimport();
   mat.SetTexture(suffix=="normal"?"_BumpMap":"_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dest));
  }
  mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.68f);mat.SetFloat("_Smoothness",.15f);mat.SetFloat("_Metallic",0);EditorUtility.SetDirty(mat);return mat;
 }
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(EastWorksEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);
  sc=EditorSceneManager.OpenScene(Main);

  var root=new GameObject(Module);
  var pack=Read("exterior.meshbin");
  var clay=Finish("Fired");var plaster=Finish("Render");var gravel=Finish("Margin");
  foreach(string key in new[]{"North0","North1","North2","North3","West","East","Verge"}){
   var mats=key=="Verge"?new[]{"Margin"}:new[]{"Brick","Fired","Lime","Stone"};
   Material Find(string id)=>id switch{"Margin"=>gravel,"Fired"=>clay,"Lime"=>plaster,"Stone"=>AssetDatabase.LoadAssetAtPath<Material>("Assets/R36/Ashlar.mat"),_=>AssetDatabase.LoadAssetAtPath<Material>("Assets/AncestorStudy/Court brick.mat")};
   var materials=mats.Select(Find).ToArray();
   var obj=Place(root.transform,key,pack,mats.Select(id=>key+"__"+id).ToArray(),materials,new Vector3(0,0,239.69f-148));
   obj.gameObject.layer=10;obj.gameObject.AddComponent<MeshCollider>().sharedMesh=obj.GetComponent<MeshFilter>().sharedMesh;

  }
  var app=UnityEngine.Object.FindAnyObjectByType<VanTu.UX00R02B.UXApp>();
  var specs=JsonUtility.FromJson<Layout>(File.ReadAllText(Path.Combine(Root,"Reports/layout.json"))).contacts;
  var guard=app.view.gameObject.AddComponent<RestPavilionCamera>();guard.app=app;
  guard.volumes=specs.Select(b=>new Bounds(new((b.x+b.X)/2,b.h/2,(b.y+b.Y)/2-148),new(b.X-b.x+.066f,b.h,b.Y-b.y+.066f))).ToArray();
  EditorSceneManager.SaveScene(sc);EditorBuildSettings.scenes=Scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();AssetDatabase.SaveAssets();
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)).OrderBy(k=>k));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;if(PlayerSettings.GetApplicationIdentifier(t)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int old=PlayerSettings.Android.bundleVersionCode;try{PlayerSettings.Android.bundleVersionCode=43;AssetDatabase.SaveAssets();
   var q=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_NorthCorners_v43_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),q.result+" errors="+q.totalErrors+" warnings="+q.totalWarnings);if(q.result!=BuildResult.Succeeded)throw new Exception("build "+q.result);
  }finally{PlayerSettings.Android.bundleVersionCode=old;AssetDatabase.SaveAssets();}
 }
}
