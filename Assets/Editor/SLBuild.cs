using UnityEngine.Rendering.Universal;
using System;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using VanTu.UX00R02B;
public static partial class SLEditor{
 static T Save<T>(T obj,string name) where T:UnityEngine.Object {
  var path=Dir+name+".asset";var old=AssetDatabase.LoadAssetAtPath<T>(path);if(old){EditorUtility.CopySerialized(obj,old);UnityEngine.Object.DestroyImmediate(obj);return old;}AssetDatabase.CreateAsset(obj,path);return obj;
 }
 static Mesh Read(string key,Transform tr){
  using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models",key+".slmesh")));int nv=rd.ReadInt32(),sub=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var tan=new Vector4[nv];var st=new Vector2[nv];
  for(int i=0;i<nv;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle();v[i]=tr.InverseTransformPoint(new Vector3(x,z,y-148));n[i]=new(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());tan[i]=new(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());st[i]=new(rd.ReadSingle(),rd.ReadSingle());}
  var m=new Mesh{name=key+" side light",indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=n,tangents=tan,uv=st,subMeshCount=sub};
  for(int i=0;i<sub;i++){int[] idx=new int[rd.ReadInt32()];for(int j=0;j<idx.Length;j++)idx[j]=rd.ReadInt32();m.SetTriangles(idx,i,false);}
  if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception(key);m.RecalculateBounds();return Save(m,key+" side light");
 }
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(HallPostsEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("copy");sc=EditorSceneManager.OpenScene(Main);
  var refScene=EditorSceneManager.OpenScene(SevenBayEditor.Main,OpenSceneMode.Additive);
  GameObject Transfer(string key){var o=refScene.GetRootGameObjects().Single(g=>g.name==key);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(o,sc);return o;}
  var floor=Transfer("SB1 | floor study");var gauge=Transfer("Neutral daylight trial | 186m");EditorSceneManager.CloseScene(refScene,true);
  var lamp=gauge.GetComponentInChildren<Light>(true);lamp.enabled=false;
  var root=new GameObject("SL1 | lateral daylight study");var choice=root.AddComponent<SLChoice>();
  choice.practical=lamp;var lighting=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/HallLightLab/One spot.asset");UnityEngine.Object.FindAnyObjectByType<UXApp>().proofPipeline=lighting;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().settings=lighting;
  var parts=Keys.Take(3).Select(RendererMesh).ToArray();choice.shells=parts;choice.closed=parts.Select(v=>v.sharedMesh).ToArray();choice.opened=parts.Select(v=>Read(v.name,v.transform)).ToArray();
  var liner=new GameObject("SL | timber returns");liner.transform.SetParent(root.transform,false);liner.AddComponent<MeshFilter>().sharedMesh=Read("Lined aperture",liner.transform);liner.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/R36/Timber.mat");choice.liner=liner;
  var renders=new List<Renderer>();var slots=new List<int>();var dark=new List<Texture2D>();var lit=new List<Texture2D>();var accent=new List<Texture2D>();var images=new Dictionary<string,Texture2D>();
  Texture2D Img(string key,int w,int h){if(images.TryGetValue(key,out var tex))return tex;tex=new Texture2D(w,h,TextureFormat.RGBAHalf,false,true){name=key,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
   var bytes=File.ReadAllBytes(Path.Combine(Root,"Models",key+".half"));if(bytes.Length!=w*h*8)throw new Exception(key);tex.LoadRawTextureData(bytes);tex.Apply(false,true);tex=Save(tex,key);images.Add(key,tex);return tex;}
  float gain=float.Parse(File.ReadAllText(Path.Combine(Root,"Models/gain.txt")),CultureInfo.InvariantCulture);
  var shader=Shader.Find("VanTu/Study/Measured side light");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("shader compile");
  Material Surface(Renderer ren,Material original,string key,int slot,int kind,string field,int width,int height){
   var a=Img(field+"-closed",width,height);var b=Img(field+"-open",width,height);var m=new Material(shader){name=key};
   if(original.HasProperty("_BaseMap")&&original.GetTexture("_BaseMap")){m.SetTexture("_BaseMap",original.GetTexture("_BaseMap"));m.SetTextureScale("_BaseMap",original.GetTextureScale("_BaseMap"));m.SetTextureOffset("_BaseMap",original.GetTextureOffset("_BaseMap"));}
   if(original.HasProperty("_BaseColor"))m.SetColor("_BaseColor",original.GetColor("_BaseColor"));m.SetFloat("_Gain",gain);m.SetFloat("_Part",kind);m.SetTexture("_Transfer",a);
   renders.Add(ren);slots.Add(slot);dark.Add(a);lit.Add(b);accent.Add(Img(field+"-lamp",width,height));return Save(m,key);
  }
  foreach(var ren in floor.GetComponentsInChildren<MeshRenderer>())ren.sharedMaterial=Surface(ren,ren.sharedMaterial,ren.name+" diffuse",0,0,"room",384,256);
  var posts=RendererMesh("Hall__Redwood");var wood=posts.GetComponent<MeshRenderer>();var orig=wood.sharedMaterial;posts.sharedMesh=Read("Hall__Redwood",posts.transform);wood.sharedMaterials=new[]{orig,Surface(wood,orig,"Interior wood diffuse",1,1,"room",384,256)};
  foreach(var (key,obj,n) in new[]{("body","Folded gauge",128),("stand","Portable support",64)}){
   var filter=GameObject.Find(obj).GetComponent<MeshFilter>();var ren=filter.GetComponent<MeshRenderer>();filter.sharedMesh=Read("Survey "+key,filter.transform);ren.sharedMaterial=Surface(ren,ren.sharedMaterial,"Survey "+key+" diffuse",0,2,key,n,n);
  }
  choice.receivers=renders.ToArray();choice.materialIndex=slots.ToArray();choice.dark=dark.ToArray();choice.lit=lit.ToArray();choice.accent=accent.ToArray();choice.Select(0);
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();app.actor.enabled=false;app.actor.transform.position=new(0,3.69f,23.5f);app.actor.enabled=true;Physics.SyncTransforms();EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
 }
 public static void Build(){
  var target=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(target);var label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;var previous=EditorBuildSettings.scenes;
  try{PlayerSettings.SetApplicationIdentifier(target,"com.vantu.mp1.sidelight");PlayerSettings.Android.bundleVersionCode=1;PlayerSettings.productName="Vân Tự · Ánh sáng bên";
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ARM64");
   var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,TimberEditor.East,TimberEditor.Pond},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_SideLight_SL1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),rep.result+" errors="+rep.totalErrors+" warnings="+rep.totalWarnings);if(rep.result!=BuildResult.Succeeded)throw new Exception("APK");
  }finally{PlayerSettings.SetApplicationIdentifier(target,id);PlayerSettings.productName=label;PlayerSettings.Android.bundleVersionCode=code;EditorBuildSettings.scenes=previous;AssetDatabase.SaveAssets();}
 }
}