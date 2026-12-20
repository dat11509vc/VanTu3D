using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Original planting geometry and arrangement. Current approved grove assets remain shared.
public static partial class MP1GardenProduction {
 static List<PavedTriangle> worldPaving; static readonly List<Action> worldCommit=new();
 static readonly Dictionary<Vector2Int,List<PavedTriangle>> worldGrid=new();
 static List<(Vector3 p,float radius)> worldPlants;
 static readonly List<string> worldPlacement=new();
 static Vector2 XZ(Vector3 p)=>new(p.x,p.z);
 static void ReadWorldPaving(){
  worldPaving=new();worldPlants=new();worldGrid.Clear();
  foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
   string n=f.name.ToLowerInvariant();if(!(n.Contains("paving")||n.Contains("walk")||n.Contains("terrace")||n.Contains("stepped entry")||n.Contains("floor")||n.Contains("court"))||!f.sharedMesh)continue;
   using var data=MeshUtility.AcquireReadOnlyMeshData(f.sharedMesh);var d=data[0];using var v=new Unity.Collections.NativeArray<Vector3>(d.vertexCount,Unity.Collections.Allocator.Temp);d.GetVertices(v);
   for(int sub=0;sub<d.subMeshCount;sub++){using var ix=new Unity.Collections.NativeArray<int>(d.GetSubMesh(sub).indexCount,Unity.Collections.Allocator.Temp);d.GetIndices(ix,sub,true);
    for(int k=0;k<ix.Length;k+=3){var a3=f.transform.TransformPoint(v[ix[k]]);var b3=f.transform.TransformPoint(v[ix[k+1]]);var c3=f.transform.TransformPoint(v[ix[k+2]]);if(Mathf.Max(a3.y,Mathf.Max(b3.y,c3.y))>1||Mathf.Abs(Vector3.Cross(b3-a3,c3-a3).y)<.00001f)continue;var a=XZ(a3);var b=XZ(b3);var c=XZ(c3);worldPaving.Add(new PavedTriangle{a=a,b=b,c=c,bounds=Rect.MinMaxRect(Mathf.Min(a.x,Mathf.Min(b.x,c.x)),Mathf.Min(a.y,Mathf.Min(b.y,c.y)),Mathf.Max(a.x,Mathf.Max(b.x,c.x)),Mathf.Max(a.y,Mathf.Max(b.y,c.y)))});}
   }
  }
  if(worldPaving.Count<10)throw new Exception("No paved surface mask");
  foreach(var t in worldPaving)for(int x=Mathf.FloorToInt(t.bounds.xMin/8);x<=Mathf.FloorToInt(t.bounds.xMax/8);x++)for(int z=Mathf.FloorToInt(t.bounds.yMin/8);z<=Mathf.FloorToInt(t.bounds.yMax/8);z++){var key=new Vector2Int(x,z);if(!worldGrid.TryGetValue(key,out var list))worldGrid[key]=list=new();list.Add(t);}
 }
 static bool OnPaving(Vector2 p)=>worldGrid.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x/8),Mathf.FloorToInt(p.y/8)),out var list)&&list.Any(t=>t.Contains(p));
 static bool WorldClear(Vector3 p,float radius){
  // Main axis and undecided tower B are not planting space.
  if(Mathf.Pow((p.x+60)/(16.7f+radius),2)+Mathf.Pow((p.z+79)/(21.7f+radius),2)<1)return false;
  if(Mathf.Abs(p.x)<26||Mathf.Abs(p.x)+radius>89.5f||p.z+148<38||p.z+148>236)return false;
  if(p.x>-63-radius&&p.x<-45+radius&&p.z+148>163-radius&&p.z+148<185+radius)return false;
  for(float x=-radius;x<=radius+.001f;x+=radius/2)for(float z=-radius;z<=radius+.001f;z+=radius/2)if(OnPaving(new Vector2(p.x+x,p.z+z)))return false;
  if(Physics.OverlapBox(p+Vector3.up*.95f,new Vector3(radius,.55f,radius),Quaternion.identity,~0,QueryTriggerInteraction.Ignore).Any(c=>c.bounds.max.y>.4f))return false;
  return !worldPlants.Any(t=>(XZ(p)-XZ(t.p)).sqrMagnitude<Mathf.Pow(radius+t.radius,2));
 }
 static Vector3 FitWorld(Vector3 preferred,float radius,float search){
  if(WorldClear(preferred,radius))return preferred;
  for(float d=.5f;d<=search;d+=.5f)for(int i=0;i<24;i++){float a=i*Mathf.PI/12;var p=preferred+new Vector3(Mathf.Cos(a)*d,0,Mathf.Sin(a)*d);if(WorldClear(p,radius))return p;}
  throw new Exception("No clear footprint near "+preferred);
 }
 static void Branch(Shape m,Vector3 a,Vector3 b,float radius,Color color){
  Vector3 axis=(b-a).normalized,u=Vector3.Cross(axis,Vector3.right).normalized;if(u.sqrMagnitude<.1f)u=Vector3.forward;var v=Vector3.Cross(axis,u);int o=m.v.Count;
  for(int ring=0;ring<2;ring++)for(int i=0;i<5;i++){float angle=i*Mathf.PI*2/5;m.V((ring==0?a:b)+(u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*radius*(ring==0?1:.35f),new Vector2(i/5f,0),color);}
  for(int i=0;i<5;i++){int a0=o+i,b0=o+(i+1)%5;m.T(a0,b0,a0+5);m.T(b0,b0+5,a0+5);}
 }
 static void Shrub(Shape m,Vector3 p,float size,int detail,int seed){
  var rng=new System.Random(seed);float f()=> (float)rng.NextDouble();int branches=detail==0?7:4;
  for(int i=0;i<branches;i++){float a=i*2.399963f+.25f*f();var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));float h=size*(.58f+.42f*f());var tip=p+radial*(size*(.3f+.3f*f()))+Vector3.up*h;var middle=Vector3.Lerp(p,tip,.55f)-radial*.08f;
   Branch(m,p,middle,.028f*size,new Color(.34f,.30f,.20f));Branch(m,middle,tip,.019f*size,new Color(.34f,.30f,.20f));
   int nodes=detail==0?4:3;for(int j=0;j<nodes;j++){float t=.25f+.72f*j/(nodes-1);var stem=Vector3.Lerp(middle,tip,t);for(int side=-1;side<=1;side+=2){float angle=a+side*(.9f+.2f*f());var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));Color c=Color.Lerp(new Color(.22f,.35f,.13f),new Color(.44f,.52f,.24f),f());Leaf(m,stem,direction,size*(.20f+.12f*f()),size*.065f,size*.07f,c,detail==0?3:2);}}
  }
 }
 static void WorldDrift(Transform root,string name,Vector3 center,float rx,float rz,int seed,Material leaf,int shrubLimit=18,int coverLimit=70){
  var group=new GameObject("World "+name);group.transform.SetParent(root,false);group.transform.position=center;var near=new Shape();var far=new Shape();random=new System.Random(seed);int shrubs=0,cover=0;
  // A branched, curved drift rather than regularly spaced round beds. Negative spaces remain grass.
  for(int i=0;i<250&&shrubs<shrubLimit;i++){float t=R(-1,1);var p=center+new Vector3(rx*t,0,rz*(.4f*Mathf.Sin(t*3.2f)+R(-.35f,.35f)));float scale=R(.65f,1.15f);if(!WorldClear(p,scale*.78f+.18f))continue;int s=random.Next();Shrub(near,p-center,scale,0,s);Shrub(far,p-center,scale,1,s);worldPlants.Add((p,scale*.62f));shrubs++;}
  for(int i=0;i<500&&cover<coverLimit;i++){float t=R(-1,1);var p=center+new Vector3(rx*t,0,rz*(.5f*Mathf.Sin(t*3.2f)+R(-.65f,.65f)));float size=R(.4f,.85f);if(!WorldClear(p,.35f+size*.4f))continue;int s=random.Next();Plant(near,p-center,size,true,0,s);Plant(far,p-center,size,true,1,s);worldPlants.Add((p,.22f));cover++;}
  if(shrubs<4||cover<8)throw new Exception("Insufficient coherent planting at "+name+" "+shrubs+"/"+cover);
  worldCommit.Add(()=>{var n=PlaceMesh(group.transform,"World "+name+" near",near,leaf);var f=PlaceMesh(group.transform,"World "+name+" far",far,leaf);var lod=group.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.065f,new Renderer[]{n}),new LOD(.009f,new Renderer[]{f})});lod.RecalculateBounds();lod.size=5;});
  worldPlacement.Add(FormattableString.Invariant($"drift,{name},{center.x},{center.z+148},{shrubs},{cover},{near.ix.Count/3},{far.ix.Count/3}"));
 }
 public static void FitPondTree(){
  var scene=EditorSceneManager.OpenScene(Main);var root=GameObject.Find("MP1 | layered landscape");var tree=root.transform.Find("World midstory 15");if(!tree)throw new Exception("Expected new tree missing");var previous=tree.position;tree.GetComponent<Collider>().enabled=false;Physics.SyncTransforms();ReadWorldPaving();tree.position=FitWorld(S(-76,54,0),.85f,2);tree.GetComponent<Collider>().enabled=true;Physics.SyncTransforms();
  var records=new List<string>();foreach(var c in root.GetComponentsInChildren<CapsuleCollider>()){var p=c.transform.position;float radial=Mathf.Pow((p.x+60)/16.7f,2)+Mathf.Pow((p.z+79)/21.7f,2);if(radial<1)throw new Exception("Tree in pond "+c.name);records.Add(c.name+" outside pond "+radial);}
  foreach(var f in root.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("World "))){int intrusions=f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v)).Count(p=>p.y<1&&Mathf.Pow((p.x+60)/16.2f,2)+Mathf.Pow((p.z+79)/21.2f,2)<1);if(intrusions>0)throw new Exception("Understory in pond "+f.name);}
  EditorSceneManager.SaveScene(scene);records.Add("Moved only new midstory 15 from "+previous+" to "+tree.position);File.WriteAllLines(Root+"world-pond-clearance.txt",records);
 }
 public static void BuildWorld(){
  var scene=EditorSceneManager.OpenScene(Main);if(GameObject.Find("MP1 | layered landscape"))throw new Exception("Landscape already integrated; preserve it");Physics.SyncTransforms();ReadWorldPaving();worldCommit.Clear();worldPlacement.Clear();worldPlacement.Add("type,name,x,site_y,shrubs,cover,near_triangles,far_triangles");
  var grove=GameObject.Find("MP1 | processional grove");var sources=grove.GetComponentsInChildren<LODGroup>().Where(g=>g.GetLODs().Length>0&&g.GetLODs()[0].renderers.Any(r=>r&&r.name.StartsWith("Grove_"))).ToArray();if(sources.Length<3)throw new Exception("Approved grove missing");
  var root=new GameObject("MP1 | layered landscape");int index=0;
  foreach(var a in new (float x,float y,float scale)[]{(-74,43,.78f),(-87,56,.72f),(-87,84,.86f),(-73,164,.85f),(-75,176,.60f),(76,121,.70f),(75,134,.85f),(75,159,.78f),(69,174,.85f),(-34,220,.85f),(-47,216,.65f),(34,219,.9f),(48,217,.7f),(61,54,.55f),(-76,54,.32f),(68,57,.34f),(-86.8f,70,.30f),(71,143,.38f),(-69,158,.32f),(-41,219,.32f),(41,221,.35f)}){
   var p=FitWorld(S(a.x,a.y,0),.85f,3);var tree=UnityEngine.Object.Instantiate(sources[index%sources.Length].gameObject,root.transform);tree.name="World "+(a.scale>.5f?"shade":"midstory")+" "+(++index);tree.transform.position=p;tree.transform.rotation=Quaternion.Euler(0,index*137.5f,0);tree.transform.localScale=Vector3.one*a.scale;tree.layer=10;
   foreach(var col in tree.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(col);
   var trunk=tree.AddComponent<CapsuleCollider>();trunk.radius=.25f;trunk.height=3;trunk.center=Vector3.up*1.5f;worldPlants.Add((p,.55f));worldPlacement.Add(FormattableString.Invariant($"tree,{tree.name},{p.x},{p.z+148},0,0,4438,0"));
  }
  var leaf=AssetDatabase.LoadAssetAtPath<Material>(GardenDir+"Garden leaf.mat");if(!leaf)throw new Exception("Original garden material missing");
  int seed=63300;foreach(var a in new (string n,float x,float y,float rx,float rz)[]{("welcome west",-72,44,6,4), ("visitor east",69,55,7,6), ("pond outer south",-87,57,1.6f,9), ("pond outer north",-87,85,1.6f,9), ("east rest",73,144,6,13), ("west rest north",-72,165,7,9), ("rear west",-39,220,11,3), ("rear east",39,220,11,3)})WorldDrift(root.transform,a.n,S(a.x,a.y,0),a.rx,a.rz,seed++,leaf);
  foreach(var commit in worldCommit)commit();Physics.SyncTransforms();EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines(Root+"world-planting.csv",worldPlacement);File.WriteAllText(Root+"world-integrated.txt","Eight connected landscape regions; current tree assets shared; original branch/leaf understory. No ritual/layout changes.\n");
 }
}
