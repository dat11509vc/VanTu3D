using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.Linq;
using System.Collections.Generic;
using System;
using System.IO;
using VanTu.UX00R02B;

public static partial class BayLocalEditor {
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond};
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(HallPostsEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");
  sc=EditorSceneManager.OpenScene(Main);
  var proposal=EditorSceneManager.OpenScene(CBEditor.Main,OpenSceneMode.Additive);
  var art=proposal.GetRootGameObjects().Single(o=>o.GetComponent<CBChoice>()).GetComponent<CBChoice>().proposal;
  art.transform.SetParent(null,true);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(art,sc);EditorSceneManager.CloseScene(proposal,true);
  art.name="MP1 | central bay finish";UnityEngine.Object.DestroyImmediate(art.transform.Find("CB1 Wall").gameObject);
  var lights=new[]{"key","cross wash"}.Select(k=>art.transform.Find("CB1 practical "+k).GetComponent<Light>()).ToArray();
  var shader=Shader.Find("VanTu/Interior/Central bay localized");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("local shader");
  Texture2D Transfer(string file,string label,int width){
   var tex=new Texture2D(width,width,TextureFormat.RGBAHalf,false,true){name=label,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var bytes=File.ReadAllBytes(Path.Combine(Root,"Models",file));if(bytes.Length!=width*width*8)throw new Exception(file);tex.LoadRawTextureData(bytes);tex.Apply(false,true);return Store(tex,label);
  }
  var room=Transfer("local-lamps.half","Central bay lamps only",128);

  foreach(var f in art.GetComponentsInChildren<MeshFilter>()){
   string key=f.name.Substring(4);var mr=f.GetComponent<MeshRenderer>();var mat=new Material(mr.sharedMaterial);mat.shader=shader;mat.name="Local "+key+" finish";
   for(int i=0;i<lights.Length;i++){
    var l=lights[i];UniversalRenderPipeline.GetLightAttenuationAndSpotDirection(l.type,l.range,l.transform.localToWorldMatrix,l.spotAngle,l.innerSpotAngle,out var attenuation,out var direction);
    mat.SetVector("_Emitter"+i,l.transform.position);mat.SetVector("_Direction"+i,direction);mat.SetVector("_Falloff"+i,attenuation);
    mat.SetVector("_Radiance"+i,(Vector4)(l.color.linear*l.intensity));
   }
   if(key=="Pavers"||key=="Border"){mat.SetTexture("_Transfer",room);mat.SetFloat("_FloorFill",1);mat.EnableKeyword("_LOCAL_FLOOR");}
   if(key=="Foot"||key=="Shaft"){mat.SetTexture("_Transfer",Transfer("local-"+key+".half","Central four "+key,key=="Shaft"?160:128));mat.SetFloat("_PostFill",1);mat.EnableKeyword("_LOCAL_POST");}
   mr.sharedMaterial=Store(mat,mat.name);
   if(new[]{"Pavers","Border","Foot","Shaft"}.Contains(key)){
    f.sharedMesh=ReadMesh(key,key);var collider=f.GetComponent<MeshCollider>();if(collider)collider.sharedMesh=f.sharedMesh;
   }
  }
  foreach(var light in lights)UnityEngine.Object.DestroyImmediate(light.gameObject);
  var log=new List<string>();foreach(string k in new[]{"Hall__Redwood","Hall__Stone"}){var f=Owner(k);f.sharedMesh=Retain(f,out int cut);log.Add(k+" removed "+cut);}
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();app.actor.enabled=false;app.actor.transform.position=new(0,3.695f,23.5f);app.actor.enabled=true;
  log.Add("pipeline "+AssetDatabase.GetAssetPath(app.proofPipeline));log.Add("new light components "+art.GetComponentsInChildren<Light>().Length);
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/scope-owners.txt"),log);
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(t);var label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
  try{PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.baylocal");PlayerSettings.productName="Vân Tự · Gian giữa CB1";PlayerSettings.Android.bundleVersionCode=1;
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ABI");
   var res=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_CentralBay_Local_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),res.result+" errors="+res.totalErrors+" warnings="+res.totalWarnings);
   if(res.result!=BuildResult.Succeeded||res.totalErrors!=0)throw new Exception("build");
  }finally{PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;AssetDatabase.SaveAssets();}
 }
}
