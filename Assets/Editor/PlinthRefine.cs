using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using Unity.Collections;using VanTu.UX00R02B;
public static partial class PlinthReview {
 static Mesh Refined(MeshFilter filter,List<string> audit,List<string> components){
  var src=filter.sharedMesh;using var snap=MeshUtility.AcquireReadOnlyMeshData(src);var data=snap[0];
  using var positions=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);using var normals=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);using var texcoords=new NativeArray<Vector2>(data.vertexCount,Allocator.Temp);
  data.GetVertices(positions);data.GetNormals(normals);data.GetUVs(0,texcoords);
  var old=positions.ToArray();var next=old.ToArray();var normal=normals.ToArray();var uv=texcoords.ToArray();var originalUV=uv.ToArray();var world=old.Select(filter.transform.TransformPoint).ToArray();
  var subs=new List<int[]>();var role=new int[old.Length];var parent=Enumerable.Range(0,old.Length).ToArray();
  int Find(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
  void Join(int a,int b){parent[Find(a)]=Find(b);}
  var same=new Dictionary<Vector3,int>();for(int i=0;i<old.Length;i++){if(same.TryGetValue(world[i],out int j))Join(i,j);else same.Add(world[i],i);}
  for(int s=0;s<data.subMeshCount;s++){using var a=new NativeArray<int>(data.GetSubMesh(s).indexCount,Allocator.Temp);data.GetIndices(a,s,true);var ix=a.ToArray();subs.Add(ix);for(int j=0;j<ix.Length;j+=3){Join(ix[j],ix[j+1]);Join(ix[j],ix[j+2]);role[ix[j]]=role[ix[j+1]]=role[ix[j+2]]=s;}}
  var groups=Enumerable.Range(0,old.Length).GroupBy(Find).Select(g=>g.ToArray()).ToArray();var affected=new HashSet<int>();int count=0;float minArea=float.PositiveInfinity,minUV=float.PositiveInfinity,maxBoundError=0,maxPlaneViolation=0;int badEdges=0;
  var mats=filter.GetComponent<MeshRenderer>().sharedMaterials;
  foreach(var ids in groups){
   var box=new Bounds(world[ids[0]],Vector3.zero);foreach(int i in ids)box.Encapsulate(world[i]);
   int axis=box.size.x<box.size.z?0:2;
   if(Mathf.Abs(box.size.y-.92f)>.0001f||Mathf.Abs(box.size[axis]-.064f)>.0001f)continue;
   int along=axis==0?2:0;float sign=axis==0?(box.center.x>0?1:-1):(box.center.z>34?1:-1);float back=sign>0?box.min[axis]:box.max[axis];float depth=box.size[axis];
   if(box.size[along]<.10f)throw new Exception("Stone too narrow");
   int rear=0,middle=0,front=0;count++;
   foreach(int i in ids){
    var p=world[i];float d=(p[axis]-back)*sign;
    if(Mathf.Abs(d)<.00002f)rear++;
    else if(Mathf.Abs(d-depth*.63f)<.00002f){p[axis]=back+sign*(depth-.008f);middle++;}
    else if(Mathf.Abs(d-depth)<.00002f){
     if(Mathf.Abs(Mathf.Min(p[along]-box.min[along],box.max[along]-p[along])-.025f)>.00002f||Mathf.Abs(Mathf.Min(p.y-box.min.y,box.max.y-p.y)-.025f)>.00002f)throw new Exception("Front corner does not match nominal bevel");
     p[along]+=p[along]<box.center[along]?-.017f:.017f;p.y+=p.y<box.center.y?-.017f:.017f;front++;
    }else throw new Exception("Unexpected stone ring "+d);
    var delta=p-world[i];next[i]=filter.transform.InverseTransformPoint(p);affected.Add(i);
    bool face=mats[role[i]].name.EndsWith("Face");
    var n=filter.transform.TransformDirection(normal[i]);
    if(face)uv[i]+=new Vector2(delta[along]/box.size[along]*.494f,delta.y/box.size.y*.49f);
    else if(Mathf.Abs(n.y)>.70f)uv[i]+=new Vector2(delta.x,delta.z)/2.8f;
    else uv[i]+=new Vector2(Mathf.Abs(n.x)>Mathf.Abs(n.z)?delta.z:delta.x,delta.y)/2.8f;
   }
   if(rear==0||middle==0||front==0)throw new Exception("Missing nominal ring");
   var revised=new Bounds(filter.transform.TransformPoint(next[ids[0]]),Vector3.zero);foreach(int i in ids)revised.Encapsulate(filter.transform.TransformPoint(next[i]));
   float error=Mathf.Max((revised.min-box.min).magnitude,(revised.max-box.max).magnitude);maxBoundError=Mathf.Max(maxBoundError,error);if(error>.00001f)throw new Exception("Stone envelope changed");
   components.Add(FormattableString.Invariant($"{filter.name},{count},{box.center.x},{box.center.y},{box.center.z},{box.size.x},{box.size.y},{box.size.z},{rear},{middle},{front},{error}"));
   var idset=new HashSet<int>(ids);var welded=new Dictionary<Vector3,int>();int WI(int i){var p=next[i];if(!welded.TryGetValue(p,out int id)){id=welded.Count;welded.Add(p,id);}return id;}
   var edges=new Dictionary<(int,int),(int count,int direction)>();
   foreach(var ix in subs)for(int j=0;j<ix.Length;j+=3){
    int ia=ix[j],ib=ix[j+1],ic=ix[j+2];if(!idset.Contains(ia))continue;
    var a=next[ia];var cross=Vector3.Cross(next[ib]-a,next[ic]-a);float area=cross.magnitude*.5f;minArea=Mathf.Min(minArea,area);if(area<1e-9f)throw new Exception("Degenerate triangle");
    var du=uv[ib]-uv[ia];var dv=uv[ic]-uv[ia];float ua=Mathf.Abs(du.x*dv.y-du.y*dv.x)*.5f;minUV=Mathf.Min(minUV,ua);if(ua<1e-11f)throw new Exception("Collapsed UV");
    var nn=cross.normalized;foreach(int k in ids){float violation=Vector3.Dot(nn,next[k]-a);maxPlaneViolation=Mathf.Max(maxPlaneViolation,violation);if(violation>.00006f)throw new Exception("Nonconvex or reversed face");}
    int[] faceIDs={WI(ia),WI(ib),WI(ic)};for(int k=0;k<3;k++){int u=faceIDs[k],v=faceIDs[(k+1)%3];var key=(Math.Min(u,v),Math.Max(u,v));edges.TryGetValue(key,out var e);e.count++;e.direction+=u<v?1:-1;edges[key]=e;}
   }
   badEdges+=edges.Values.Count(e=>e.count!=2||e.direction!=0);
  }
  if(count<50||badEdges!=0)throw new Exception("Component topology count="+count+" badEdges="+badEdges);
  if(src.GetVertexAttributes().Any(a=>a.attribute!=VertexAttribute.Position&&a.attribute!=VertexAttribute.Normal&&a.attribute!=VertexAttribute.Tangent&&a.attribute!=VertexAttribute.TexCoord0))throw new Exception("Unexpected vertex stream");
  var mesh=new Mesh{name=src.name+" | 8mm stone edge",indexFormat=src.indexFormat};mesh.vertices=next;mesh.uv=uv;mesh.subMeshCount=subs.Count;for(int s=0;s<subs.Count;s++)mesh.SetTriangles(subs[s],s);mesh.RecalculateNormals();
  var computed=mesh.normals;for(int i=0;i<computed.Length;i++)if(!affected.Contains(i))computed[i]=normal[i];mesh.normals=computed;mesh.RecalculateTangents();mesh.RecalculateBounds();
  if(mesh.tangents.Any(t=>!float.IsFinite(t.x+t.y+t.z+t.w)))throw new Exception("Nonfinite tangent");
  // Non-target component positions, normals, UV and tangents remain byte-for-byte.
  using var oldT=new NativeArray<Vector4>(data.vertexCount,Allocator.Temp);data.GetTangents(oldT);var tangents=mesh.tangents;for(int i=0;i<tangents.Length;i++)if(!affected.Contains(i))tangents[i]=oldT[i];mesh.tangents=tangents;
  audit.Add(FormattableString.Invariant($"{filter.name},{count},{affected.Count},{minArea},{minUV},{badEdges},{maxPlaneViolation},{maxBoundError}"));
  return mesh;
 }
 static IEnumerator RefineGo(UXApp app){
  bool portrait=SessionState.GetBool(Key+".portrait",false);string suffix=portrait?"-P":"";
  for(int i=0;i<20;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var c=new GameObject("Plinth edge comparison").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var targets=stone.surfaces.Where(s=>s.target.name.StartsWith("Stonework_")).Select(s=>s.target.GetComponent<MeshFilter>()).ToArray();var originals=targets.Select(t=>t.sharedMesh).ToArray();
  var audit=new List<string>{"renderer,stone_components,affected_vertices,min_triangle_area,min_uv_area,invalid_welded_edges,max_convex_plane_error,max_envelope_error"};var components=new List<string>{"renderer,component,cx,cy,cz,sx,sy,sz,rear_vertices,middle_vertices,front_vertices,envelope_error"};var refined=targets.Select(t=>Refined(t,audit,components)).ToArray();
  if(portrait){if(!File.ReadAllLines(Root+"Reports/plinth-refine-geometry.csv").SequenceEqual(audit)||!File.ReadAllLines(Root+"Reports/plinth-refine-components.csv").SequenceEqual(components))throw new Exception("Rebuild geometry differs from landscape proof");}
  else {File.WriteAllLines(Root+"Reports/plinth-refine-geometry.csv",audit);File.WriteAllLines(Root+"Reports/plinth-refine-components.csv",components);}
  bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;var rows=new List<string>{"camera,mode,sha256,detailed"};
  try{
   foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("court",new(0,1.65f,-40),new(0,14,34)),("southwest",new(-42,1.65f,-2),new(-8,11,34)),("close",new(-32,1.65f,35),new(-27.8f,1.78f,27))}){
    c.transform.position=eye;c.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
    foreach(string mode in new[]{"baseline","edge8","restored"}){
     for(int i=0;i<targets.Length;i++)targets[i].sharedMesh=mode=="edge8"?refined[i]:originals[i];
     rows.Add($"{id},{mode},{Shot(c,"refine-"+id+"-"+mode+suffix,portrait)},{stone.Detailed}");File.WriteAllLines(Root+"Reports/plinth-refine"+suffix+".csv",rows);
    }
   }
  }finally{for(int i=0;i<targets.Length;i++){targets[i].sharedMesh=originals[i];UnityEngine.Object.Destroy(refined[i]);}ShaderUtil.allowAsyncCompilation=async;UnityEngine.Object.Destroy(c.gameObject);}
 }
}
