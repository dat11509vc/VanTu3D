using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class BoardEditor {
 public const string Dir="Assets/BoardFinishLab/",Main=Dir+"PorchStudy.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_PORCH_READ");
 static Mesh Store(Mesh m){
  string path=Dir+m.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if(old){EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);return old;}AssetDatabase.CreateAsset(m,path);return m;
 }
 static bool Panel(Vector3 p,int bay,float y,float Y){
  return Mathf.Abs(p.x-bay)<=3.2004f && p.y>=11.6496f && p.y<=11.7504f && p.z+148>=y-.0004f && p.z+148<=Y+.0004f;
 }
 static Mesh WithoutPanels(MeshFilter mf,bool clean=false){
  var src=mf.sharedMesh;
  using var snapshot=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(src);var d=snapshot[0];
  if(d.subMeshCount!=1)throw new Exception("unexpected material layout");
  using var vs=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);d.GetVertices(vs);
  var world=vs.Select(mf.transform.TransformPoint).ToArray();using var indices=new NativeArray<int>(d.GetSubMesh(0).indexCount,Allocator.Temp);d.GetIndices(indices,0,true);
  var keep=new List<int>();int removed=0,coincident=0;var ledgers=new Dictionary<string,int>();
  var proofCounts=new Dictionary<int,int>{{-7,0},{0,0},{7,0}};
  string Corner(int id){var value=new StringBuilder();for(int stream=0;stream<src.vertexBufferCount;stream++){
    var data=d.GetVertexData<byte>(stream);int stride=src.GetVertexBufferStride(stream);for(int offset=0;offset<stride;offset++)value.Append(data[id*stride+offset].ToString("X2"));
   }return value.ToString();}
  bool RepeatedLedger(Vector3 a,Vector3 b,Vector3 c,int i){
   foreach(int bay in new[]{-7,0,7}){
    bool AtEnd(float v,float l,float h)=>Mathf.Min(Mathf.Abs(v-l),Mathf.Abs(v-h))<.00012f;
    bool AtCorner(Vector3 p)=>AtEnd(p.x,bay-3.5f,bay+3.5f)&&AtEnd(p.y,11.15f,11.43f)&&AtEnd(p.z+148,170.07f,170.33f);
    if(!AtCorner(a)||!AtCorner(b)||!AtCorner(c))continue;
    if(Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3-new Vector3(bay,11.29f,22.2f))<=0)continue;
    string[] records={Corner(indices[i]),Corner(indices[i+1]),Corner(indices[i+2])};
    string sig=Enumerable.Range(0,3).Select(n=>records[n]+records[(n+1)%3]+records[(n+2)%3]).OrderBy(v=>v,StringComparer.Ordinal).First();
    if(ledgers.ContainsKey(sig)){proofCounts[bay]++;return true;}
    ledgers[sig]=i;
   }return false;
  }
  for(int i=0;i<indices.Length;i+=3){
   var a=world[indices[i]];var b=world[indices[i+1]];var c=world[indices[i+2]];bool cut=false;
   foreach(int bay in new[]{-7,0,7})foreach(var (y,Y) in new[]{(166.27f,170.13f),(170.27f,bay==0?172.33f:173.13f)})
    cut|=Panel(a,bay,y,Y)&&Panel(b,bay,y,Y)&&Panel(c,bay,y,Y);
   if(cut)removed++;else if(clean&&RepeatedLedger(a,b,c,i))coincident++;else{keep.Add(indices[i]);keep.Add(indices[i+1]);keep.Add(indices[i+2]);}
  }
  if(removed!=72)throw new Exception("actual source removed "+removed);
  var writable=Mesh.AllocateWritableMeshData(1);var dest=writable[0];dest.SetVertexBufferParams(d.vertexCount,src.GetVertexAttributes());
  for(int i=0;i<src.vertexBufferCount;i++)dest.GetVertexData<byte>(i).CopyFrom(d.GetVertexData<byte>(i));
  dest.SetIndexBufferParams(keep.Count,IndexFormat.UInt32);dest.GetIndexData<int>().CopyFrom(keep.ToArray());dest.subMeshCount=1;
  dest.SetSubMesh(0,new SubMeshDescriptor(0,keep.Count),MeshUpdateFlags.DontRecalculateBounds);
  var result=new Mesh{name=clean?"Facade verified ledger copy":"Facade with six stock panels removed"};Mesh.ApplyAndDisposeWritableMeshData(writable,result);result.bounds=src.bounds;
  using var proof=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(result);
  for(int i=0;i<src.vertexBufferCount;i++)if(!proof[0].GetVertexData<byte>(i).SequenceEqual(d.GetVertexData<byte>(i)))throw new Exception("vertex attributes");
  if(!proof[0].GetIndexData<int>().SequenceEqual(keep))throw new Exception("retained triangles");
  if(clean){File.WriteAllLines(Path.Combine(Root,"Reports/ledger-reduction.csv"),new[]{"bay,identical_removed"}.Concat(proofCounts.Select(g=>$"{g.Key},{g.Value}")));}
  else File.WriteAllText(Path.Combine(Root,"Reports/unity-mesh.txt"),$"Original triangles {indices.Length/3}; retained {keep.Count/3}; replaced {removed}; exact original vertex buffers verified.");
  return Store(result);
 }
 public static void Prepare(){
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
  var sc=EditorSceneManager.OpenScene(NorthCornersEditor.Main);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception(Main);sc=EditorSceneManager.OpenScene(Main);
  var src=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Facade__Wood"&&f.GetComponent<MeshRenderer>().enabled);
  File.WriteAllText(Path.Combine(Root,"Reports/original-path.txt"),AssetDatabase.GetAssetPath(src.sharedMesh));
  WithoutPanels(src,true);src.sharedMesh=WithoutPanels(src);
  foreach(bool flat in new[]{false,true}){
  using var rd=new BinaryReader(File.OpenRead(Path.Combine(Root,"Modules/"+(flat?"flat":"boards")+".bin")));if(rd.ReadInt32()!=1)throw new Exception("groups");rd.ReadBytes(rd.ReadInt32());
  int nv=rd.ReadInt32(),ni=rd.ReadInt32();var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var ix=new int[ni];
  for(int j=0;j<nv;j++){
   float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();v[j]=new(x,z,y-148);n[j]=new(a,c,b);uv[j]=new(rd.ReadSingle(),rd.ReadSingle());
  }
  for(int j=0;j<ni;j+=3){ix[j]=rd.ReadInt32();ix[j+2]=rd.ReadInt32();ix[j+1]=rd.ReadInt32();}
  var m=new Mesh{name=flat?"Planed fields":"Six porch ceiling fields",vertices=v,normals=n,uv=uv,triangles=ix};m.RecalculateTangents();m.RecalculateBounds();
  if(m.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception("nonfinite tangent");
  var ob=new GameObject(flat?"Porch study | planed boards":"Porch study | jointed ceiling boards");ob.AddComponent<MeshFilter>().sharedMesh=Store(m);
  ob.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/CourtyardSky/Core Honey in daylight.mat");
  ob.SetActive(!flat);
  }
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
 }
}
