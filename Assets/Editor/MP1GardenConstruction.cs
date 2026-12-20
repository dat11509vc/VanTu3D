using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static partial class MP1GardenProduction {
 const string GardenDir="Assets/GableApproach/Garden/",GardenName="MP1 | pond and rest gardens";
 public static void RestoreEastGarden(){
  var main=EditorSceneManager.OpenScene(Main);
  if(main.GetRootGameObjects().Any(g=>g.name==EastShadeEditor.Module))throw new Exception("East garden already present");
  var reference=EditorSceneManager.OpenScene("Assets/EastShadeStudy/MP1Visit.unity",OpenSceneMode.Additive);
  var source=reference.GetRootGameObjects().Single(g=>g.name==EastShadeEditor.Module);
  var garden=UnityEngine.Object.Instantiate(source);garden.name=source.name;SceneManager.MoveGameObjectToScene(garden,main);
  EditorSceneManager.CloseScene(reference,true);
  // Use the current accepted tree LOD geometry, not a historical pre-v48 leaf silhouette.
  var grove=main.GetRootGameObjects().Single(g=>g.name=="MP1 | processional grove");
  foreach(var entry in new[]{("Garden canopy 1",1),("Garden canopy 2",3)}){
   var old=garden.transform.Find(entry.Item1);if(!old)throw new Exception("Missing historical canopy");
   var current=grove.GetComponentsInChildren<LODGroup>().First(g=>g.GetLODs()[0].renderers.Any(r=>r.name.StartsWith("Grove_"+entry.Item2+"_0_")));
   var replacement=UnityEngine.Object.Instantiate(current.gameObject,garden.transform);replacement.name=old.name;replacement.transform.SetPositionAndRotation(old.position,old.rotation);replacement.transform.localScale=old.localScale;
   replacement.layer=10;if(!replacement.GetComponent<Collider>()){var trunk=replacement.AddComponent<CapsuleCollider>();trunk.radius=.24f;trunk.height=3;trunk.center=new Vector3(0,1.5f,0);}
   UnityEngine.Object.DestroyImmediate(old.gameObject);
  }
  Physics.SyncTransforms();EditorSceneManager.SaveScene(main);AssetDatabase.SaveAssets();
  File.WriteAllText(Root+"garden-east-restored.txt","Restored only the existing east shade garden module: 25.74 m2 path/standing area, existing bench, two planting areas and two trees. Current grove meshes retained. No scene overwrite from historical version.\n");
 }
 sealed class Shape {
  public List<Vector3> v=new();public List<Vector2> uv=new();public List<Color> colors=new();public List<int> ix=new();
  public int V(Vector3 p,Vector2 t,Color c){v.Add(p);uv.Add(t);colors.Add(c.linear);return v.Count-1;}
  public void T(int a,int b,int c){ix.Add(a);ix.Add(b);ix.Add(c);}
  public Mesh Mesh(string name){var m=new Mesh{name=name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};m.SetVertices(v);m.SetUVs(0,uv);m.SetColors(colors);m.SetTriangles(ix,0);m.RecalculateNormals();m.RecalculateBounds();var bound=m.bounds;bound.Expand(.08f);m.bounds=bound;m.RecalculateTangents();return m;}
 }
 static System.Random random;
 static float R(float a,float b)=>a+(float)random.NextDouble()*(b-a);
 // Curved folded leaf: three cross-section vertices per row and one tip; no flat alpha cards.
 static void Leaf(Shape mesh,Vector3 start,Vector3 direction,float length,float width,float rise,Color color,int segments){
  var lateral=Vector3.Cross(Vector3.up,direction).normalized;int offset=mesh.v.Count;
  for(int i=0;i<segments;i++){float t=(float)i/segments;float w=width*Mathf.Pow(Mathf.Sin(Mathf.PI*(.04f+.96f*t)),.8f);var center=start+direction*(length*t)+Vector3.up*(rise*Mathf.Sin(t*Mathf.PI*.72f));
   for(int j=-1;j<=1;j++){float fold=j==0?width*.17f*Mathf.Sin(Mathf.PI*t):0;mesh.V(center+lateral*(j*w)+Vector3.up*fold,new Vector2(j*.5f+.5f,t),color*new Color(.74f+.26f*t,.74f+.26f*t,.74f+.26f*t,1));}
   if(i>0)for(int k=0;k<2;k++){int a=offset+(i-1)*3+k,b=a+1,c=offset+i*3+k,d=c+1;mesh.T(a,c,b);mesh.T(b,c,d);}
  }
  int tip=mesh.V(start+direction*length+Vector3.up*(rise*Mathf.Sin(Mathf.PI*.72f)),new Vector2(.5f,1),color);int end=tip-3;mesh.T(end,tip,end+1);mesh.T(end+1,tip,end+2);
 }
 static void Plant(Shape mesh,Vector3 p,float scale,bool broad,int detail,int seed){
  var local=new System.Random(seed);float f()=> (float)local.NextDouble();int count=detail==0?(broad?11:9):(broad?6:5);
  for(int i=0;i<count;i++){float angle=(i*2.399963f+f()*.3f);var d=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
   float length=scale*(broad?.25f+.28f*f():.3f+.42f*f());float width=scale*(broad?.045f+.035f*f():.012f+.017f*f());
   float rise=scale*(broad?.16f+.27f*f():.3f+.38f*f());
   Color color=broad?Color.Lerp(new Color(.20f,.32f,.12f),new Color(.39f,.48f,.19f),f()):Color.Lerp(new Color(.23f,.34f,.13f),new Color(.43f,.49f,.22f),f());
   Leaf(mesh,p+Vector3.up*(broad?.045f*(i%4):.025f),d,length,width,rise,color,detail==0?4:2);
  }
 }
 static MeshRenderer PlaceMesh(Transform parent,string name,Shape shape,Material material,bool collider=false){
  var mesh=shape.Mesh(name);string path=GardenDir+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing)throw new Exception("Preserve existing garden asset "+path);AssetDatabase.CreateAsset(mesh,path);
  var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=collider?ShadowCastingMode.On:ShadowCastingMode.Off;
  if(collider){g.layer=10;g.AddComponent<MeshCollider>().sharedMesh=mesh;}return r;
 }
 static void Soil(Shape mesh,float rx,float rz,float phase){
  int center=mesh.V(new Vector3(0,.055f,0),Vector2.zero,Color.white);const int n=48;
  for(int i=0;i<n;i++){float angle=i*2*Mathf.PI/n;float edge=1+.055f*Mathf.Sin(3*angle+phase)+.035f*Mathf.Cos(7*angle-phase);mesh.V(new Vector3(rx*edge*Mathf.Cos(angle),.012f,rz*edge*Mathf.Sin(angle)),new Vector2(rx*Mathf.Cos(angle),rz*Mathf.Sin(angle))*.3f,Color.white);}
  for(int i=0;i<n;i++)mesh.T(center,1+(i+1)%n,1+i);
 }
 static void Rock(Shape mesh,Vector3 center,Vector3 size,float yaw){
  const int rings=5,sides=10;int offset=mesh.v.Count;var rotation=Quaternion.Euler(0,yaw,0);
  for(int j=0;j<=rings;j++){float lat=Mathf.PI*j/rings;for(int i=0;i<sides;i++){float angle=2*Mathf.PI*i/sides;float rough=1+.09f*Mathf.Sin(angle*3+j*1.7f);var p=new Vector3(Mathf.Sin(lat)*Mathf.Cos(angle)*rough,Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(angle)*rough);p=rotation*Vector3.Scale(p,size);mesh.V(center+p,new Vector2(angle/(2*Mathf.PI),lat/Mathf.PI),Color.white);}}
  for(int j=0;j<rings;j++)for(int i=0;i<sides;i++){int a=offset+j*sides+i,b=offset+j*sides+(i+1)%sides,c=a+sides,d=b+sides;if(j>0)mesh.T(a,b,c);if(j<rings-1)mesh.T(b,d,c);}
 }
 static void Bed(Transform parent,string name,Vector3 position,float rx,float rz,int count,bool broad,Material leaf,Material soil,Material stone){
  var group=new GameObject(name);group.transform.SetParent(parent,false);group.transform.position=position;
  var ground=new Shape();Soil(ground,rx,rz,R(0,6));PlaceMesh(group.transform,name+" earth",ground,soil);
  var near=new Shape();var far=new Shape();
  for(int i=0;i<count;i++){float angle=R(0,Mathf.PI*2),radius=Mathf.Sqrt(R(0,.83f));var p=new Vector3(rx*radius*Mathf.Cos(angle),.025f,rz*radius*Mathf.Sin(angle));float scale=R(.65f,1.3f);int seed=random.Next();Plant(near,p,scale,broad,0,seed);Plant(far,p,scale,broad,1,seed);}
  var n=PlaceMesh(group.transform,name+" foliage near",near,leaf);var f=PlaceMesh(group.transform,name+" foliage far",far,leaf);
  var lod=group.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.12f,new Renderer[]{n}),new LOD(.025f,new Renderer[]{f})});lod.RecalculateBounds();lod.size=3;lod.fadeMode=LODFadeMode.None;
  // A small group of weathered stones anchors selected beds; convex rocks have matching physics.
  if(count>=30){var rocks=new Shape();Rock(rocks,new Vector3(-rx*.40f,.17f,rz*.12f),new Vector3(.48f,.28f,.34f),R(0,180));Rock(rocks,new Vector3(-rx*.40f+.48f,.10f,rz*.12f+.22f),new Vector3(.30f,.19f,.27f),R(0,180));PlaceMesh(group.transform,name+" stone group",rocks,stone,true);}
 }
 public static void IntegrateGardens(){
  var scene=EditorSceneManager.OpenScene(Main);if(GameObject.Find(GardenName))throw new Exception("Garden already integrated");
  if(!AssetDatabase.IsValidFolder(GardenDir.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/GableApproach","Garden");
  var shader=Shader.Find("VanTu/Garden foliage");if(!shader)throw new Exception("Garden shader missing");
  var leaf=new Material(shader){name="Garden leaf muted green"};AssetDatabase.CreateAsset(leaf,GardenDir+"Garden leaf.mat");
  var soil=AssetDatabase.LoadAssetAtPath<Material>("Assets/ApproachGrove/Soil.mat");var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/R36/Ashlar.mat");if(!soil||!stone)throw new Exception("Original materials missing");
  var root=new GameObject(GardenName);random=new System.Random(71163);
  // Irregular planting islands leave continuous existing paths and clear bank viewing intervals.
  foreach(var b in new (string,float,float,float,float,int,bool)[]{
   ("Pond south low reeds",-62,44.3f,4.4f,1.35f,54,false),
   ("Pond southwest broad leaves",-73.8f,50.2f,2.5f,1.25f,34,true),
   ("Pond west low reeds",-77.4f,63,1.15f,3.1f,38,false),
   ("Pond west broad leaves",-77.4f,77,1.1f,2.6f,30,true),
   ("Pond east south leaves",-45.7f,56,.8f,2.0f,32,true),
   ("Pond east north reeds",-45.8f,82.8f,.75f,1.8f,30,false),
   ("Pond north west leaves",-69.5f,91.1f,2.0f,.9f,28,true),
   ("Rest terrace west planting",-64.8f,136.5f,1.85f,.85f,30,true),
   ("Rest terrace east planting",-54.6f,139.8f,1.3f,.7f,24,false),
   ("Rest west canopy understory",-69.0f,143.0f,1.15f,1.6f,28,true)})
    Bed(root.transform,b.Item1,S(b.Item2,b.Item3,0),b.Item4,b.Item5,b.Item6,b.Item7,leaf,soil,stone);
  var west=root.transform.Find("Rest terrace west planting");west.position=S(-68.75f,138.75f,0);west.localScale=new Vector3(.75f,.75f,.45f);
  var east=root.transform.Find("Rest terrace east planting");east.position=S(-55.75f,139,0);east.localScale=new Vector3(.65f,.75f,.55f);
  Physics.SyncTransforms();EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  var meshes=root.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh).ToArray();
  File.WriteAllText(Root+"garden-integrated.json",JsonUtility.ToJson(new GardenStats{beds=10,plants=328,renderers=root.GetComponentsInChildren<Renderer>().Length,meshTriangles=meshes.Sum(m=>m.triangles.Length/3),colliders=root.GetComponentsInChildren<Collider>().Length},true));
 }
 [Serializable] class GardenStats{public int beds,plants,renderers,meshTriangles,colliders;}
}
