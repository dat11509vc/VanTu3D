using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using VanTu.UX00R02B;
public static partial class SLEditor{
 public const string Dir="Assets/SideLightLab/", Main=Dir+"Walk.unity";
 public static string Root=>Environment.GetEnvironmentVariable("VT_SIDELIGHT");
 public static readonly string[] Keys={"Hall__Plaster","Returns_Lime","Returns_Deepwood","Hall__Redwood"};
 static MeshFilter RendererMesh(string key)=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(o=>o.name==key&&o.GetComponent<MeshRenderer>()&&o.GetComponent<MeshRenderer>().enabled);
 static void Write(BinaryWriter b,Vector3 v){b.Write(v.x);b.Write(v.y);b.Write(v.z);}
 public static void Dump(){
  EditorSceneManager.OpenScene(HallPostsEditor.Main);var reports=new List<string>();
  foreach(var key in Keys){
   var mf=RendererMesh(key);var m=mf.sharedMesh;using var snap=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(m);var d=snap[0];
   var attrs=m.GetVertexAttributes();reports.Add(key+" "+string.Join(" ",attrs.Select(v=>v.attribute+"/"+v.dimension))+" "+mf.transform.localToWorldMatrix);
   File.WriteAllLines(Path.Combine(Root,"Reports/unity-mesh.txt"),reports);
   if(attrs.Any(v=>v.attribute!=VertexAttribute.Position&&v.attribute!=VertexAttribute.Normal&&v.attribute!=VertexAttribute.Tangent&&v.attribute!=VertexAttribute.TexCoord0))throw new Exception("channels "+key);
   using var pos=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var normal=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var tan=new NativeArray<Vector4>(d.vertexCount,Allocator.Temp);using var uv=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp);
   var indices=new List<int>();var lens=new List<int>();for(int sub=0;sub<d.subMeshCount;sub++){using var ids=new NativeArray<int>(d.GetSubMesh(sub).indexCount,Allocator.Temp);d.GetIndices(ids,sub);indices.AddRange(ids);lens.Add(ids.Length);}File.WriteAllLines(Path.Combine(Root,"Models/"+key+".sub"),lens.Select(i=>i.ToString()));
   d.GetVertices(pos);d.GetNormals(normal);if(m.HasVertexAttribute(VertexAttribute.Tangent))d.GetTangents(tan);d.GetUVs(0,uv);
   using var b=new BinaryWriter(File.Create(Path.Combine(Root,"Models/"+key+".source")));b.Write(d.vertexCount);b.Write(indices.Count);
   for(int i=0;i<pos.Length;i++){var w=mf.transform.TransformPoint(pos[i]);Write(b,new Vector3(w.x,w.z+148,w.y));Write(b,normal[i]);b.Write(tan[i].x);b.Write(tan[i].y);b.Write(tan[i].z);b.Write(tan[i].w);b.Write(uv[i].x);b.Write(uv[i].y);}
   foreach(var i in indices)b.Write(i);
  }
 }
 public static void Witness(){
  EditorSceneManager.OpenScene(HallPostsEditor.Main);var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();QualitySettings.renderPipeline=app.proofPipeline;
  var c=new GameObject("witness").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.allowHDR=true;c.orthographic=true;c.orthographicSize=.14f;c.aspect=1;c.transform.position=new(0,1,-40);c.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);c.GetUniversalAdditionalCameraData().renderPostProcessing=false;
  var card=GameObject.CreatePrimitive(PrimitiveType.Cube);card.transform.position=new(0,.05f,-40);card.transform.localScale=new(.5f,.02f,.5f);
  var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.SetColor("_BaseColor",new Color(.18f,.18f,.18f,1));mat.SetFloat("_Smoothness",0);mat.DisableKeyword("_SPECULARHIGHLIGHTS_ON");mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");card.GetComponent<MeshRenderer>().sharedMaterial=mat;
  var rt=new RenderTexture(32,32,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};var rows=new List<string>{"linear_reflectance,red,green,blue"};ArrivalShadow.Apply((UniversalRenderPipelineAsset)app.proofPipeline,c.transform.position.z);
  foreach(float rho in new[]{0f,.18f,.36f}){
   mat.SetColor("_BaseColor",new Color(rho,rho,rho,1).gamma);
   RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;
   var tex=new Texture2D(32,32,TextureFormat.RGBAHalf,false,true);tex.ReadPixels(new Rect(0,0,32,32),0,0);tex.Apply();var q=tex.GetPixel(16,16);
   rows.Add(FormattableString.Invariant($"{rho:R},{q.r:R},{q.g:R},{q.b:R}"));UnityEngine.Object.DestroyImmediate(tex);
  }
  File.WriteAllLines(Path.Combine(Root,"Reports/witness.csv"),rows);c.targetTexture=null;RenderTexture.active=null;rt.Release();
 }
}