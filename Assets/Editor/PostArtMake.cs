using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static partial class PostArtEditor{
 public static void Prepare(){
  var scene=EditorSceneManager.OpenScene(HallAislesEditor.Main);if(!EditorSceneManager.SaveScene(scene,Main,true))throw new Exception("copy");scene=EditorSceneManager.OpenScene(Main);
  var root=new GameObject("SP1 | six flanking posts");
  var shader=Shader.Find("VanTu/Interior/Flanking posts");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("post shader");
  foreach(string key in new[]{"Foot","Shaft"}){
   var f=Owner(key=="Foot"?"Hall__Stone":"Hall__Redwood");f.sharedMesh=Retain(f,out int removed);
   var obj=new GameObject("SP1 "+key);obj.transform.SetParent(root.transform,false);obj.AddComponent<MeshFilter>().sharedMesh=ReadMesh(key,key);
   int w=384,h=key=="Foot"?256:384;var arr=File.ReadAllBytes(Path.Combine(Root,"Models",key+".half"));if(arr.Length!=w*h*8)throw new Exception("field");
   var tex=new Texture2D(w,h,TextureFormat.RGBAHalf,false,true){name="SP1 "+key+" light",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};tex.LoadRawTextureData(arr);tex.Apply(false,true);
   var mat=new Material(GameObject.Find("CB1 "+key).GetComponent<MeshRenderer>().sharedMaterial){name="SP1 "+key+" finish"};mat.shader=shader;mat.SetTexture("_Transfer",Store(tex,tex.name));obj.AddComponent<MeshRenderer>().sharedMaterial=Store(mat,mat.name);
  }
  var close=root.transform.Find("SP1 Foot").GetComponent<MeshRenderer>();
  var far=new GameObject("SP1 FootFar");far.transform.SetParent(root.transform,false);far.AddComponent<MeshFilter>().sharedMesh=ReadMesh("FootFar","FootFar");var rend=far.AddComponent<MeshRenderer>();rend.sharedMaterial=close.sharedMaterial;
  var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.36f,new Renderer[]{close}),new LOD(0,new Renderer[]{rend})});lod.localReferencePoint=new Vector3(0,3.77f,37.6f);lod.size=25.5f;lod.fadeMode=LODFadeMode.None;
  EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true));
 }
}
