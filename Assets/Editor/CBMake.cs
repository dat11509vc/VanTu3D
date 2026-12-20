using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
public static partial class CBEditor{
 [Serializable] public class Head {public string role;public float[] position,direction,color;public float blender_energy,spread_deg;}
 [Serializable] public class Design {public Head[] lights;}
 [Serializable] public class Meter {public float[] outdoor_witness;}
 static Mesh ReadMesh(string key,string file){
   using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models",file+".bin")));int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var light=new Vector2[nv];var ix=new int[ni];
   for(int i=0;i<nv;i++){
    float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),nx=rd.ReadSingle(),ny=rd.ReadSingle(),nz=rd.ReadSingle();
    v[i]=new(x,z,y-148);n[i]=new(nx,nz,ny);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());light[i]=new(rd.ReadSingle(),rd.ReadSingle());
   }
   for(int i=0;i<ni;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
   if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("trailing "+file);
   var m=new Mesh{name="CB "+key,indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=n,uv=uv,uv2=light,triangles=ix};m.RecalculateBounds();m.RecalculateTangents();
   if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception(key+" tangent");return Store(m,m.name);
 }
 static Texture2D Map(string key,string suffix){
  string file=key+suffix+".png",dst=Dir+file;File.Copy(Path.Combine(Root,"Maps",file),dst,true);AssetDatabase.ImportAsset(dst);
  var im=(TextureImporter)AssetImporter.GetAtPath(dst);im.sRGBTexture=suffix=="";im.textureType=suffix=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;im.mipmapEnabled=true;im.anisoLevel=4;im.maxTextureSize=1024;
  var mobile=im.GetPlatformTextureSettings("Android");mobile.name="Android";mobile.overridden=true;mobile.format=TextureImporterFormat.ASTC_6x6;im.SetPlatformTextureSettings(mobile);im.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
 }
 public static void Prepare(){
  var sc=EditorSceneManager.OpenScene(HallPostsEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("copy");sc=EditorSceneManager.OpenScene(Main);
  var rs=EditorSceneManager.OpenScene(SevenBayEditor.Main,OpenSceneMode.Additive);
  GameObject Move(string key){var o=rs.GetRootGameObjects().Single(g=>g.name==key);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(o,sc);return o;}
  var floor=Move("SB1 | floor study");var gauge=Move("Neutral daylight trial | 186m");EditorSceneManager.CloseScene(rs,true);
  // Both versions keep the gauge solid. It was a trial mesh, never an object of worship.
  var root=new GameObject("CB1 | centre bay comparison").AddComponent<CBChoice>();var art=new GameObject("CB1 | mounted light and finishes");art.transform.SetParent(root.transform,false);
  root.referenceFloor=floor;root.referenceGauge=gauge;root.proposal=art;
  root.shells=new[]{"Hall__Redwood","Hall__Stone","Hall__Plaster"}.Select(Owner).ToArray();root.original=root.shells.Select(o=>o.sharedMesh).ToArray();root.retained=root.shells.Select(o=>Retain(o,out _)).ToArray();
  var witness=JsonUtility.FromJson<Meter>(File.ReadAllText(Path.Combine(Root,"Reports/bake.json"))).outdoor_witness;
  var values=File.ReadAllLines(Path.Combine(Root,"../SideLight/Reports/witness.csv")).Skip(1).Select(l=>l.Split(',').Select(s=>float.Parse(s,CultureInfo.InvariantCulture)).ToArray()).ToArray();
  float gain=0,wb=0;float[] weights={.2126f,.7152f,.0722f};for(int i=0;i<3;i++){gain+=(values[2][i+1]-values[0][i+1])/.36f*weights[i];wb+=witness[i]*weights[i];}gain/=wb;if(gain<.3f||gain>3)throw new Exception("witness gain");
  var images=new Dictionary<string,Texture2D>();Texture2D Irr(string key,int w,int h){
   if(images.TryGetValue(key,out var tex))return tex;byte[] bytes=File.ReadAllBytes(Path.Combine(Root,"Models",key+" filtered.half"));if(bytes.Length!=w*h*8)throw new Exception(key+" size");
   tex=new Texture2D(w,h,TextureFormat.RGBAHalf,false,true){name=key+" diffuse transfer",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};tex.LoadRawTextureData(bytes);tex.Apply(false,true);tex=Store(tex,tex.name);images.Add(key,tex);return tex;
  }
  var maps=new Dictionary<string,Texture2D[]>();foreach(var key in new[]{"Clay","Stone","Timber","Lime"})maps.Add(key,new[]{"","Normal","Rough"}.Select(s=>Map(key,s)).ToArray());
  var shader=Shader.Find("VanTu/Study/Central bay finish");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("bay shader");
  var defs=new (string key,string pattern,string field,int w,int h,Color col,float rough,float metal,float glow)[]{
   ("Pavers","Clay","Floor",512,256,Color.white,1,0,0),("Border","Stone","Floor",512,256,Color.white,1,0,0),("Foot","Stone","Foot",384,192,Color.white,1,0,0),("Shaft","Timber","Shaft",480,240,Color.white,1,0,0),("Wall","Lime","Wall",512,256,Color.white,1,0,0),
   ("Hardware","","Hardware",256,256,new Color(.06f,.054f,.041f).gamma,.52f,.52f,0),("Fitting","","Fitting",128,128,new Color(.18f,.13f,.075f).gamma,.46f,.72f,0),("Optic","","",0,0,new Color(1,.83f,.60f).gamma,.27f,0,2.2f),
   ("Body","","Body",128,128,new Color(.394f,.319f,.234f).gamma,.87f,0,0),("Stand","","Stand",64,64,new Color(.394f,.319f,.234f).gamma,.87f,0,0)};
  foreach(var el in defs){var o=new GameObject("CB1 "+el.key);o.transform.SetParent(art.transform,false);bool smart=new[]{"Hardware","Fitting","Body","Stand"}.Contains(el.key);
   var mesh=ReadMesh(el.key,el.key+(smart?" UV":""));o.AddComponent<MeshFilter>().sharedMesh=mesh;var mat=new Material(shader){name="CB1 "+el.key+" finish"};
   if(el.pattern!=""){var t=maps[el.pattern];mat.SetTexture("_BaseMap",t[0]);mat.SetTexture("_NormalMap",t[1]);mat.SetTexture("_RoughMap",t[2]);}
   if(el.field!="")mat.SetTexture("_Transfer",Irr(el.field,el.w,el.h));mat.SetColor("_Tint",el.col);mat.SetFloat("_Roughness",el.rough);mat.SetFloat("_Gain",gain);mat.SetFloat("_Metal",el.metal);mat.SetFloat("_Glow",el.glow);o.AddComponent<MeshRenderer>().sharedMaterial=Store(mat,mat.name);
   if(new[]{"Pavers","Border","Body","Stand"}.Contains(el.key)){o.layer=10;o.AddComponent<MeshCollider>().sharedMesh=mesh;}
  }
  var design=JsonUtility.FromJson<Design>(File.ReadAllText(Path.Combine(Root,"Reports/design.json")));
  foreach(var h in design.lights.Where(h=>h.role=="key"||h.role=="cross wash")){var o=new GameObject("CB1 practical "+h.role);o.transform.SetParent(art.transform,false);var p=h.position;var d=h.direction;o.transform.position=new(p[0],p[2],p[1]-148);o.transform.rotation=Quaternion.LookRotation(new Vector3(d[0],d[2],d[1]),Vector3.up);
   var light=o.AddComponent<Light>();light.type=LightType.Spot;light.spotAngle=h.spread_deg;light.innerSpotAngle=h.spread_deg*.35f;light.range=19;light.color=new Color(h.color[0],h.color[1],h.color[2]).gamma;light.intensity=15*h.blender_energy/95;light.shadows=LightShadows.None;light.shadowBias=.025f;light.shadowNormalBias=.06f;
  }
  var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/HallLightLab/One spot.asset");var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();app.proofPipeline=pipeline;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().settings=pipeline;
  app.actor.enabled=false;app.actor.transform.position=new(0,3.695f,23.5f);app.actor.enabled=true;root.Select(true);EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();float mib=images.Values.Sum(t=>t.width*t.height*8)/1048576f;File.WriteAllText(Path.Combine(Root,"Reports/runtime.txt"),FormattableString.Invariant($"calibration={gain:R} baked_spots=4 realtime_spots=2 realtime_local_shadowmaps=0 transfer_MiB={mib:F3} extra_mode={pipeline.additionalLightsRenderingMode} extra_per_object={pipeline.maxAdditionalLightsCount}"));
 }
 public static void SetMobileShadows(){
  var sc=EditorSceneManager.OpenScene(Main);var choice=UnityEngine.Object.FindAnyObjectByType<CBChoice>();var lights=choice.proposal.GetComponentsInChildren<Light>(true);
  if(lights.Length!=2)throw new Exception("local sources");foreach(var l in lights)l.shadows=LightShadows.None;
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();var f=Path.Combine(Root,"Reports/runtime.txt");File.WriteAllText(f,File.ReadAllText(f).Replace("realtime_spots=2 transfer_MiB=","realtime_spots=2 realtime_local_shadowmaps=0 transfer_MiB="));
 }
 public static void Deps(){File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),new[]{Main,TimberEditor.East,TimberEditor.Pond,"Assets/StoneCourt/Resources/StoneCourtDetail.asset"}.SelectMany(p=>AssetDatabase.GetDependencies(p,true)).Distinct().OrderBy(p=>p));}
 public static void Build(){
  var t=NamedBuildTarget.Android;var id=PlayerSettings.GetApplicationIdentifier(t);var name=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;var previous=EditorBuildSettings.scenes;
  try{PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.centralbay");PlayerSettings.productName="Vân Tự · Gian giữa";PlayerSettings.Android.bundleVersionCode=1;if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ARM64");
   var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,TimberEditor.East,TimberEditor.Pond},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_CentralBay_CB1_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings);if(result.result!=BuildResult.Succeeded)throw new Exception("APK");
  }finally{PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.productName=name;PlayerSettings.Android.bundleVersionCode=code;EditorBuildSettings.scenes=previous;AssetDatabase.SaveAssets();}
 }
}