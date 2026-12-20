using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static partial class MP1InteriorAudio {
 const string Dir="Assets/GableApproach/Interior/";
 static readonly List<string> changes=new();
 static MeshFilter Find(string name)=>UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f=>f.name==name&&f.GetComponent<Renderer>().enabled);
 static Mesh Cut(Mesh old,Transform t,Func<Vector3,bool> inside,string label){
  var m=UnityEngine.Object.Instantiate(old);m.name=label;var v=m.vertices;int removed=0;
  for(int s=0;s<m.subMeshCount;s++){var indices=m.GetTriangles(s);var keep=new List<int>();for(int i=0;i<indices.Length;i+=3){if(inside(t.TransformPoint(v[indices[i]]))&&inside(t.TransformPoint(v[indices[i+1]]))&&inside(t.TransformPoint(v[indices[i+2]]))){removed++;continue;}keep.Add(indices[i]);keep.Add(indices[i+1]);keep.Add(indices[i+2]);}m.SetTriangles(keep,s);}
  if(removed==0)throw new Exception("No identified door faces: "+label);m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+label+".asset");changes.Add(label+" removed triangles="+removed+" source="+AssetDatabase.GetAssetPath(old));return m;
 }
 static void CutOwner(string name,Func<Vector3,bool> inside){var f=Find(name);var m=Cut(f.sharedMesh,f.transform,inside,name+" rear closure");f.sharedMesh=m;var c=f.GetComponent<MeshCollider>();if(c)c.sharedMesh=m;}
 static Vector2 IncidentUV(Vector3 world,MeshFilter sample){
  var m=sample.sharedMesh;var v=m.vertices;var uv=m.uv2;var ix=m.triangles;float best=float.MaxValue;Vector2 found=Vector2.zero;
  // Interpolate on the nearest surviving planar HB1 lime/stone triangle at the same height.
  for(int i=0;i<ix.Length;i+=3){var a=sample.transform.TransformPoint(v[ix[i]]);var b=sample.transform.TransformPoint(v[ix[i+1]]);var c=sample.transform.TransformPoint(v[ix[i+2]]);var normal=Vector3.Cross(b-a,c-a).normalized;if(normal.z>-.98f)continue;
   var center=(a+b+c)/3;float score=Mathf.Abs(center.y-world.y)*5+Mathf.Abs(center.x-world.x);if(score>=best)continue;best=score;found=(uv[ix[i]]+uv[ix[i+1]]+uv[ix[i+2]])/3;
  }return found;
 }
 static GameObject Box(Transform parent,string label,Vector3 min,Vector3 max,Material material,MeshFilter sample=null){
  var g=new GameObject(label);g.transform.SetParent(parent,false);g.layer=10;var v=new List<Vector3>();var uv=new List<Vector2>();var uv2=new List<Vector2>();var tri=new List<int>();
  var p=new[]{new Vector3(min.x,min.y,min.z),new Vector3(max.x,min.y,min.z),new Vector3(max.x,max.y,min.z),new Vector3(min.x,max.y,min.z),new Vector3(min.x,min.y,max.z),new Vector3(max.x,min.y,max.z),new Vector3(max.x,max.y,max.z),new Vector3(min.x,max.y,max.z)};
  foreach(var face in new[]{new[]{0,3,2,1},new[]{4,5,6,7},new[]{0,4,7,3},new[]{1,2,6,5},new[]{0,1,5,4},new[]{3,7,6,2}}){int n=v.Count;foreach(int k in face){v.Add(p[k]);uv.Add(new Vector2(p[k].x,p[k].y)/(sample?4.7f:1.86f));uv2.Add(sample?IncidentUV(p[k],sample):Vector2.zero);}tri.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
  var m=new Mesh{name=label};m.SetVertices(v);m.SetUVs(0,uv);m.SetUVs(1,uv2);m.SetColors(Enumerable.Repeat(Color.white,v.Count).ToList());m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Dir+label+".asset");g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=material;g.AddComponent<MeshCollider>().sharedMesh=m;return g;
 }
 public static void Integrate(){
  if(File.Exists(Root+"interior-v65-changes.txt"))throw new Exception("Already integrated");EditorSceneManager.OpenScene(Scene);if(!AssetDatabase.IsValidFolder(Dir.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/GableApproach","Interior");
  var body=Find("CB1 Body");var stand=Find("CB1 Stand");var oldBody=body.GetComponent<Renderer>().bounds;var oldStand=stand.GetComponent<Renderer>().bounds;
  if(Mathf.Abs(oldStand.max.z-38.45f)>.005f)throw new Exception("Unexpected study position");
  // Set back 0.545 m from the measured inner plinth; retain its size, axis and floor height.
  const float delta=10.2f;body.transform.position+=Vector3.forward*delta;stand.transform.position+=Vector3.forward*delta;
  changes.Add($"Neutral study translated z +{delta}; body before {oldBody.min:F4}..{oldBody.max:F4}; stand before {oldStand.min:F4}..{oldStand.max:F4}");
  var inner=GameObject.Find("HB1 | inner rear wall");var outer=GameObject.Find("MP1 | finished north terrace").transform.Find("RT1 finish");
  foreach(string name in new[]{"HB1 SmokedHeartwood","HB1 SmokedRail","HB1 threshold","HB1 bar"}){var t=inner.transform.Find(name);if(!t)throw new Exception(name);changes.Add("Removed "+PathOf(t));UnityEngine.Object.DestroyImmediate(t.gameObject);}
  var threshold=outer.Find("Closed threshold contact");if(!threshold)throw new Exception("Rear threshold missing");UnityEngine.Object.DestroyImmediate(threshold.gameObject);
  bool Central(Vector3 p)=>Mathf.Abs(p.x)<2.05f&&p.z>49.70f&&p.y<9.5f;
  foreach(string name in new[]{"RT1 Wall_Wood","RT1 Wall_Heart","RT1 Wall_Dark","RT1 Wall_Bronze"})CutOwner(name,Central);
  var contact=outer.Find("RT1 exterior contact").GetComponent<MeshCollider>();contact.sharedMesh=Cut(contact.sharedMesh,contact.transform,Central,"RT1 contact rear closure");
  CutOwner("HB1 Stone",p=>Mathf.Abs(p.x)<1.906f&&p.y<3.841f);
  CutOwner("HB1 Lime",p=>Mathf.Abs(p.x)<1.866f&&p.y>=3.839f&&p.y<=9.131f);
  var root=new GameObject("MP1 | rear sanctuary wall");var lime=Find("HB1 Lime");var stone=Find("HB1 Stone");
  Box(root.transform,"Rear masonry core",new(-1.865f,3.84f,49.29f),new(1.865f,9.13f,49.71f),lime.GetComponent<Renderer>().sharedMaterial,lime);
  // Same central bay width and raised plaster plane as RT1, joining its retained head panel.
  Box(root.transform,"Rear outer lime infill",new(-3.25f,4.44f,49.719f),new(3.25f,9.35f,49.878f),Find("RT1 Wall_Lime").GetComponent<Renderer>().sharedMaterial);
  for(int row=0;row<3;row++){
   float low=new[]{3.605f,4.022f,4.439f}[row],high=new[]{4.012f,4.43f,4.525f}[row],depth=new[]{.069f,.067f,.095f}[row];
   float start=-1.91f;int n=0;while(start<1.90f){float finish=Mathf.Min(1.91f,start+(n==0&&row==1?.77f:1.54f));Box(root.transform,$"Rear inner plinth {row}-{n}",new(start+.005f,low,49.29f-depth),new(finish-.005f,high,49.291f),stone.GetComponent<Renderer>().sharedMaterial,stone);start=finish;n++;}
  }
  // The exterior wall is closed down to the existing floor, with matching stone base.
  Box(root.transform,"Rear outer plinth",new(-1.89f,3.60f,49.71f),new(1.89f,4.44f,49.88f),AssetDatabase.LoadAssetAtPath<Material>("Assets/StoneCourt/Trim.mat"));
  var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();if(clearance){clearance.obstacles=clearance.obstacles.Where(f=>f).Concat(root.GetComponentsInChildren<MeshFilter>()).Distinct().ToArray();changes.Add("Camera obstacle references refreshed; algorithm unchanged");}
  Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  changes.Add("Study after body="+body.GetComponent<Renderer>().bounds+" stand="+stand.GetComponent<Renderer>().bounds);File.WriteAllLines(Root+"interior-v65-changes.txt",changes);
 }
}
