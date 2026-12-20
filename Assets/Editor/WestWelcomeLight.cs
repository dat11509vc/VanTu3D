using System;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEditor;
using VanTu.UX00R02B;

public static partial class WestWelcomeEditor {
 [Serializable] class Field{public float gain;}
 static T Store<T>(T obj) where T:UnityEngine.Object{
  string path=Dir+obj.name+".asset";var old=AssetDatabase.LoadAssetAtPath<T>(path);
  if(!old){AssetDatabase.CreateAsset(obj,path);return obj;}
  EditorUtility.CopySerialized(obj,old);UnityEngine.Object.DestroyImmediate(obj);return old;
 }
 static void ReadingLamp(GameObject porch){
  var mapField=new Texture2D(132,98,TextureFormat.RGBA32,false,true){name="WP1 desk indirect",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  mapField.LoadRawTextureData(File.ReadAllBytes(Path.Combine(Root,"Models/desk.rgba")));mapField.Apply(false,true);mapField=Store(mapField);
  float gain=JsonUtility.FromJson<Field>(File.ReadAllText(Path.Combine(Root,"Reports/desk-light.json"))).gain;
  foreach(var filter in porch.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("WP1__Map"))){
   using var read=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);var data=read[0];using var positions=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);using var normals=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
   data.GetVertices(positions);data.GetNormals(normals);var uv=new Vector2[positions.Length];
   for(int i=0;i<positions.Length;i++){
    var q=filter.transform.TransformPoint(positions[i]);float y=q.z+148;
    if(q.x> -45){uv[i]=new(.5f/132,.5f);continue;}
    float u=Mathf.Clamp01((y-25.52f)/1.77f);float v=Mathf.Clamp01((-.53f*(q.x+55.09f)+.848f*(q.y-1.55f))/((.53f*.53f+.848f*.848f)*1.30f));
    uv[i]=new((3.5f+u*127)/132,(1.5f+v*95)/98);
   }
   using var ix=new NativeArray<int>(data.GetSubMesh(0).indexCount,Allocator.Temp);data.GetIndices(ix,0);
   var mesh=new Mesh{name=filter.name+" lit",vertices=positions.ToArray(),normals=normals.ToArray(),uv=uv,triangles=ix.ToArray()};mesh.RecalculateBounds();filter.sharedMesh=Store(mesh);
   var rr=filter.GetComponent<MeshRenderer>();var mat=new Material(rr.sharedMaterial){name=filter.name+" irradiance"};mat.SetTexture("_EmissionMap",mapField);
   var pigment=mat.GetColor("_BaseColor").linear;mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new Color(gain*pigment.r,gain*pigment.g,gain*pigment.b,1));mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;mat.EnableKeyword("_EMISSION");rr.sharedMaterial=Store(mat);
  }
  var wood=GameObject.Find("WP1__Deepwood").GetComponent<MeshRenderer>().sharedMaterial;
  var finish=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="WP1 lens"};finish.SetColor("_BaseColor",new Color(.81f,.77f,.68f));finish.SetFloat("_Smoothness",.28f);finish=Store(finish);
  void Piece(string name,float x,float X,float y,float Y,float z,float Z,Material mat){
   var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());o.transform.SetParent(porch.transform,false);
   o.transform.position=new((x+X)/2,(z+Z)/2,(y+Y)/2-148);o.transform.localScale=new(X-x,Z-z,Y-y);o.GetComponent<MeshRenderer>().sharedMaterial=mat;
  }
  Piece("WP1 desk light rail",-55.41f,-55.18f,25.50f,27.31f,2.84f,2.94f,wood);
  Piece("WP1 inset optic",-55.39f,-55.245f,25.61f,27.2f,2.832f,2.84f,finish);
  Piece("WP1 desk light lip",-55.22f,-55.18f,25.50f,27.31f,2.79f,2.84f,wood);
  var reader=porch.AddComponent<WelcomeMapView>();reader.app=UnityEngine.Object.FindAnyObjectByType<UXApp>();
 }
}
