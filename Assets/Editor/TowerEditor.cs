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
public static class TowerEditor {
 public const string Dir="Assets/TowerSitingLab/",Main="Assets/TowerSitingLab/MP1Visit.unity", Module="MP1 | tower siting";
 public static string Root=>Environment.GetEnvironmentVariable("VT_TOWER");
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
  var sc=EditorSceneManager.OpenScene(EastShadeEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);
  sc=EditorSceneManager.OpenScene(Main);
  var parent=new GameObject(Module);
  var meshes=Read("tower.meshbin");var keys=new[]{"Stone","Brick","Fired"};
  var mats=new[]{"R36/Ashlar","AncestorStudy/Court brick","NorthCorners/Fired"}.Select(p=>AssetDatabase.LoadAssetAtPath<Material>("Assets/"+p+".mat")).ToArray();
  string brickPath=Dir+"Fired brick.mat";var brick=AssetDatabase.LoadAssetAtPath<Material>(brickPath);
  if(!brick){brick=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(brick,brickPath);}
  foreach(var suffix in new[]{"color","normal"}){
   string dest=Dir+"Brick-"+suffix+".png";File.Copy(Path.Combine(Root,"Modules","Brick-"+suffix+".png"),dest,true);AssetDatabase.ImportAsset(dest);
   var importer=(TextureImporter)AssetImporter.GetAtPath(dest);importer.textureType=suffix=="normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
   importer.sRGBTexture=suffix=="color";importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Repeat;importer.npotScale=TextureImporterNPOTScale.None;importer.anisoLevel=4;
   importer.SaveAndReimport();brick.SetTexture(suffix=="color"?"_BaseMap":"_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dest));
  }
  brick.EnableKeyword("_NORMALMAP");brick.SetFloat("_Smoothness",.11f);brick.SetFloat("_BumpScale",.55f);EditorUtility.SetDirty(brick);mats[1]=brick;
  var model=Place(parent.transform,"Five stage tower",meshes,keys,mats,new Vector3(0,0,-148));model.gameObject.layer=10;
  model.gameObject.AddComponent<MeshCollider>().sharedMesh=model.GetComponent<MeshFilter>().sharedMesh;
  SetSite(model.gameObject,"A");EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
  SetSite(model.gameObject,"B");if(!EditorSceneManager.SaveScene(sc,Dir+"WestGallerySite.unity",true))throw new IOException("B study scene");EditorSceneManager.OpenScene(Main);
 }
 public static void SetSite(GameObject model,string site){
  model.SetActive(site!="v46");model.transform.position=site=="B"?new Vector3(-54,0,173-148):new Vector3(-34,0,68-148);Physics.SyncTransforms();
 }
}


