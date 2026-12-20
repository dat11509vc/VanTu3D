using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad] public static class EaveLightCapture {
 public const string Root="D:/SOURCE/VanTu3D/Docs/Programme/EaveLight",Base="Assets/PlinthContinuity/MP1Visit.unity";
 const string Key="eave.light.capture";static IEnumerator task;static int frame;static double end;
 static EaveLightCapture(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene(Base);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Capture(app);end=EditorApplication.timeSinceStartup+240;}if(EditorApplication.timeSinceStartup>end)throw new Exception("capture timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static float Height(PlinthContinuityEditor.Data d,float x,float z,int sub){float best=float.NegativeInfinity;var ids=d.ix[sub];for(int i=0;i<ids.Length;i+=3){var a=d.v[ids[i]];var b=d.v[ids[i+1]];var c=d.v[ids[i+2]];double ax=b.x-a.x,az=b.z-a.z,bx=c.x-a.x,bz=c.z-a.z,det=ax*bz-az*bx;if(Math.Abs(det)<1e-12)continue;double px=x-a.x,pz=z-a.z,u=(px*bz-pz*bx)/det,v=(ax*pz-az*px)/det;if(u< -1e-7||v< -1e-7||u+v>1.0000001)continue;best=Mathf.Max(best,(float)(a.y+u*(b.y-a.y)+v*(c.y-a.y)));}return best;}
 static IEnumerator Capture(UXApp app){for(int i=0;i<20;i++)yield return null;var pipeline=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=pipeline;foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var c=new GameObject("Eave HDR capture").AddComponent<Camera>();c.CopyFrom(app.view);c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;c.enabled=false;c.allowHDR=true;c.fieldOfView=90;c.aspect=1;c.nearClipPlane=.025f;c.GetUniversalAdditionalCameraData().renderPostProcessing=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var root=GameObject.Find("R35 exterior");var tiers=new[]{"Low","Mid","Top"}.Select(k=>root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Roof"+k+"__Tile"&&f.GetComponent<MeshRenderer>().enabled)).ToArray();var data=tiers.Select(f=>{if(f.transform.localToWorldMatrix!=Matrix4x4.identity)throw new Exception("roof transform");return PlinthContinuityEditor.Read(f.sharedMesh);}).ToArray();
  var names=new[]{"lower","middle","upper"};var hw=new[]{30.1f,21.64f,13.9f};var hy=new[]{20.1f,15.14f,8.4f};var raw=File.ReadAllText(Root+"/Reports/capture-location.txt").Trim();
  var poses=new List<string>{"probe,tier,side,x,y,z,ceiling,below,gap,inset"};var rows=new List<string>{"probe,face,x,y,z,rx,ry,rz,ux,uy,uz,fx,fy,fz"};
  for(int t=0;t<3;t++)for(int side=0;side<4;side++){
   float h=0,below=0,inside=0;Vector3 pos=Vector3.zero;bool placed=false;
   foreach(float inset in new[]{1.5f,.8f,.3f}){float x=side==1?hw[t]-inset:side==3?-hw[t]+inset:0,z=side==0?34-hy[t]+inset:side==2?34+hy[t]-inset:34;h=Height(data[t],x,z,1);below=t==0?3.63f:Height(data[t-1],x,z,0);if(!float.IsFinite(h)||!float.IsFinite(below)||h-below<1.0f)continue;pos=new(x,h-.55f,z);inside=inset;placed=true;break;}
   if(!placed)throw new Exception("No valid roof gap "+t+"/"+side);
   string name=names[t]+"-"+new[]{"south","east","north","west"}[side];c.transform.position=pos;courses.Inspect(pos);for(int j=0;j<35;j++)yield return null;while(stone.Busy)yield return null;
   poses.Add(FormattableString.Invariant($"{name},{t},{side},{pos.x:R},{pos.y:R},{pos.z:R},{h:R},{below:R},{(h-below):R},{inside:R}"));
   int face=0;foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
    c.transform.rotation=Quaternion.LookRotation(d,Mathf.Abs(d.y)>.9f?Vector3.forward:Vector3.up);var right=c.transform.right;var up=c.transform.up;var f=c.transform.forward;rows.Add(FormattableString.Invariant($"{name},{face},{pos.x:R},{pos.y:R},{pos.z:R},{right.x:R},{right.y:R},{right.z:R},{up.x:R},{up.y:R},{up.z:R},{f.x:R},{f.y:R},{f.z:R}"));
    var rt=new RenderTexture(128,128,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);rt.Create();c.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);var prior=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(128,128,TextureFormat.RGBAHalf,false,true);tex.ReadPixels(new Rect(0,0,128,128),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(raw,name+"-"+face+".half"),tex.GetRawTextureData());face++;RenderTexture.active=prior;c.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(tex);yield return null;
   }
  }
  File.WriteAllLines(Root+"/Reports/probes.csv",rows);File.WriteAllLines(Root+"/Reports/positions.csv",poses);
  File.WriteAllText(Root+"/Reports/capture-settings.txt",$"HDR linear RGBAHalf 128x128; near=.025; post=false; same camera sky; baseline scene={Base}; sun={RenderSettings.sun.intensity}; ambient={RenderSettings.ambientLight}; world phase frozen; capture from existing material state, no iterative rebake");
 }
}
