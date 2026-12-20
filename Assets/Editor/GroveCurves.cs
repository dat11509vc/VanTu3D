using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using Unity.Collections;
public static partial class GroveCurrent {
 static Mesh Curved(Mesh original,List<string> qa){
  using var data=MeshUtility.AcquireReadOnlyMeshData(original);var d=data[0];using var v=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var uv=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp);d.GetVertices(v);d.GetUVs(0,uv);
  if(v.Length%6!=0||original.GetIndexCount(0)!=(uint)(v.Length/6*12))throw new Exception("Unknown sprig topology "+original.name);
  using var indices=new NativeArray<int>((int)original.GetIndexCount(0),Allocator.Temp);d.GetIndices(indices,0,true);for(int i=0;i<indices.Length;i++)if(indices[i]/6!=i/12)throw new Exception("Sprig crosses cell");
  bool far=original.name.Contains("_1_Sprigs");int columns=far?2:3;var points=new List<Vector3>();var tex=new List<Vector2>();var faces=new List<int>();float minArea=float.MaxValue,minUV=float.MaxValue,minProjected=float.MaxValue,maxTip=0;
  for(int start=0;start<v.Length;start+=6){
   var c0=(v[start]+v[start+1])*.5f;var c2=(v[start+4]+v[start+5])*.5f;var axis=(c2-c0).normalized;var across=(v[start+1]-v[start]).normalized;var plane=Vector3.Cross(across,axis).normalized;
   float seed=Mathf.Sin(Vector3.Dot(c0,new Vector3(12.9898f,78.233f,37.719f)))*43758.5453f;float q=seed-Mathf.Floor(seed);float angle=(q<.5f?-1:1)*Mathf.Lerp(24,42,Mathf.Abs(q-.5f)*2);int first=points.Count;
   for(int row=0;row<3;row++){
    float t=row==0?0:row==1?.54f:1;var center=(v[start+row*2]+v[start+row*2+1])*.5f;var width=(v[start+row*2+1]-v[start+row*2])*.5f;var rotated=Quaternion.AngleAxis(angle*t,axis)*width;
    for(int col=0;col<columns;col++){float s=(float)col/(columns-1)*2-1;var point=center+rotated*s+plane*(.055f*Mathf.Sin(Mathf.PI*t)*(1-s*s));points.Add(point);tex.Add(Vector2.Lerp(uv[start+row*2],uv[start+row*2+1],(s+1)*.5f));}
    if(row==0)maxTip=Mathf.Max(maxTip,Vector3.Distance(points[first],v[start]));
   }
   for(int row=0;row<2;row++)for(int col=0;col<columns-1;col++){
    int a=first+row*columns+col,b=a+columns;foreach(var ids in new[]{new[]{a,a+1,b+1},new[]{a,b+1,b}}){
     var ab=points[ids[1]]-points[ids[0]];var ac=points[ids[2]]-points[ids[0]];float area=Vector3.Cross(ab,ac).magnitude*.5f;float projected=Vector3.Dot(Vector3.Cross(ab,ac),plane)*.5f;var x=tex[ids[1]]-tex[ids[0]];var y=tex[ids[2]]-tex[ids[0]];float ua=Mathf.Abs(x.x*y.y-x.y*y.x)*.5f;
     minArea=Mathf.Min(minArea,area);minUV=Mathf.Min(minUV,ua);minProjected=Mathf.Min(minProjected,projected);if(area<1e-7f||ua<1e-9f||projected<1e-7f)throw new Exception("Fold/degenerate leaf "+original.name+" card="+start/6);faces.AddRange(ids);
    }
   }
  }
  var mesh=new Mesh{name=original.name+" | curved proof"};mesh.SetVertices(points);mesh.SetUVs(0,tex);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
  if(mesh.normals.Any(n=>!float.IsFinite(n.x+n.y+n.z)||n.sqrMagnitude<.9f)||mesh.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception("Invalid normal/tangent");
  qa.Add(FormattableString.Invariant($"{original.name},{original.vertexCount},{mesh.vertexCount},{original.GetIndexCount(0)/3},{faces.Count/3},{minArea},{minUV},{minProjected},{maxTip},{Vector3.Distance(original.bounds.min,mesh.bounds.min)},{Vector3.Distance(original.bounds.max,mesh.bounds.max)}"));return mesh;
 }
 static void RoofMasks(Camera c,bool portrait,MeshRenderer[] targets,Dictionary<MeshRenderer,Mesh> originals,Dictionary<Mesh,Mesh> curves,Material leaf,Material trial){
  var roofs=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.name.StartsWith("RoofLow__")||r.name.StartsWith("RoofMid__")||r.name.StartsWith("RoofTop__")||r.name.StartsWith("TileNear")).ToArray();
  if(roofs.Length==0)throw new Exception("No roof mask targets");var saved=roofs.Select(r=>r.sharedMaterials).ToArray();var mark=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mark.SetColor("_BaseColor",Color.magenta);var grove=GameObject.Find("MP1 | processional grove");
  try{foreach(var roof in roofs)roof.sharedMaterials=Enumerable.Repeat(mark,roof.sharedMaterials.Length).ToArray();foreach(string mode in new[]{"baseline","curved","treeless"}){
   foreach(var r in targets){r.sharedMaterial=mode=="curved"?trial:leaf;r.GetComponent<MeshFilter>().sharedMesh=mode=="curved"&&curves.ContainsKey(originals[r])?curves[originals[r]]:originals[r];}grove.SetActive(mode!="treeless");Shot(c,"west-hall-roof-"+mode,portrait);
  }}finally{grove.SetActive(true);for(int i=0;i<roofs.Length;i++)roofs[i].sharedMaterials=saved[i];foreach(var r in targets){r.sharedMaterial=leaf;r.GetComponent<MeshFilter>().sharedMesh=originals[r];}UnityEngine.Object.Destroy(mark);}
 }
}
