using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

// Read-only scene experiment. Material copies exist only in Play Mode.
[InitializeOnLoad] public static class PlinthCornerReview {
 const string Key="plinth.corner.review";
 static readonly string Root="D:/SOURCE/VanTu3D/Docs/Programme/PlinthCorner";
 static IEnumerator job; static int frame; static double deadline;
 static PlinthCornerReview(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/PorchContinuity/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try {if(job==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;job=Review(app);deadline=EditorApplication.timeSinceStartup+180;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Review timeout");if(!job.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}
  }catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static Vector3 S(float x,float y,float h)=>new(x,h,y-148);
 static void Photo(Camera cam,string name,bool portrait){int w=portrait?540:960,h=portrait?960:540;cam.aspect=(float)w/h;cam.fieldOfView=portrait?58:55;
  var rt=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;cam.targetTexture=rt;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Root,"Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);RenderTexture.active=prior;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
 static IEnumerator Review(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var cam=new GameObject("Read only stone review").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;
  var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var shots=new[]{("corner",S(33,160,1.65f),S(28,166,3.3f)),("along-east",S(31,170,1.65f),S(28,185,3.1f)),("west",S(-33,160,1.65f),S(-28,166,3.3f)),("rear",S(33,202,1.65f),S(28,200,3.3f))};
  var report=new List<string>{"station,mode,eye_x,site_y,eye_z,aim_x,aim_site_y,aim_z,detail_loaded"};
  foreach(var(id,eye,aim) in shots){cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<45;i++)yield return null;while(stone.Busy)yield return null;
   var originals=stone.surfaces.Select(s=>s.target.sharedMaterials).ToArray();
   foreach(string mode in new[]{"current","no-relief","diffuse"}){
    var copies=new List<Material>();for(int i=0;i<stone.surfaces.Length;i++){
     var mats=originals[i].Select(m=>{if(mode=="current")return m;var c=new Material(m);copies.Add(c);c.SetFloat("_BumpScale",0);c.SetTexture("_Mineral",Texture2D.grayTexture);if(mode=="diffuse"){c.SetTexture("_BaseMap",Texture2D.whiteTexture);c.SetColor("_BaseColor",new Color(.55f,.55f,.55f,1));c.SetFloat("_Smoothness",0);c.SetFloat("_Metallic",0);}return c;}).ToArray();stone.surfaces[i].target.sharedMaterials=mats;
    }
    Photo(cam,id+"-"+mode,false);if(id=="corner")Photo(cam,id+"-"+mode,true);
    report.Add(FormattableString.Invariant($"{id},{mode},{eye.x},{eye.z+148},{eye.y},{aim.x},{aim.z+148},{aim.y},{stone.Detailed}"));
    for(int i=0;i<stone.surfaces.Length;i++)stone.surfaces[i].target.sharedMaterials=originals[i];foreach(var m in copies)UnityEngine.Object.Destroy(m);
   }
  }
  File.WriteAllLines(Path.Combine(Root,"Reports/cameras.csv"),report);
  ExportCorner(stone);
 }
 public static void Audit(){EditorSceneManager.OpenScene("Assets/PorchContinuity/MP1Visit.unity");ExportCorner(UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>());EditorApplication.Exit(0);}
 static void ExportCorner(StoneFinishStream stone){
  // Export actual source mesh faces around SE corner; no mesh modification.
  var faces=new List<string>{"object,mesh,submesh,face,vertex,world_x,world_y,world_z,normal_x,normal_y,normal_z,u,v"};
  foreach(var s in stone.surfaces){var mf=s.target.GetComponent<MeshFilter>();var mesh=mf.sharedMesh;
   using var snap=MeshUtility.AcquireReadOnlyMeshData(mesh);var d=snap[0];using var v=new Unity.Collections.NativeArray<Vector3>(d.vertexCount,Unity.Collections.Allocator.Temp);using var n=new Unity.Collections.NativeArray<Vector3>(d.vertexCount,Unity.Collections.Allocator.Temp);using var uv=new Unity.Collections.NativeArray<Vector2>(d.vertexCount,Unity.Collections.Allocator.Temp);d.GetVertices(v);d.GetNormals(n);d.GetUVs(0,uv);
   for(int k=0;k<mesh.subMeshCount;k++){using var ix=new Unity.Collections.NativeArray<int>(d.GetSubMesh(k).indexCount,Unity.Collections.Allocator.Temp);d.GetIndices(ix,k,true);
    for(int j=0;j<ix.Length;j+=3){var p=Enumerable.Range(0,3).Select(a=>mf.transform.TransformPoint(v[ix[j+a]])).ToArray();
     if(p.Max(a=>a.x)<27||p.Min(a=>a.x)>29||p.Max(a=>a.z)<15||p.Min(a=>a.z)>17||p.Max(a=>a.y)<2.5f||p.Min(a=>a.y)>3.8f)continue;
     for(int a=0;a<3;a++){int z=ix[j+a];var q=p[a];var nn=mf.transform.TransformDirection(n[z]);faces.Add(FormattableString.Invariant($"{mf.name},{AssetDatabase.GetAssetPath(mesh)},{k},{j/3},{z},{q.x:R},{q.y:R},{q.z:R},{nn.x:R},{nn.y:R},{nn.z:R},{uv[z].x:R},{uv[z].y:R}"));}
    }
   }
  }File.WriteAllLines(Path.Combine(Root,"Reports/corner-faces.csv"),faces);
 }
}
