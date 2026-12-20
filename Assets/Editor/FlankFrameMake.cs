using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static partial class FlankFrameEditor{
 public static void Prepare(){
  var scene=EditorSceneManager.OpenScene(FlankingPostsEditor.Main);
  if(!EditorSceneManager.SaveScene(scene,Main,true))throw new Exception("copy v32");scene=EditorSceneManager.OpenScene(Main);
  var expected=new HashSet<string>();using(var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/source.bin")))){
   int ct=rd.ReadInt32();for(int i=0;i<ct;i++){string Key()=>rd.ReadInt32()+","+rd.ReadInt32()+","+rd.ReadInt32();if(!expected.Add(FaceKey(Key(),Key(),Key())))throw new Exception("oriented duplicate");}
   if(expected.Count!=192)throw new Exception("source count");
  }
  var owner=Owner("Hall__Wood");owner.sharedMesh=Retain(owner,expected,out int removed);
  if(removed!=192)throw new Exception("wrong source");
  var obj=new GameObject("FF1 | lateral timber frame");obj.AddComponent<MeshFilter>().sharedMesh=ReadMesh("Ties","Ties");
  var mat=new Material(GameObject.Find("SP1 Shaft").GetComponent<MeshRenderer>().sharedMaterial){name="FF1 timber"};
  var tex=new Texture2D(512,512,TextureFormat.RGBA32,false,true){name="FF1 incident and contact",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  tex.LoadRawTextureData(File.ReadAllBytes(Path.Combine(Root,"Models/Ties.rgba")));tex.Apply(false,true);mat.SetTexture("_Transfer",Store(tex,tex.name));mat.SetFloat("_Gain",.09f*mat.GetFloat("_Gain"));obj.AddComponent<MeshRenderer>().sharedMaterial=Store(mat,mat.name);
  EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true));
 }
}
