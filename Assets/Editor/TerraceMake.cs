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

public static partial class TerraceEditor {
 public static readonly string[] Scenes={Main,HallPostsEditor.East,HallPostsEditor.Pond,NorthHallEditor.Close};
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(NorthHallEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");sc=EditorSceneManager.OpenScene(Main);
  var root=new GameObject("RT1 | Rear court study");var choice=root.AddComponent<TerraceChoice>();choice.skin=new GameObject("RT1 finish");choice.edge=new GameObject("RT1 terrace edge");choice.skin.transform.SetParent(root.transform,false);choice.edge.transform.SetParent(root.transform,false);
  var receivers=new List<MeshFilter>();var original=new List<Mesh>();var retained=new List<Mesh>();
  var audit=new List<string>();using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/replace.bin")));int owners=rd.ReadInt32();if(owners!=6)throw new Exception("owner count");
  for(int j=0;j<owners;j++){
   string name=System.Text.Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int count=rd.ReadInt32();var faces=new HashSet<string>();
   for(int i=0;i<count;i++){string Corner()=>rd.ReadInt32()+","+rd.ReadInt32()+","+rd.ReadInt32();if(!faces.Add(FaceKey(Corner(),Corner(),Corner())))throw new Exception("duplicate source face");}
   var owner=Owner(name);string path=AssetDatabase.GetAssetPath(owner.sharedMesh);receivers.Add(owner);original.Add(owner.sharedMesh);retained.Add(Retain(owner,faces,out int n));
   if(n!=count)throw new Exception("coverage "+name);audit.Add(name+","+path+","+n);
  }
  if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("signatures");
  choice.receivers=receivers.ToArray();choice.originals=original.ToArray();choice.retained=retained.ToArray();
  var tex=new Texture2D(512,128,TextureFormat.RGBAHalf,true,true){name="North sky transfer",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
  tex.SetPixelData(File.ReadAllBytes(Path.Combine(Root,"Models/sky.half")),0);tex.Apply(true,true);tex=Store(tex,tex.name);var shader=Shader.Find("VanTu/Study/North enclosure");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("north shader");
  var bounce=new Texture2D(256,64,TextureFormat.RGBAHalf,true,true){name="North reflected sun",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};bounce.SetPixelData(File.ReadAllBytes(Path.Combine(Root,"Models/bounce.half")),0);bounce.Apply(true,true);bounce=Store(bounce,bounce.name);
  var cp=new List<Vector3>();var ci=new List<int>();
  foreach(var key in new[]{"Wall_Lime","Wall_Dark","Wall_Wood","Wall_Heart","Wall_Bronze","Edge_Stone"}){
   bool edge=key=="Edge_Stone";var o=new GameObject("RT1 "+key);o.transform.SetParent(edge?choice.edge.transform:choice.skin.transform,false);
   var mesh=ReadMesh(key,key);o.AddComponent<MeshFilter>().sharedMesh=mesh;
   string source=key switch{"Wall_Lime"=>"AncestorStudy/Limewash","Wall_Dark"=>"R36/Deepwood","Wall_Wood"=>"R36/Timber","Wall_Heart"=>"R36/Honey","Wall_Bronze"=>"R36/Bronze",_=>"StoneCourt/Trim"};
   var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/"+source+".mat");if(!mat)throw new IOException(source);
   if(!edge){var finish=new Material(shader){name="North "+key};foreach(string prop in new[]{"_BaseMap","_BumpMap"})if(mat.HasProperty(prop)&&mat.GetTexture(prop))finish.SetTexture(prop,mat.GetTexture(prop));
    if(key=="Wall_Wood"||key=="Wall_Heart"||key=="Wall_Dark"){
     finish.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CentralBayLab/Timber.png"));finish.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CentralBayLab/TimberNormal.png"));
     finish.SetColor("_BaseColor",key=="Wall_Heart"?new Color(1.13f,1.08f,.97f):key=="Wall_Dark"?new Color(.66f,.66f,.67f):Color.white);
    }else finish.SetColor("_BaseColor",mat.GetColor("_BaseColor"));finish.SetTexture("_SkyField",tex);finish.SetTexture("_Bounce",bounce);finish.SetFloat("_Metallic",key=="Wall_Bronze"?.56f:0);finish.SetFloat("_Smoothness",key=="Wall_Lime"?.15f:key=="Wall_Bronze"?.58f:.36f);finish.SetFloat("_BumpScale",key=="Wall_Lime"?.53f:.52f);mat=Store(finish,finish.name);}
   o.AddComponent<MeshRenderer>().sharedMaterial=mat;
   if(!edge){
    var vs=mesh.vertices;var tris=mesh.triangles;
    for(int i=0;i<tris.Length;i+=3){var a=vs[tris[i]];var b=vs[tris[i+1]];var c=vs[tris[i+2]];
     if(Mathf.Min(a.y,Mathf.Min(b.y,c.y))>5.68f||Vector3.Cross(b-a,c-a).z < -1e-7f)continue;
     ci.Add(cp.Count);ci.Add(cp.Count+1);ci.Add(cp.Count+2);cp.Add(a);cp.Add(b);cp.Add(c);}
   }
   if(edge){o.layer=10;o.AddComponent<MeshCollider>().sharedMesh=mesh;}
  }
  var hull=new Mesh{name="Rear finish contact",vertices=cp.ToArray(),triangles=ci.ToArray()};hull.RecalculateBounds();var co=new GameObject("RT1 exterior contact");co.transform.SetParent(choice.skin.transform,false);co.layer=10;co.AddComponent<MeshCollider>().sharedMesh=Store(hull,hull.name);
  var toe=new GameObject("Closed threshold contact");toe.layer=10;toe.transform.SetParent(choice.skin.transform,false);toe.transform.position=new(0,4.615f,49.795f);toe.AddComponent<BoxCollider>().size=new Vector3(3.78f,2.03f,.17f);
  choice.additions=root.GetComponentsInChildren<MeshRenderer>(true);choice.daylight=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.isActiveAndEnabled&&l.type==LightType.Directional);
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();choice.eye=app.view.transform;app.actor.enabled=false;app.actor.transform.SetPositionAndRotation(new(0,.04f,65),Quaternion.Euler(0,180,0));app.actor.enabled=true;choice.Select(2);
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/import.csv"),audit);
  File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(t);var label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
  try{PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.rearterrace");PlayerSettings.productName="Vân Tự · Hiên hậu";PlayerSettings.Android.bundleVersionCode=1;
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ABI");
   var res=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_RearTerrace_RT1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),res.result+" errors="+res.totalErrors+" warnings="+res.totalWarnings);
   if(res.result!=BuildResult.Succeeded||res.totalErrors!=0)throw new Exception("build");
  }finally{PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;AssetDatabase.SaveAssets();}
 }
}
