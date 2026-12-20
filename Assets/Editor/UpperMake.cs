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

public static partial class UpperEditor {
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond};
 [Serializable] class Head{public string id;public float[] position,direction;public float distance,spread,cycles_energy;}
 [Serializable] class Survey{public Head[] heads;}
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(BayLocalEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");sc=EditorSceneManager.OpenScene(Main);
  var audit=new List<string>();using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/replace.bin")));int owners=rd.ReadInt32();if(owners!=4)throw new Exception("owner count");
  for(int j=0;j<owners;j++){
   string name=System.Text.Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int count=rd.ReadInt32();var faces=new HashSet<string>();
   for(int i=0;i<count;i++){string Corner()=>rd.ReadInt32()+","+rd.ReadInt32()+","+rd.ReadInt32();if(!faces.Add(FaceKey(Corner(),Corner(),Corner())))throw new Exception("duplicate source face");}
   var owner=Owner(name);string path=AssetDatabase.GetAssetPath(owner.sharedMesh);owner.sharedMesh=Retain(owner,faces,out int n);
   if(n!=count)throw new Exception("coverage "+name);audit.Add(name+","+path+","+n);
  }
  if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("signatures");
  var wood=new GameObject("UF1 | central timber rise");var mesh=ReadMesh("Frame","Frame");wood.AddComponent<MeshFilter>().sharedMesh=mesh;
  var source=GameObject.Find("CB1 Shaft").GetComponent<MeshRenderer>().sharedMaterial;var mat=new Material(source){name="Matched upper timber"};mat.shader=Shader.Find("VanTu/Interior/Upper timber");if(!mat.shader||ShaderUtil.ShaderHasError(mat.shader))throw new Exception("frame shader");
  var tex=new Texture2D(576,384,TextureFormat.RGBAHalf,false,true){name="Upper timber illumination",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  tex.LoadRawTextureData(File.ReadAllBytes(Path.Combine(Root,"Models/Room-finished.half")));tex.Apply(false,true);mat.SetTexture("_Transfer",Store(tex,tex.name));mat.DisableKeyword("_LOCAL_POST");
  wood.AddComponent<MeshRenderer>().sharedMaterial=Store(mat,mat.name);
  var rig=new GameObject("UF1 | two shielded heads");
  foreach(var key in new[]{"Bronze","Dark","Glass"}){
   var part=new GameObject("UF1 lamp "+key);part.transform.SetParent(rig.transform,false);part.AddComponent<MeshFilter>().sharedMesh=ReadMesh(key,key);
   var finish=new Material(Shader.Find("Universal Render Pipeline/Lit"));finish.name="Upper fixture "+key;
   finish.SetColor("_BaseColor",(key=="Bronze"?new Color(.16f,.105f,.06f):key=="Dark"?new Color(.065f,.061f,.055f):new Color(.74f,.69f,.58f)).gamma);
   finish.SetFloat("_Metallic",key=="Bronze"?.65f:key=="Dark"?.42f:.08f);finish.SetFloat("_Smoothness",.57f);
   if(key=="Glass"){finish.EnableKeyword("_EMISSION");finish.SetColor("_EmissionColor",new Color(.85f,.78f,.65f));}
   part.AddComponent<MeshRenderer>().sharedMaterial=Store(finish,finish.name);
  }
  var heads=JsonUtility.FromJson<Survey>("{\"heads\":"+File.ReadAllText(Path.Combine(Root,"Reports/sources.json"))+"}").heads;
  foreach(var h in heads){
   var o=new GameObject("UF1 spill "+h.id);o.transform.SetParent(rig.transform,false);o.transform.position=new(h.position[0],h.position[2],h.position[1]-148);
   o.transform.rotation=Quaternion.LookRotation(new(h.direction[0],h.direction[2],h.direction[1]),Vector3.up);
   var l=o.AddComponent<Light>();l.type=LightType.Spot;l.range=20;l.spotAngle=h.spread;l.innerSpotAngle=h.spread*.48f;l.color=new Color(1,.95f,.85f).gamma;l.intensity=15*h.cycles_energy/95;l.shadows=LightShadows.Hard;l.shadowBias=.025f;l.shadowNormalBias=.06f;
  }
  var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/HallLightLab/One spot.asset");
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();app.proofPipeline=pipeline;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().settings=pipeline;
  var spill=rig.AddComponent<UpperSpillRange>();spill.eye=app.view.transform;spill.emitters=rig.GetComponentsInChildren<Light>();spill.sourceIntensities=spill.emitters.Select(l=>l.intensity).ToArray();
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/import.csv"),audit);
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(t);var label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
  try{PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.upperframe");PlayerSettings.productName="Vân Tự · Khung gian giữa";PlayerSettings.Android.bundleVersionCode=1;
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ABI");
   var res=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_UpperFrame_UF1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),res.result+" errors="+res.totalErrors+" warnings="+res.totalWarnings);
   if(res.result!=BuildResult.Succeeded||res.totalErrors!=0)throw new Exception("build");
  }finally{PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;AssetDatabase.SaveAssets();}
 }
}
