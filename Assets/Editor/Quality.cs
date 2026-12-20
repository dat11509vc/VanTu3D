using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
public static partial class ContinuityEditor {
 static int[] Bits(Data d,int i)=>new[]{d.v[i].x,d.v[i].y,d.v[i].z,d.n[i].x,d.n[i].y,d.n[i].z,d.t[i].x,d.t[i].y,d.t[i].z,d.t[i].w,d.uv[i].x,d.uv[i].y}.Select(BitConverter.SingleToInt32Bits).ToArray();
 public static void Quality(){
  var paths=File.ReadAllLines(Path.Combine(Root,"Reports/swap-paths.txt"));var data=paths.Select(p=>Read(AssetDatabase.LoadAssetAtPath<Mesh>(p))).ToArray();var oldW=data[0];var oldH=data[1];var newW=data[2];var newH=data[3];
  var removed=File.ReadAllLines(Path.Combine(Root,"Reports/replaced-faces.csv")).Skip(1).Select(x=>int.Parse(x.Split(',')[0])).ToHashSet();int pos=0;
  for(int tri=0;tri<oldW.ix.Length/3;tri++){if(removed.Contains(tri))continue;for(int j=0;j<3;j++){if(!Bits(oldW,oldW.ix[tri*3+j]).SequenceEqual(Bits(newW,newW.ix[pos++])))throw new Exception("retained wood attributes");}}
  if(pos!=newW.ix.Length)throw new Exception("wood face count");
  for(int j=0;j<oldH.ix.Length;j++)if(!Bits(oldH,oldH.ix[j]).SequenceEqual(Bits(newH,newH.ix[j])))throw new Exception("retained honey attributes");
  var rows=new List<string>{"bay,y,Y,new_triangles,old_min_x,new_min_x,old_max_x,new_max_x,old_min_height,new_min_height,old_max_height,new_max_height,old_min_site_y,new_min_site_y,old_max_site_y,new_max_site_y"};
  float minDot=1,minNormal=1,minTangent=1;double minArea=double.PositiveInfinity,minUV=double.PositiveInfinity;
  foreach(int bay in Bays)foreach(var(y,Y) in new[]{(166.27f,170.13f),(170.27f,173.13f)}){
   var before=new List<Vector3>();var after=new List<Vector3>();int triangles=0;
   for(int i=0;i<oldW.ix.Length;i+=3)if(Enumerable.Range(0,3).All(j=>InPanel(oldW.v[oldW.ix[i+j]],bay,y,Y)))before.AddRange(Enumerable.Range(0,3).Select(j=>oldW.v[oldW.ix[i+j]]));
   for(int i=oldH.ix.Length;i<newH.ix.Length;i+=3)if(Enumerable.Range(0,3).All(j=>InPanel(newH.v[newH.ix[i+j]],bay,y,Y))){triangles++;var verts=Enumerable.Range(0,3).Select(j=>newH.v[newH.ix[i+j]]).ToArray();after.AddRange(verts);var cross=Vector3.Cross(verts[1]-verts[0],verts[2]-verts[0]);minArea=Math.Min(minArea,cross.magnitude*.5);
    var st=Enumerable.Range(0,3).Select(j=>newH.uv[newH.ix[i+j]]).ToArray();var u=st[1]-st[0];var v=st[2]-st[0];minUV=Math.Min(minUV,Math.Abs((double)u.x*v.y-(double)u.y*v.x)*.5);
    foreach(int id in Enumerable.Range(0,3).Select(j=>newH.ix[i+j])){var n=newH.n[id];var t=newH.t[id];minNormal=Mathf.Min(minNormal,n.magnitude);minTangent=Mathf.Min(minTangent,new Vector3(t.x,t.y,t.z).magnitude);minDot=Mathf.Min(minDot,Vector3.Dot(cross.normalized,n));if(Bits(newH,id).Length!=12||!float.IsFinite(newH.v[id].sqrMagnitude+n.sqrMagnitude+t.sqrMagnitude+newH.uv[id].sqrMagnitude))throw new Exception("nonfinite");}
   }
   // Direct extrema avoid order-dependent rounding from repeated Bounds.Encapsulate centre/extents conversions.
   var bMin=new Vector3(before.Min(p=>p.x),before.Min(p=>p.y),before.Min(p=>p.z));var bMax=new Vector3(before.Max(p=>p.x),before.Max(p=>p.y),before.Max(p=>p.z));
   var aMin=new Vector3(after.Min(p=>p.x),after.Min(p=>p.y),after.Min(p=>p.z));var aMax=new Vector3(after.Max(p=>p.x),after.Max(p=>p.y),after.Max(p=>p.z));
   if(!bMin.Equals(aMin)||!bMax.Equals(aMax))throw new Exception("stock extrema changed "+bay+" "+y+" "+bMin.ToString("R")+" "+aMin.ToString("R")+" "+bMax.ToString("R")+" "+aMax.ToString("R"));
   rows.Add(FormattableString.Invariant($"{bay},{y},{Y},{triangles},{bMin.x},{aMin.x},{bMax.x},{aMax.x},{bMin.y},{aMin.y},{bMax.y},{aMax.y},{bMin.z+148},{aMin.z+148},{bMax.z+148},{aMax.z+148}"));
  }
  if(minDot<.999f||minNormal<.99f||minTangent<.99f||minArea<1e-8||minUV<1e-10)throw new Exception("new surfaces");
  File.WriteAllLines(Path.Combine(Root,"Reports/stock-bounds-qa.csv"),rows);File.WriteAllText(Path.Combine(Root,"Reports/quality.json"),$"{{\"retained_wood_triangles_exact\":{newW.ix.Length/3},\"retained_honey_triangles_exact\":{oldH.ix.Length/3},\"minimum_winding_normal_dot\":{minDot.ToString("R",System.Globalization.CultureInfo.InvariantCulture)},\"minimum_face_area\":{minArea.ToString("R",System.Globalization.CultureInfo.InvariantCulture)},\"minimum_uv_area\":{minUV.ToString("R",System.Globalization.CultureInfo.InvariantCulture)},\"bounds_float32_exact\":true,\"scope\":\"Eight replacement soffit solids; inherited joints not certified.\"}}");EditorApplication.Exit(0);
 }
}
