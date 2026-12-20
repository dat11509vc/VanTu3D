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
public static class GableEditor{
 public const string Dir="Assets/GableWalkLab/",Main=Dir+"Trial.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_GABLE_WALK");
 public static readonly string[] Scenes=new[]{Main}.Concat(TimberRiseEditor.Scenes.Skip(1)).ToArray();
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
  for(int i=0;i<ix.Length;i+=3){var a=f.transform.TransformPoint(v[ix[i]]);var b=f.transform.TransformPoint(v[ix[i+1]]);var c=f.transform.TransformPoint(v[ix[i+2]]);bool inside=Mathf.Abs(Mathf.Abs(a.x)-23.79f)<.0002f&&Mathf.Abs(a.x-b.x)<.0002f&&Mathf.Abs(a.x-c.x)<.0002f;
   if(inside){removed++;area+=Vector3.Cross(b-a,c-a).magnitude*.5f;}else{keep.Add(ix[i]);keep.Add(ix[i+1]);keep.Add(ix[i+2]);}}
  ranges.Add(new SubMeshDescriptor(start,keep.Count-start));}
  if(removed!=4||Mathf.Abs(area-437.4f)>.01)throw new Exception("unexpected wall "+removed+" "+area);
  var output=Mesh.AllocateWritableMeshData(1);var target=output[0];target.SetVertexBufferParams(d.vertexCount,mesh.GetVertexAttributes());
  for(int j=0;j<mesh.vertexBufferCount;j++)target.GetVertexData<byte>(j).CopyFrom(d.GetVertexData<byte>(j));
  target.SetIndexBufferParams(keep.Count,IndexFormat.UInt32);var raw=target.GetIndexData<uint>();for(int j=0;j<keep.Count;j++)raw[j]=(uint)keep[j];
  target.subMeshCount=ranges.Count;for(int sub=0;sub<ranges.Count;sub++)target.SetSubMesh(sub,ranges[sub],MeshUpdateFlags.DontRecalculateBounds);
  var result=new Mesh{name="Original gable outer surfaces"};Mesh.ApplyAndDisposeWritableMeshData(output,result);result.bounds=mesh.bounds;f.sharedMesh=Store(result,"Retained.asset");
  File.WriteAllText(Path.Combine(Root,"Reports/removal.txt"),$"{removed} inner triangles; area {area:F4} m2; retained {keep.Count/3}");
 }
 public static void Prepare(){
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(TimberRiseEditor.Main);
  if(!EditorSceneManager.SaveScene(sc,Main,true))throw new IOException(Main);sc=EditorSceneManager.OpenScene(Main);RemoveInside();
  var root=new GameObject("HG1 | closed interior gables");var sh=Shader.Find("VanTu/Interior/Gable lime and joinery");if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("gable shader");
  var field=Import("Incident");using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Models/finish.bin")));
  foreach(var key in new[]{"Lime","Stone","Heartwood","Rail"}){
   int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var uv2=new Vector2[nv];var ix=new int[ni];
   for(int i=0;i<nv;i++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),nx=rd.ReadSingle(),ny=rd.ReadSingle(),nz=rd.ReadSingle();v[i]=new(x,z,y-148);n[i]=new(nx,nz,ny);uv[i]=new(rd.ReadSingle(),rd.ReadSingle());uv2[i]=new(rd.ReadSingle(),rd.ReadSingle());}
   for(int i=0;i<ni;i+=3){ix[i]=rd.ReadInt32();ix[i+2]=rd.ReadInt32();ix[i+1]=rd.ReadInt32();}
   var mesh=new Mesh{name="HG1 "+key,vertices=v,normals=n,uv=uv,uv2=uv2,triangles=ix};mesh.RecalculateBounds();mesh.RecalculateTangents();if(mesh.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception("tangent");mesh.UploadMeshData(true);
   var child=new GameObject(mesh.name);child.transform.SetParent(root.transform,false);child.AddComponent<MeshFilter>().sharedMesh=Store(mesh,key+".asset");
   var mat=new Material(sh){name="HG1 "+key};mat.SetTexture("_BaseMap",Import(key));mat.SetTexture("_Incident",field);mat.SetFloat("_Roughness",key=="Rail"?.50f:key=="Heartwood"?.58f:.86f);child.AddComponent<MeshRenderer>().sharedMaterial=Store(mat,key+".mat");
  }
  if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new Exception("trailing binary");
  foreach(int sign in new[]{-1,1}){
   void Contact(string key,float lo,float hi,float z0,float z1,float depth){
    var o=new GameObject("HG1 "+key+" "+sign);o.layer=10;o.transform.SetParent(root.transform,false);o.transform.position=new Vector3(sign*(23.79f-depth/2),(z0+z1)/2,(lo+hi)/2-148);
    o.AddComponent<BoxCollider>().size=new Vector3(depth,z1-z0,hi-lo);
   }
   Contact("south stone",173.2f,187.79f,3.605f,4.525f,.095f);Contact("north stone",191.61f,197.5f,3.605f,4.525f,.095f);
   Contact("closed service threshold",187.795f,191.605f,3.605f,3.84f,.069f);Contact("wood door bar",188.66f,190.74f,5.055f,5.145f,.093f);
   foreach(var (cy,width) in new[]{(175.8f,3.14f),(182f,3.14f),(195.8f,2.36f)})Contact("window sill",cy-width/2-.205f,cy+width/2+.205f,5.322f,5.43f,.114f);
  }
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Scenes,true));
 }
 public static void Build(){
  var t=NamedBuildTarget.Android;string id=PlayerSettings.GetApplicationIdentifier(t),label=PlayerSettings.productName;int code=PlayerSettings.Android.bundleVersionCode;
  try{PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.gablewalk");PlayerSettings.productName="Vân Tự · Hai hồi đại điện";PlayerSettings.Android.bundleVersionCode=1;
   if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("ABI");
   var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_GableWalk_HG1_ARM64.apk")}).summary;
   File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),b.result+" errors="+b.totalErrors+" warnings="+b.totalWarnings);if(b.result!=BuildResult.Succeeded)throw new Exception("build");}
  finally{PlayerSettings.productName=label;PlayerSettings.SetApplicationIdentifier(t,id);PlayerSettings.Android.bundleVersionCode=code;AssetDatabase.SaveAssets();}
 }
}
