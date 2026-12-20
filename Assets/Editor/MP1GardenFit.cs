using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static partial class MP1GardenProduction {
 struct PavedTriangle {
  public Vector2 a,b,c;public Rect bounds;
  static float Cross(Vector2 x,Vector2 y)=>x.x*y.y-x.y*y.x;
  public bool Contains(Vector2 p){if(!bounds.Contains(p))return false;float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);return (u>=0&&v>=0&&w>=0)||(u<=0&&v<=0&&w<=0);}
 }
 public static void FitAndReview(){
  var scene=EditorSceneManager.OpenScene(Main);var root=GameObject.Find(GardenName);var triangles=new List<PavedTriangle>();
  foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f.name=="Walks__Paving"||f.name=="West stepped entry and bell terrace")){
   using var data=MeshUtility.AcquireReadOnlyMeshData(f.sharedMesh);var d=data[0];using var v=new Unity.Collections.NativeArray<Vector3>(d.vertexCount,Unity.Collections.Allocator.Temp);d.GetVertices(v);
   for(int sub=0;sub<d.subMeshCount;sub++){using var ix=new Unity.Collections.NativeArray<int>(d.GetSubMesh(sub).indexCount,Unity.Collections.Allocator.Temp);d.GetIndices(ix,sub,true);
    for(int k=0;k<ix.Length;k+=3){var aa=f.transform.TransformPoint(v[ix[k]]);var bb=f.transform.TransformPoint(v[ix[k+1]]);var cc=f.transform.TransformPoint(v[ix[k+2]]);if(Mathf.Max(aa.y,Mathf.Max(bb.y,cc.y))>1||Mathf.Abs(Vector3.Cross(bb-aa,cc-aa).y)<.00001f)continue;
     Vector2 a=new Vector2(aa.x,aa.z),b=new Vector2(bb.x,bb.z),c=new Vector2(cc.x,cc.z);triangles.Add(new PavedTriangle{a=a,b=b,c=c,bounds=Rect.MinMaxRect(Mathf.Min(a.x,Mathf.Min(b.x,c.x)),Mathf.Min(a.y,Mathf.Min(b.y,c.y)),Mathf.Max(a.x,Mathf.Max(b.x,c.x)),Mathf.Max(a.y,Mathf.Max(b.y,c.y)))});
    }
   }
  }
  if(triangles.Count<10)throw new Exception("Missing pavement geometry");var occupied=new List<Rect>();var records=new List<string>{"bed,x,site_y,footprint_width,footprint_depth,paved_samples"};
  foreach(string name in new[]{"Rest terrace west planting","Rest terrace east planting"}){
   var group=root.transform.Find(name);var bounds=group.GetComponentsInChildren<Renderer>().First().bounds;foreach(var r in group.GetComponentsInChildren<Renderer>())bounds.Encapsulate(r.bounds);
   var offset=bounds.center-group.position;float rx=bounds.extents.x+.22f,rz=bounds.extents.z+.22f;float best=float.MaxValue;Vector3 chosen=group.position;Rect selected=default;int checkedCount=0;
   for(float x=-70;x<=-54;x+=.25f)for(float y=134;y<=144;y+=.25f){var candidate=new Vector3(x,0,y-148);float score=(candidate-group.position).sqrMagnitude;if(score>=best)continue;var rect=new Rect(x+offset.x-rx,y-148+offset.z-rz,2*rx,2*rz);if(occupied.Any(r=>r.Overlaps(rect)))continue;bool clear=true;
    for(float xx=rect.xMin;xx<=rect.xMax+.001f&&clear;xx+=.12f)for(float zz=rect.yMin;zz<=rect.yMax+.001f;zz+=.12f){checkedCount++;if(triangles.Any(t=>t.Contains(new Vector2(xx,zz)))){clear=false;break;}}
    if(clear){best=score;chosen=candidate;selected=rect;}
   }
   if(best==float.MaxValue)throw new Exception("No clear planting footprint for "+name);group.position=chosen;occupied.Add(selected);
   records.Add(FormattableString.Invariant($"{name},{chosen.x},{chosen.z+148},{selected.width},{selected.height},0"));
  }
  File.WriteAllLines(Root+"garden-west-paving-fit.csv",records);Physics.SyncTransforms();EditorSceneManager.SaveScene(scene);Begin("placed");
 }
}
