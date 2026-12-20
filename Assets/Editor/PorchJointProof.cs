using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad]public static class PorchJointProof {
 public const string Root=PorchJointSurvey.Root,Dir="Assets/PorchJointStudy/",Main=Dir+"MP1Visit.unity",Base="Assets/EaveResponseStudy/MP1Visit.unity";
 const string Key="porch.joint.proof";static IEnumerator task;static int frame;static double end;
 static PorchJointProof(){EditorApplication.update+=Tick;}
 static MeshFilter Target()=>GameObject.Find("R35 exterior").GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Facade__Redwood"&&f.GetComponent<MeshRenderer>().enabled);
 public static void Run(){if(!File.Exists(Main))Prepare();EditorSceneManager.OpenScene(Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Prepare(){Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var sc=EditorSceneManager.OpenScene(Base);var f=Target();var d=PlinthContinuityEditor.Load(Root+"/Models/Facade__Redwood-UV.bin");
  var m=new Mesh{name="Corner beam grain along member",indexFormat=IndexFormat.UInt16,vertices=d.v,normals=d.n,tangents=d.t,uv=d.uv,subMeshCount=d.ix.Length};for(int i=0;i<d.ix.Length;i++)m.SetTriangles(d.ix[i],i);m.RecalculateBounds();m.UploadMeshData(true);AssetDatabase.CreateAsset(m,Dir+"BeamGrain.asset");f.sharedMesh=m;EditorSceneManager.SaveScene(sc,Main,true);AssetDatabase.SaveAssets();
  var back=PlinthContinuityEditor.Read(m);PlinthContinuityEditor.Write(back,Root+"/Reports/readback.bin");
 }
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+240;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static Vector3 S(float x,float y,float h)=>new(x,h,y-148);
 static void Snap(Camera cam,string key,bool p){int w=p?540:960,h=p?960:540;cam.aspect=(float)w/h;cam.fieldOfView=p?58:55;var rt=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Root+"/Views/"+key+(p?"-P":"-L")+".png",im.EncodeToPNG());UnityEngine.Object.Destroy(im);cam.targetTexture=null;RenderTexture.active=prior;RenderTexture.ReleaseTemporary(rt);}
 static IEnumerator Go(UXApp app){for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var cam=new GameObject("Corner beam review").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=cam.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var f=Target();var candidate=f.sharedMesh;var old=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/R31/Facade__Redwood.asset");if(!old)throw new Exception("source mesh missing");
  var eyes=new List<string>{"station,x,site_y,height,target_x,target_site_y,target_height"};
  foreach(var(id,eye,aim)in new[]{("front-edge",S(21,165,5.265f),S(21,166.2f,12.1f)),("return-edge",S(26,168,5.265f),S(24.5f,168.5f,12.1f)),("along-east",S(24,168.5f,5.265f),S(-1,169.5f,9.7f)),("court",S(23,140,1.65f),S(0,178,12))}){
   cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
   foreach(bool revised in new[]{false,true}){f.sharedMesh=revised?candidate:old;Snap(cam,id+(revised?"-new":"-old"),false);Snap(cam,id+(revised?"-new":"-old"),true);}
   eyes.Add(FormattableString.Invariant($"{id},{eye.x},{eye.z+148},{eye.y},{aim.x},{aim.z+148},{aim.y}"));
  }File.WriteAllLines(Root+"/Reports/eyes.csv",eyes);
 }
}
