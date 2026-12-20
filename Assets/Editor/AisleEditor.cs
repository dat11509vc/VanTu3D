using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AisleEditor {
 public const string Dir="Assets/AisleLab/",Main=Dir+"SideAisles.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_AISLE");
 static T Store<T>(T obj) where T:UnityEngine.Object{
  string path=Dir+obj.name+".asset";var before=AssetDatabase.LoadAssetAtPath<T>(path);
  if(!before){AssetDatabase.CreateAsset(obj,path);return obj;}
  EditorUtility.CopySerialized(obj,before);UnityEngine.Object.DestroyImmediate(obj);return before;
 }
 static GameObject ReadSurface(GameObject root,string k,BinaryReader data){
   int nv=data.ReadInt32(),ni=data.ReadInt32();var vertices=new Vector3[nv];var uv=new Vector2[nv];var indices=new int[ni];
   for(int i=0;i<nv;i++){float x=data.ReadSingle(),y=data.ReadSingle(),z=data.ReadSingle();vertices[i]=new(x,z,y-148);uv[i]=new(data.ReadSingle(),data.ReadSingle());}
   for(int i=0;i<ni;i+=3){indices[i]=data.ReadInt32();indices[i+2]=data.ReadInt32();indices[i+1]=data.ReadInt32();}
   var mesh=new Mesh{name="SA1 "+k,vertices=vertices,uv=uv,triangles=indices};mesh.RecalculateNormals();mesh.RecalculateTangents();if(mesh.normals.Any(n=>n.y<.999f))throw new Exception("winding");mesh=Store(mesh);
   var o=new GameObject(mesh.name);o.transform.SetParent(root.transform,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;
   return o;
 }
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(HallFocusEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("copy v30");sc=EditorSceneManager.OpenScene(Main);
  var root=new GameObject("SA1 | two interior aisles");
  var img=new Texture2D(384,160,TextureFormat.RGBAHalf,false,true){name="SA1 floor lamps",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
  img.LoadRawTextureData(File.ReadAllBytes(Path.Combine(Root,"Models/irradiance.half")));img.Apply(false,true);img=Store(img);
  var shader=Shader.Find("VanTu/Interior/Side aisle finish");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("shade");
  using var data=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/aisles.bin")));
  foreach(string k in new[]{"Clay","Stone"}){
   var o=ReadSurface(root,k,data);var mesh=o.GetComponent<MeshFilter>().sharedMesh;
   var mat=new Material(GameObject.Find(k=="Clay"?"CB1 Pavers":"CB1 Border").GetComponent<MeshRenderer>().sharedMaterial){name="SA1 "+k+" finish"};mat.shader=shader;mat.EnableKeyword("_LOCAL_FLOOR");mat.SetTexture("_Transfer",img);
   o.AddComponent<MeshRenderer>().sharedMaterial=Store(mat);o.layer=10;o.AddComponent<MeshCollider>().sharedMesh=mesh;
  }
  if(data.BaseStream.Position!=data.BaseStream.Length)throw new Exception("trailing data");
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true));
 }

 public const string Full=Dir+"SideField.unity";
 public static void Field(){
  var sc=EditorSceneManager.OpenScene(Main);if(!EditorSceneManager.SaveScene(sc,Full,true))throw new Exception("field copy");
  sc=EditorSceneManager.OpenScene(Full);var root=new GameObject("SA2 | inner brick field");
  using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/field.bin")));
  var o=ReadSurface(root,"diagonal field",rd);
  if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("field data");
  o.AddComponent<MeshRenderer>().sharedMaterial=GameObject.Find("SA1 Clay").GetComponent<MeshRenderer>().sharedMaterial;
  o.layer=10;o.AddComponent<MeshCollider>().sharedMesh=o.GetComponent<MeshFilter>().sharedMesh;
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/field-deps.txt"),AssetDatabase.GetDependencies(Full,true));
 }
}
