using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
public static class RearScreenEditor{
 public const string Dir="Assets/RearScreenLab/",Main=Dir+"Trial.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_REAR_SCREEN");
 public static readonly string[] Scenes=new[]{Main}.Concat(GableHallEditor.Scenes.Skip(1)).ToArray();
 static T Store<T>(T obj,string file) where T:UnityEngine.Object{
  var old=AssetDatabase.LoadAssetAtPath<T>(Dir+file);if(!old){AssetDatabase.CreateAsset(obj,Dir+file);return obj;}
  EditorUtility.CopySerialized(obj,old);UnityEngine.Object.DestroyImmediate(obj);EditorUtility.SetDirty(old);return old;
 }
 static Texture2D Import(string k){
  string dest=Dir+k+".png";File.Copy(Path.Combine(Root,"Models",k+".png"),dest,true);AssetDatabase.ImportAsset(dest);
  var im=(TextureImporter)AssetImporter.GetAtPath(dest);bool field=k=="Incident";im.sRGBTexture=!field;im.alphaIsTransparency=false;
  im.mipmapEnabled=!field;im.wrapMode=field?TextureWrapMode.Clamp:TextureWrapMode.Repeat;im.anisoLevel=field?1:4;var a=im.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;a.format=field?TextureImporterFormat.ASTC_4x4:TextureImporterFormat.ASTC_6x6;im.SetPlatformTextureSettings(a);im.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
 }
 static void RemoveInside(){
  var f=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(q=>q.name=="Hall__Plaster"&&q.GetComponent<MeshRenderer>().enabled);
  var mesh=f.sharedMesh;using var read=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);var d=read[0];
  using var v=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);d.GetVertices(v);
  var keep=new List<int>();int removed=0;float area=0;var ranges=new List<SubMeshDescriptor>();
  for(int sub=0;sub<d.subMeshCount;sub++){int start=keep.Count;using var ix=new NativeArray<int>(d.GetSubMesh(sub).indexCount,Allocator.Temp);d.GetIndices(ix,sub);
  for(int i=0;i<ix.Length;i+=3){var a=f.transform.TransformPoint(v[ix[i]]);var b=f.transform.TransformPoint(v[ix[i+1]]);var c=f.transform.TransformPoint(v[ix[i+2]]);bool inside=Mathf.Abs(a.z-49.29f)<.0002f&&Mathf.Abs(a.z-b.z)<.0002f&&Mathf.Abs(a.z-c.z)<.0002f;
   if(inside){removed++;area+=Vector3.Cross(b-a,c-a).magnitude*.5f;}else{keep.Add(ix[i]);keep.Add(ix[i+1]);keep.Add(ix[i+2]);}}
  ranges.Add(new SubMeshDescriptor(start,keep.Count-start));}
  if(removed!=2||Mathf.Abs(area-432f)>.01)throw new Exception("unexpected wall "+removed+" "+area);
  var output=Mesh.AllocateWritableMeshData(1);var target=output[0];target.SetVertexBufferParams(d.vertexCount,mesh.GetVertexAttributes());
  for(int j=0;j<mesh.vertexBufferCount;j++)target.GetVertexData<byte>(j).CopyFrom(d.GetVertexData<byte>(j));
  target.SetIndexBufferParams(keep.Count,IndexFormat.UInt32);var raw=target.GetIndexData<uint>();for(int j=0;j<keep.Count;j++)raw[j]=(uint)keep[j];
  target.subMeshCount=ranges.Count;for(int sub=0;sub<ranges.Count;sub++)target.SetSubMesh(sub,ranges[sub],MeshUpdateFlags.DontRecalculateBounds);
  var result=new Mesh{name="Original gable outer surfaces"};Mesh.ApplyAndDisposeWritableMeshData(output,result);result.bounds=mesh.bounds;f.sharedMesh=Store(result,"Retained.asset");
  File.WriteAllText(Path.Combine(Root,"Reports/removal.txt"),$"{removed} inner triangles; area {area:F4} m2; retained {keep.Count/3}");
 }
 public static void Prepare(){
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(GableHallEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);sc=EditorSceneManager.OpenScene(Main);RemoveInside();
  var root=new GameObject("HB1 | inner rear wall");var sh=Shader.Find("VanTu/Interior/Rear lime and joinery");if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("gable shader");
  var field=Import("Incident");using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/finish.bin")));
  foreach(var key in new[]{"Lime","Stone","Heartwood","Rail","SmokedHeartwood","SmokedRail"}){
   int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var uv2=new Vector2[nv];var ix=new int[ni];
   for(int i=0;i<nv;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),nx=rd.ReadSingle(),ny=rd.ReadSingle(),nz=rd.ReadSingle();v[i]=new(x,z,y-148);n[i]=new(nx,nz,ny);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());uv2[i]=new(rd.ReadSingle(),rd.ReadSingle());}
   for(int i=0;i<ni;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
   var mesh=new Mesh{name="HB1 "+key,vertices=v,normals=n,uv=uv,uv2=uv2,triangles=ix};mesh.RecalculateBounds();mesh.RecalculateTangents();if(mesh.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception("tangent");mesh.UploadMeshData(true);
   var child=new GameObject(mesh.name);child.transform.SetParent(root.transform,false);child.AddComponent<MeshFilter>().sharedMesh=Store(mesh,key+".asset");
   var mat=new Material(sh){name="HB1 "+key};mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GableWalkLab/"+key.Replace("Smoked","")+".png"));mat.SetTexture("_Incident",field);if(key.StartsWith("Smoked"))mat.SetVector("_Pigment",new Vector4(.30f,.33f,.35f,.45f));mat.SetFloat("_Roughness",key.StartsWith("Smoked")?.72f:key=="Rail"?.50f:key=="Heartwood"?.58f:.86f);child.AddComponent<MeshRenderer>().sharedMaterial=Store(mat,key+".mat");
  }
  if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("trailing binary");
  void Contact(string name,float lo,float hi,float z0,float z1,float depth){
   var o=new GameObject("HB1 "+name);o.layer=10;o.transform.SetParent(root.transform,false);o.transform.position=new Vector3((lo+hi)/2,(z0+z1)/2,49.29f-depth/2);o.AddComponent<BoxCollider>().size=new Vector3(hi-lo,z1-z0,depth);}
  Contact("west plinth",-23.79f,-1.91f,3.605f,4.525f,.095f);Contact("east plinth",1.91f,23.79f,3.605f,4.525f,.095f);
  Contact("threshold",-1.905f,1.905f,3.605f,3.84f,.069f);Contact("bar",-1.04f,1.04f,5.055f,5.145f,.093f);
  foreach(float x in new[]{-17.5f,-10.5f,-3.5f,3.5f,10.5f,17.5f})Contact("pier foot "+x,x-.547f,x+.547f,3.605f,4.525f,.222f);
  foreach(float x in new[]{-21,-14,-7,7,14,21})Contact("window sill "+x,x-1.775f,x+1.775f,5.322f,5.43f,.114f);
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;string id=PlayerSettings.GetApplicationIdentifier(t),label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
  try{PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.rearscreen");PlayerSettings.productName="Vân Tự · Mặt trong tường hậu";PlayerSettings.Android.bundleVersionCode=1;
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ABI");
   var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_RearScreen_HB1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);if(b.result!=BuildResult.Succeeded)throw new Exception("build");}
  finally{PlayerSettings.productName=label;PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.Android.bundleVersionCode=code;AssetDatabase.SaveAssets();}
 }
}
