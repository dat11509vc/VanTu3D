using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static partial class MP1InteriorAudio {
 struct V {public Vector3 p,n;public Vector2 uv,light;public static V Lerp(V a,V b,float t)=>new(){p=Vector3.Lerp(a.p,b.p,t),n=Vector3.Lerp(a.n,b.n,t),uv=Vector2.Lerp(a.uv,b.uv,t),light=Vector2.Lerp(a.light,b.light,t)};}
 static List<V> ClipX(List<V> polygon,float edge,bool left){var result=new List<V>();for(int i=0;i<polygon.Count;i++){var a=polygon[i];var b=polygon[(i+1)%polygon.Count];bool ina=left?a.p.x<=edge:a.p.x>=edge;bool inb=left?b.p.x<=edge:b.p.x>=edge;if(ina)result.Add(a);if(ina!=inb)result.Add(V.Lerp(a,b,(edge-a.p.x)/(b.p.x-a.p.x)));}return result;}
 static Mesh OpenCentralPanel(Mesh source){var p=source.vertices;var n=source.normals;var uv=source.uv;var light=source.uv2;var ix=source.triangles;var verts=new List<V>();var indices=new List<int>();
  for(int i=0;i<ix.Length;i+=3){var triangle=new List<V>();for(int k=0;k<3;k++){int j=ix[i+k];triangle.Add(new V{p=p[j],n=n[j],uv=uv[j],light=light[j]});}foreach(var polygon in new[]{ClipX(triangle,-3.11f,true),ClipX(triangle,3.11f,false)}){int start=verts.Count;verts.AddRange(polygon);for(int k=1;k+1<polygon.Count;k++)indices.AddRange(new[]{start,start+k,start+k+1});}}
  var m=new Mesh{name="HB1 central bay retained"};m.SetVertices(verts.Select(v=>v.p).ToList());m.SetNormals(verts.Select(v=>v.n).ToList());m.SetUVs(0,verts.Select(v=>v.uv).ToList());m.SetUVs(1,verts.Select(v=>v.light).ToList());m.SetTriangles(indices,0);m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+m.name+".asset");return m;
 }
 static Vector2 WallLightUV(float height){
  var m=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/RearScreenLab/Lime.asset");var p=m.vertices;var uv=m.uv2;var ix=m.triangles;var q=new Vector3(4.5f,Mathf.Clamp(height,3.601f,12.599f),49.29f);
  for(int i=0;i<ix.Length;i+=3){var a=p[ix[i]];var b=p[ix[i+1]];var c=p[ix[i+2]];if(Mathf.Abs(a.z-49.29f)>.001f||Mathf.Abs(b.z-49.29f)>.001f||Mathf.Abs(c.z-49.29f)>.001f)continue;
   var e=b-a;var f=c-a;var d=q-a;float ee=Vector3.Dot(e,e),ff=Vector3.Dot(f,f),ef=Vector3.Dot(e,f),de=Vector3.Dot(d,e),df=Vector3.Dot(d,f),den=ee*ff-ef*ef;if(Mathf.Abs(den)<1e-7f)continue;float v=(ff*de-ef*df)/den,w=(ee*df-ef*de)/den,u=1-v-w;if(u<-.001f||v<-.001f||w<-.001f)continue;return uv[ix[i]]*u+uv[ix[i+1]]*v+uv[ix[i+2]]*w;
  }throw new Exception("No measured lime lighting chart at "+height);
 }
 public static void CorrectSurface(){EditorSceneManager.OpenScene(Scene);var root=GameObject.Find("MP1 | rear sanctuary wall").transform;var lime=Find("HB1 Lime");lime.sharedMesh=OpenCentralPanel(AssetDatabase.LoadAssetAtPath<Mesh>("Assets/RearScreenLab/Lime.asset"));
  foreach(string key in new[]{"Rear masonry core","Rear outer lime infill"})UnityEngine.Object.DestroyImmediate(root.Find(key).gameObject);
  var panel=Box(root,"Rear continuous inner lime",new(-3.11f,3.60f,49.29f),new(3.11f,12.60f,49.71f),lime.GetComponent<Renderer>().sharedMaterial);
  var mesh=panel.GetComponent<MeshFilter>().sharedMesh;mesh.uv2=mesh.vertices.Select(v=>WallLightUV(v.y)).ToArray();mesh.uv=mesh.vertices.Select(v=>new Vector2(v.x,v.y)/4.7f).ToArray();EditorUtility.SetDirty(mesh);
  var stone=Find("HB1 Stone");foreach(var f in root.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Rear inner plinth"))){var m=f.sharedMesh;var sample=IncidentUV(new Vector3(2.4f,m.bounds.center.y,49.2f),stone);m.uv2=Enumerable.Repeat(sample,m.vertexCount).ToArray();m.uv=m.vertices.Select(v=>new Vector2(v.x,v.y)/2.4f).ToArray();EditorUtility.SetDirty(m);}
  CutOwner("RT1 Wall_Lime",p=>Mathf.Abs(p.x)<3.251f);
  Box(root,"Rear continuous outer lime",new(-3.25f,4.44f,49.719f),new(3.25f,11.99f,49.878f),Find("RT1 Wall_Lime").GetComponent<Renderer>().sharedMaterial);
  var empty=Find("RT1 Wall_Bronze");if(empty.sharedMesh.triangles.Length==0)UnityEngine.Object.DestroyImmediate(empty.gameObject);
  RebindRearVisibility();
  var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();clearance.obstacles=clearance.obstacles.Where(f=>f).Concat(root.GetComponentsInChildren<MeshFilter>()).Distinct().ToArray();
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  File.WriteAllText(Root+"interior-v65-surface-correction.txt","Replaced central HB1 lime geometry across x +/-3.11; continuous chart sampled from adjacent plain wall x=4.5 at corresponding height. No interpolation across packed atlas islands. Stone chart coordinates constant within each new block. Exterior head/infill replaced by continuous bay. Original asset files preserved.\n");
 }
 static void RebindRearVisibility(){
  var visibility=UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>();
  var root=GameObject.Find("MP1 | rear sanctuary wall").transform;
  visibility.additions=visibility.additions.Where(r=>r).Concat(new[]{root.Find("Rear continuous outer lime").GetComponent<MeshRenderer>(),root.Find("Rear outer plinth").GetComponent<MeshRenderer>()}).Distinct().ToArray();
  EditorUtility.SetDirty(visibility);
 }
 public static void RepairVisibility(){
  EditorSceneManager.OpenScene(Scene);var visibility=UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>();
  var rows=new List<string>();int missing=visibility.additions.Count(r=>!r);rows.Add("Before: missing renderer references="+missing);
  if(missing!=1)throw new Exception("Unexpected missing-reference scope");RebindRearVisibility();
  var eye=visibility.eye;var previous=eye.position;var seen=new HashSet<bool>();
  try{
   foreach(var p in new[]{new Vector3(0,1.65f,-144),new Vector3(0,1.65f,-40),new Vector3(-60,1.65f,-79),new Vector3(0,1.65f,0),new Vector3(-60,1.65f,-50),new Vector3(0,1.65f,65),new Vector3(0,1.65f,-40),new Vector3(0,5.265f,49)}){
    eye.position=p;visibility.Inspect();seen.Add(visibility.Occluded);
    if(visibility.additions.Any(r=>!r||r.enabled==visibility.Occluded))throw new Exception("Visibility state mismatch "+p);
    rows.Add($"eye={p:F3} occluded={visibility.Occluded} valid={visibility.additions.Length} rendererStatesMatch=True");
   }
   if(seen.Count!=2)throw new Exception("Both visibility states must be exercised");
  }finally{eye.position=previous;visibility.Inspect();}
  if(visibility.additions.Any(r=>!r))throw new Exception("Stale renderer");
  // Persist only repaired references; runtime derives the enabled state again from the actual camera.
  foreach(var r in visibility.additions)r.enabled=true;
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  File.WriteAllLines(Root+"v66-visibility-repair.txt",rows);
 }
}
