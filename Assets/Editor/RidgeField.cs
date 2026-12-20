using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
public static partial class RidgeEditor {
 [Serializable] class FieldSpec{public float half;public int size;public float[] origin,forward,up,right;}
 public static void ApplyField(){
  var sc=EditorSceneManager.OpenScene(Main);
  var root=GameObject.Find("RL | incident upper light");if(root)UnityEngine.Object.DestroyImmediate(root);
  root=new GameObject("RL | incident upper light");
  var spec=JsonUtility.FromJson<FieldSpec>(File.ReadAllText(Path.Combine(Root,"Reports/field.json")));
  Vector3 U(float[] v)=>new(v[0],v[2],v[1]);
  var p=U(spec.origin)-new Vector3(0,0,148);var d=U(spec.forward);var right=U(spec.right);var up=U(spec.up);
  var tex=new Texture2D(spec.size,spec.size,TextureFormat.RGBAHalf,false,true){name="Roof incident field",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point};
  tex.LoadRawTextureData(File.ReadAllBytes(Path.Combine(Root,"Models/upper-field.half")));tex.Apply(false,true);tex=Store(tex,tex.name);
  var sh=Shader.Find("VanTu/Interior/Static roof bounce");if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("field shader");
  var rows=new List<string>{"receiver,finish,triangles"};
  foreach(string key in new[]{"RoofTop__Tile","RoofTop__Wood"}){
   var f=Owner(key);var mesh=f.sharedMesh;var materials=f.GetComponent<MeshRenderer>().sharedMaterials;
   using var data=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);var m=data[0];using var pos=new NativeArray<Vector3>(m.vertexCount,Allocator.Temp);m.GetVertices(pos);
   using var uv=new NativeArray<Vector2>(m.vertexCount,Allocator.Temp);m.GetUVs(0,uv);
   for(int sub=0;sub<m.subMeshCount;sub++){
    var finish=materials[sub];if(key=="RoofTop__Tile"&&!AssetDatabase.GetAssetPath(finish).Contains("Lining"))continue;
    using var idx=new NativeArray<int>(m.GetSubMesh(sub).indexCount,Allocator.Temp);m.GetIndices(idx,sub);
    var v=new List<Vector3>();var st=new List<Vector2>();var ix=new List<int>();var map=new Dictionary<int,int>();
    int Map(int orig){if(map.TryGetValue(orig,out int known))return known;int n=v.Count;map.Add(orig,n);v.Add(pos[orig]);st.Add(uv[orig]);return n;}
    for(int j=0;j<idx.Length;j+=3){
     int a=idx[j],b=idx[j+1],c=idx[j+2];Vector3 To(int i)=>f.transform.TransformPoint(pos[i])-p;
     var A=To(a);var B=To(b);var C=To(c);bool Outside(Vector3 n,float k=0)=>Vector3.Dot(A,n)<k&&Vector3.Dot(B,n)<k&&Vector3.Dot(C,n)<k;
     if(Outside(d,.25f)||Outside(-d,-40)||Outside(d*spec.half+right)||Outside(d*spec.half-right)||Outside(d*spec.half+up)||Outside(d*spec.half-up))continue;
     ix.Add(Map(a));ix.Add(Map(b));ix.Add(Map(c));
    }
    if(ix.Count==0)continue;
    var part=new Mesh{name="Receiver "+key+sub};part.SetVertices(v);part.SetUVs(0,st);part.SetTriangles(ix,0);part.RecalculateBounds();part.UploadMeshData(true);part=Store(part,part.name);
    var o=new GameObject(part.name);o.transform.SetParent(root.transform,false);o.transform.position=f.transform.position;o.transform.rotation=f.transform.rotation;o.transform.localScale=f.transform.lossyScale;
    o.AddComponent<MeshFilter>().sharedMesh=part;var rend=o.AddComponent<MeshRenderer>();rend.shadowCastingMode=ShadowCastingMode.Off;rend.receiveShadows=false;rend.lightProbeUsage=LightProbeUsage.Off;rend.reflectionProbeUsage=ReflectionProbeUsage.Off;
    var mat=new Material(sh){name=part.name+" direct"};if(!finish.HasProperty("_BaseMap"))throw new Exception("unknown grain "+finish.name);mat.SetTexture("_BaseMap",finish.GetTexture("_BaseMap"));mat.SetTextureScale("_BaseMap",finish.GetTextureScale("_BaseMap"));mat.SetTextureOffset("_BaseMap",finish.GetTextureOffset("_BaseMap"));
    if(finish.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",finish.GetColor("_BaseColor"));mat.SetTexture("_Field",tex);mat.SetVector("_Origin",p);mat.SetVector("_Right",right);mat.SetVector("_Up",up);mat.SetVector("_Forward",d);mat.SetFloat("_Half",spec.half);rend.sharedMaterial=Store(mat,mat.name);
    rows.Add($"{key},{finish.name},{ix.Count/3}");
   }
  }
  if(rows.Count!=3)throw new Exception("expected lining and wood: "+string.Join("|",rows));
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();
  foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>()){
   var dest=AssetDatabase.GetAssetPath(renderer.sharedMaterial);AssetDatabase.ImportAsset(dest,ImportAssetOptions.ForceUpdate);
   var saved=AssetDatabase.LoadAssetAtPath<Material>(dest);if(!saved.HasProperty("_Forward")||Vector3.Distance(saved.GetVector("_Origin"),p)>.0001f||Mathf.Abs(saved.GetFloat("_Half")-spec.half)>.00001f)throw new Exception("field parameters lost "+dest);
  }
  File.WriteAllLines(Path.Combine(Root,"Reports/receivers.csv"),rows);
 }
}
