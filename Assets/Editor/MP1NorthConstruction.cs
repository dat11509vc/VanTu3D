using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1GardenProduction {
 static void MapQuad(Shape shape,float u,float v,float U,float V,float depth){int n=shape.v.Count;foreach(var p in new[]{new Vector2(u,v),new Vector2(u,V),new Vector2(U,V),new Vector2(U,v)})shape.V(MP1MapReader.Surface(p,depth),p,Color.white);shape.T(n,n+1,n+2);shape.T(n,n+2,n+3);}
 static void MapArea(Shape s,float x,float y,float X,float Y,float d){var a=MP1MapReader.Plan(x,y);var b=MP1MapReader.Plan(X,Y);MapQuad(s,Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y),d);}
 static void MapLine(Shape s,Vector2 a,Vector2 b,float width,float d){var p=MP1MapReader.Plan(a.x,a.y);var q=MP1MapReader.Plan(b.x,b.y);var n=new Vector2(-(q-p).y,(q-p).x).normalized*width/2;int k=s.v.Count;foreach(var uv in new[]{p-n,p+n,q+n,q-n})s.V(MP1MapReader.Surface(uv,d),uv,Color.white);s.T(k,k+1,k+2);s.T(k,k+2,k+3);}
 static void MapDisk(Shape s,Vector2 uv,float radius,float depth){int c=s.V(MP1MapReader.Surface(uv,depth),uv,Color.white);for(int i=0;i<20;i++){float angle=i*Mathf.PI/10;var p=uv+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;s.V(MP1MapReader.Surface(p,depth),p,Color.white);}for(int i=0;i<20;i++)s.T(c,c+1+(i+1)%20,c+1+i);}
 public static void BuildNorthAndMap(){
  var scene=EditorSceneManager.OpenScene(Main);const string name="MP1 | north garden continuation";if(GameObject.Find(name))throw new Exception("North continuation already exists");Physics.SyncTransforms();ReadWorldPaving();worldCommit.Clear();worldPlacement.Clear();worldPlacement.Add("type,name,x,site_y,shrubs,cover,near_triangles,far_triangles");
  var root=new GameObject(name);var grove=GameObject.Find("MP1 | processional grove");var sources=grove.GetComponentsInChildren<LODGroup>().Where(g=>g.GetLODs().Length>0&&g.GetLODs()[0].renderers.Any(r=>r&&r.name.StartsWith("Grove_"))).ToArray();int i=0;
  foreach(var p in new[]{new Vector3(-66,.65f,216),new Vector3(-76,.65f,228),new Vector3(66,.7f,216),new Vector3(76,.65f,229)}){
   var position=FitWorld(S(p.x,p.z,0),1,3);var tree=UnityEngine.Object.Instantiate(sources[(i*3)%sources.Length].gameObject,root.transform);tree.name="North shade "+(++i);tree.transform.SetPositionAndRotation(position,Quaternion.Euler(0,35+i*121,0));tree.transform.localScale=Vector3.one*p.y;tree.layer=10;foreach(var c in tree.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);var trunk=tree.AddComponent<CapsuleCollider>();trunk.radius=.25f;trunk.height=3;trunk.center=Vector3.up*1.5f;worldPlants.Add((position,.6f));worldPlacement.Add(FormattableString.Invariant($"tree,{tree.name},{position.x},{position.z+148},0,0,0,0"));
  }
  var leaf=AssetDatabase.LoadAssetAtPath<Material>(GardenDir+"Garden leaf.mat");int seed=64410;
  foreach(var z in new (string n,float x,float y,float rx,float rz)[]{("northwest rear",-65,214,9,3.5f),("northeast rear",65,214,9,3.5f),("northwest edge",-76,228,5,4),("northeast edge",76,229,5,4)})WorldDrift(root.transform,z.n,S(z.x,z.y,0),z.rx,z.rz,seed++,leaf,10,36);
  // Complete the existing physical atlas, using approved built footprints only.
  var map=new GameObject("WP1 | atlas information");map.transform.SetParent(root.transform,false);var ink=new Shape();var route=new Shape();var ivory=new Shape();
  foreach(var b in new (float x,float y,float X,float Y)[]{(-13,224,13,234),(-76,190,-52,204),(55,192,79,204),(-50,100,-46,158),(46,100,50,158),(-68,140,-57,149),(53,140,64,148),(52,20,74,32)})MapArea(ink,b.x,b.y,b.X,b.Y,.029f);
  foreach(int sign in new[]{-1,1}){
   MapLine(ink,new Vector2(sign*40,136),new Vector2(sign*40,198),.011f,.029f);MapLine(ink,new Vector2(sign*40,198),new Vector2(sign*15,213),.011f,.029f);MapLine(ink,new Vector2(sign*15,213),new Vector2(sign*9,224),.011f,.029f);
  }
  MapArea(ink,-15,204,15,210,.029f);
  for(int p=0;p<JourneyPlaces.All.Length;p++){if(!JourneyPlaces.All[p].published||!JourneyPlaces.All[p].mapMarker)continue;var place=JourneyPlaces.All[p].position;var uv=MP1MapReader.Plan(place.x,place.z+148);MapDisk(ivory,uv,.039f,.040f);MapDisk(route,uv,.033f,.043f);MapQuad(ivory,uv.x-.0045f,uv.y-.019f,uv.x+.0045f,uv.y+.008f,.046f);MapDisk(ivory,uv+new Vector2(0,.020f),.005f,.046f);}
  var inkMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/WelcomeStudy/MapInk.mat");var routeMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/WelcomeStudy/MapRoute.mat");var ivoryMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/WelcomeStudy/MapIvory.mat");if(!inkMat||!routeMat||!ivoryMat)throw new Exception("Atlas materials missing");
  foreach(var commit in worldCommit)commit();
  var rr=new Renderer[]{PlaceMesh(map.transform,"North atlas footprints",ink,inkMat),PlaceMesh(map.transform,"North atlas info rings",route,routeMat),PlaceMesh(map.transform,"North atlas info letters",ivory,ivoryMat)};var lod=map.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.08f,rr)});lod.RecalculateBounds();
  var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(app.GetComponent<MP1MapReader>())throw new Exception("Map reader already installed");app.gameObject.AddComponent<MP1MapReader>().app=app;
  Physics.SyncTransforms();EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines(Root+"north-map-planting.csv",worldPlacement);
 }
}
