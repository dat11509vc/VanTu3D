using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;

public static partial class MP1HallCompletion {
 const string Art="Assets/GableApproach/HallCompletion/";
 const string DoorRoot="MP1 | completed inner secondary doors", FootRoot="MP1 | completed outer post seats";
 static T SaveNew<T>(T obj,string name) where T:UnityEngine.Object {
  string path=Art+name+".asset";if(AssetDatabase.LoadMainAssetAtPath(path))throw new Exception("Preserve existing asset "+path);
  AssetDatabase.CreateAsset(obj,path);return obj;
 }
 class Builder {
  public readonly List<Vector3> v=new();public readonly List<Vector2> uv=new();public readonly List<int> ix=new();
  public void Face(Vector3[] p,bool vertical,float phase){
   int start=v.Count;v.AddRange(p);
   foreach(var q in p)uv.Add(vertical?new Vector2(q.x/.65f+phase,q.y/3.4f):new Vector2(q.y/.65f+phase,q.x/3.4f));
   for(int i=1;i<p.Length-1;i++)ix.AddRange(new[]{start,start+i,start+i+1});
  }
  public void Board(float x0,float x1,float y0,float y1,float z0,float z1,float bevel,bool vertical,float phase=0){
   var a=new[]{new Vector3(x0,y0,z0),new Vector3(x1,y0,z0),new Vector3(x1,y1,z0),new Vector3(x0,y1,z0)};
   var b=a.Select(q=>new Vector3(q.x,q.y,z1-bevel)).ToArray();
   var c=new[]{new Vector3(x0+bevel,y0+bevel,z1),new Vector3(x1-bevel,y0+bevel,z1),new Vector3(x1-bevel,y1-bevel,z1),new Vector3(x0+bevel,y1-bevel,z1)};
   Face(a.Reverse().ToArray(),vertical,phase);Face(c,vertical,phase);
   for(int i=0;i<4;i++){int j=(i+1)%4;Face(new[]{a[i],a[j],b[j],b[i]},vertical,phase);Face(new[]{b[i],b[j],c[j],c[i]},vertical,phase);}
  }
  public Mesh Mesh(string name){var m=new Mesh{name=name,vertices=v.ToArray(),uv=uv.ToArray(),triangles=ix.ToArray()};m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;}
 }
 static GameObject Surface(GameObject root,Mesh mesh,Material material,string name){
  var o=new GameObject(name);o.transform.SetParent(root.transform,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=material;return o;
 }
 static void EnsureDoorSideWinding(){
  foreach(string name in new[]{"Doors Heartwood","Doors Rail"}){
   var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+name+".asset");if(!mesh)throw new Exception("Missing integrated door mesh");var t=mesh.triangles;var v=mesh.vertices;
   if(Vector3.Cross(v[t[13]]-v[t[12]],v[t[14]]-v[t[12]]).y<0)continue;
   if(t.Length%60!=0)throw new Exception("Unexpected board topology");
   for(int board=0;board<t.Length;board+=60)for(int i=board+12;i<board+60;i+=3){int temp=t[i+1];t[i+1]=t[i+2];t[i+2]=temp;}
   mesh.triangles=t;mesh.RecalculateNormals();mesh.RecalculateTangents();EditorUtility.SetDirty(mesh);
  }AssetDatabase.SaveAssets();
 }
 public static void Finish(){
  var scene=EditorSceneManager.OpenScene(Scene);var parent=GameObject.Find(DoorRoot);
  if(!parent||parent.transform.Find("Closed leaf rebates"))throw new Exception("Unexpected rebate state");
  var b=new Builder();
  foreach(float x in new[]{-21f,-14f,14f,21f}){
   bool outer=Mathf.Abs(x)>20;float width=outer?3.70f:4.02f,lo=3.77f,hi=lo+(outer?4.85f:5.13f),z=outer?25.415f:24.935f;
   for(int i=1;i<4;i++){float joint=x-width/2+i*width/4;b.Board(joint-.035f,joint+.035f,lo,hi,z-.018f,z+.002f,.002f,true);}
  }
  Surface(parent,SaveNew(b.Mesh("Closed leaf rebates"),"Closed leaf rebates"),AssetDatabase.LoadAssetAtPath<Material>(Art+"Inner front Heartwood.asset"),"Closed leaf rebates");
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
  File.AppendAllText(Root+"hall-integration.txt","finish=12 concealed rebated joint strips close light leaks between closed leaves. No collider or traversable surface change.\n");
  Start("finish");
 }
 public static void CompleteWallFooting(){
  var scene=EditorSceneManager.OpenScene(Scene);var parent=GameObject.Find(DoorRoot);
  if(!parent||parent.transform.Find("Inner front wall footing"))throw new Exception("Unexpected footing state");
  var b=new Builder();
  foreach(int sign in new[]{-1,1})foreach(var segment in new[]{(9.2f,11.865f),(16.135f,19.025f),(22.975f,23.695f)}){
   float a=sign>0?segment.Item1:-segment.Item2,z=sign>0?segment.Item2:-segment.Item1;
   for(int course=0;course<2;course++){
    var cuts=new List<float>{a};float offset=course==0?1.15f:.57f;
    for(float x=a+offset;x<z-.20f;x+=1.15f)cuts.Add(x);cuts.Add(z);
    for(int i=0;i<cuts.Count-1;i++)b.Board(cuts[i]+.005f,cuts[i+1]-.005f,3.605f+course*.425f,4.020f+course*.425f,25.405f,25.505f,.007f,false);
   }
   b.Board(a,z,4.452f,4.525f,25.405f,25.523f,.012f,false);
   var o=new GameObject("Inner wall footing contact "+sign+" "+segment.Item1);o.transform.SetParent(parent.transform,false);o.layer=10;o.transform.position=new Vector3((a+z)/2,4.065f,25.464f);o.AddComponent<BoxCollider>().size=new Vector3(z-a,.92f,.118f);
  }
  var mesh=b.Mesh("Inner front wall footing");mesh.uv=mesh.vertices.Select(p=>new Vector2(p.x/2.4f,p.y/2.4f)).ToArray();mesh.RecalculateTangents();
  var mat=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/GableWalkLab/Stone.mat")){name="Inner front wall stone"};mat.SetFloat("_LocalField",0);mat.SetTexture("_Incident",Texture2D.whiteTexture);
  Surface(parent,SaveNew(mesh,mesh.name),SaveNew(mat,mat.name),mesh.name);
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);File.AppendAllText(Root+"hall-integration.txt","wall_footing=6 returns, 12.55 m total, two jointed courses and cap to 4.525 m, meets HG1 inner stone face at x=+-23.695; six matching contact boxes.\n");Start("base");
 }
 static Mesh ShiftFoot(Mesh input,string name){
  using var read=MeshUtility.AcquireReadOnlyMeshData(input);var d=read[0];
  using var p=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var n=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);using var uv=new NativeArray<Vector2>(d.vertexCount,Allocator.Temp);
  d.GetVertices(p);d.GetNormals(n);d.GetUVs(0,uv);var v=p.ToArray();for(int i=0;i<v.Length;i++)v[i].x+=Mathf.Sign(v[i].x)*7;
  using var indices=new NativeArray<int>(d.GetSubMesh(0).indexCount,Allocator.Temp);d.GetIndices(indices,0,true);
  var result=new Mesh{name=name,vertices=v,normals=n.ToArray(),uv=uv.ToArray(),triangles=indices.ToArray()};result.RecalculateTangents();result.RecalculateBounds();return result;
 }
 static Mesh RetainOuterStone(MeshFilter owner,out int removed){
  var source=owner.sharedMesh;using var snap=MeshUtility.AcquireReadOnlyMeshData(source);var d=snap[0];using var v=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);d.GetVertices(v);
  var kept=new List<int[]>();removed=0;
  for(int sub=0;sub<d.subMeshCount;sub++){
   using var indices=new NativeArray<int>(d.GetSubMesh(sub).indexCount,Allocator.Temp);d.GetIndices(indices,sub,true);var keep=new List<int>();
   for(int k=0;k<indices.Length;k+=3){
    bool inside=false;
    foreach(float x in new[]{-17.5f,17.5f})foreach(float z in new[]{30.4f,37.6f,45.8f}){
     bool all=true;for(int j=0;j<3;j++){var p=owner.transform.TransformPoint(v[indices[k+j]]);all&=Mathf.Abs(p.x-x)<.74f&&Mathf.Abs(p.z-z)<.74f&&p.y>=3.599f&&p.y<=3.941f;}inside|=all;
    }
    if(inside)removed++;else keep.AddRange(new[]{indices[k],indices[k+1],indices[k+2]});
   }kept.Add(keep.ToArray());
  }
  if(removed!=360)throw new Exception("Unexpected outer foot primitive count "+removed);
  var writable=Mesh.AllocateWritableMeshData(1);var dst=writable[0];dst.SetVertexBufferParams(d.vertexCount,source.GetVertexAttributes());
  for(int s=0;s<source.vertexBufferCount;s++)dst.GetVertexData<byte>(s).CopyFrom(d.GetVertexData<byte>(s));
  dst.SetIndexBufferParams(kept.Sum(k=>k.Length),IndexFormat.UInt32);var output=dst.GetIndexData<uint>();int at=0;
  foreach(var block in kept)foreach(int i in block)output[at++]=(uint)i;
  dst.subMeshCount=kept.Count;at=0;for(int s=0;s<kept.Count;s++){dst.SetSubMesh(s,new SubMeshDescriptor(at,kept[s].Length),MeshUpdateFlags.DontRecalculateBounds);at+=kept[s].Length;}
  var result=new Mesh{name="Hall stone retained around completed outer seats"};Mesh.ApplyAndDisposeWritableMeshData(writable,result);result.bounds=source.bounds;return result;
 }
 public static void Integrate(){
  var scene=EditorSceneManager.OpenScene(Scene);
  if(GameObject.Find(DoorRoot)||GameObject.Find(FootRoot)||Directory.Exists(Art))throw new Exception("Completion already present; do not overwrite");
  var stone=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f=>f.name=="Hall__Stone"&&f.GetComponent<Renderer>().enabled);
  string oldStone=AssetDatabase.GetAssetPath(stone.sharedMesh);
  var retained=RetainOuterStone(stone,out int removed);
  Directory.CreateDirectory(Art);AssetDatabase.Refresh();
  var doorRoot=new GameObject(DoorRoot);var frames=new Builder();var panels=new Builder();
  foreach(float x in new[]{-21f,-14f,14f,21f}){
   bool outer=Mathf.Abs(x)>20;float width=outer?3.70f:4.02f,lo=3.77f,hi=lo+(outer?4.85f:5.13f),back=outer?25.415f:24.935f;
   // Face the interior (+Z), matching the existing four closed leaves and their exterior opening.
   for(int leaf=0;leaf<4;leaf++){
    float a=x-width/2+leaf*width/4+.012f,b=x-width/2+(leaf+1)*width/4-.012f;
    panels.Board(a,b,lo,hi,back,back+.045f,.007f,true,leaf*.37f);
    frames.Board(a,a+.085f,lo,hi,back+.04f,back+.12f,.009f,true,leaf*.37f);
    frames.Board(b-.085f,b,lo,hi,back+.04f,back+.12f,.009f,true,leaf*.37f);
    float middle=lo+1.62f,upper=hi-.36f;
    foreach(float h in new[]{lo+.055f,middle,upper})frames.Board(a+.085f,b-.085f,h,h+.115f,back+.04f,back+.12f,.009f,false,leaf*.37f);
    foreach(var range in new[]{(lo+.205f,middle-.035f),(middle+.15f,upper-.035f)}){
     // Raised panel has a real sloping edge into the recessed field.
     panels.Board(a+.12f,b-.12f,range.Item1,range.Item2,back+.045f,back+.081f,.028f,true,leaf*.37f+.1f);
    }
   }
   foreach(float edge in new[]{x-width/2-.125f,x+width/2})frames.Board(edge,edge+.125f,lo-.08f,hi+.16f,back-.02f,back+.145f,.012f,true);
   frames.Board(x-width/2,x+width/2,hi,hi+.16f,back-.02f,back+.145f,.012f,false);
   frames.Board(x-width/2,x+width/2,lo-.08f,lo,back-.02f,back+.145f,.012f,false);
   float latch=lo+1.48f;
   foreach(float edge in new[]{x-.60f,x+.49f})frames.Board(edge,edge+.11f,latch-.12f,latch+.22f,back+.12f,back+.205f,.008f,true);
   frames.Board(x-.78f,x+.78f,latch,latch+.095f,back+.20f,back+.27f,.010f,false);
   var contact=new GameObject("Closed inner leaf contact "+x);contact.transform.SetParent(doorRoot.transform,false);contact.layer=10;
   contact.transform.position=new Vector3(x,(hi+lo)/2,back+.125f);contact.AddComponent<BoxCollider>().size=new Vector3(width+.25f,hi-lo+.16f,.29f);
  }
  foreach(var pair in new[]{("Heartwood",panels), ("Rail",frames)}){
   var mat=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/GableWalkLab/"+pair.Item1+".mat")){name="Inner front "+pair.Item1};
   // Reuse the approved wood, but do not misapply the gable's baked atlas to the front wall.
   mat.SetFloat("_LocalField",0);mat.SetTexture("_Incident",Texture2D.whiteTexture);
   var mesh=SaveNew(pair.Item2.Mesh("Four inner doors "+pair.Item1),"Doors "+pair.Item1);
   Surface(doorRoot,mesh,SaveNew(mat,mat.name),mesh.name);
  }
  var footRoot=new GameObject(FootRoot);var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/StoneCourt/Trim.mat");
  var near=SaveNew(ShiftFoot(AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PostArtLab/SP1 Foot.asset"),"Outer stone seats near"),"Outer seats near");
  var far=SaveNew(ShiftFoot(AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PostArtLab/SP1 FootFar.asset"),"Outer stone seats far"),"Outer seats far");
  var close=Surface(footRoot,near,material,"Outer seats near");var distant=Surface(footRoot,far,material,"Outer seats far");
  // Same authored SP1 profile, bearing at 3.94 m; collision uses the simpler continuous profile.
  var collision=new GameObject("Outer seat profile contacts");collision.transform.SetParent(footRoot.transform,false);collision.layer=10;collision.AddComponent<MeshCollider>().sharedMesh=far;
  var lod=footRoot.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.36f,new[]{close.GetComponent<Renderer>()}),new LOD(0,new[]{distant.GetComponent<Renderer>()})});lod.localReferencePoint=new Vector3(0,3.77f,37.6f);lod.size=39.5f;
  stone.sharedMesh=SaveNew(retained,"Retained hall stone");
  File.WriteAllText(Root+"hall-integration.txt",$"main_scene={Scene}\nold_stone_mesh={oldStone}\nnew_stone_mesh={AssetDatabase.GetAssetPath(stone.sharedMesh)}\nremoved_primitive_triangles={removed}\ndoor_leaves=16\nouter_seats=6\nrollback=Remove roots '{DoorRoot}' and '{FootRoot}', restore Hall__Stone MeshFilter to old_stone_mesh. Existing assets never overwritten.\nart_status=OWNER_REVIEW_REQUIRED\n");
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
 }
}
