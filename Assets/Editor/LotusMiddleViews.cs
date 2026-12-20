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
[InitializeOnLoad] public static class LotusMiddleViews {
 const string Key="lotus.middle.views";static IEnumerator task;static int frame;static double end;
 static LotusMiddleViews(){EditorApplication.update+=Tick;}
 public static void Run(){LotusMiddleEditor.ConfigureTest();EditorSceneManager.OpenScene(LotusMiddleEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Done(int code){LotusMiddleEditor.RestoreTest();SessionState.EraseBool(Key);EditorApplication.Exit(code);}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+180;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext())Done(0);}catch(Exception e){Debug.LogException(e);Done(5);}}
 public static void Photo(Camera cam,string name,bool port){int w=port?540:960,h=port?960:540;cam.aspect=(float)w/h;cam.fieldOfView=port?58:55;var rt=RenderTexture.GetTemporary(w,h,24);cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);var old=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Path.Combine(LotusMiddleEditor.Root,"Views",name+(port?"-P":"-L")+".png"),im.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;UnityEngine.Object.Destroy(im);RenderTexture.ReleaseTemporary(rt);}
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static IEnumerator Go(UXApp app){
 for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
 var cam=new GameObject("lotus eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
 var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
 Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
 var rows=new List<string>{"station,mode,name,enabled,mesh,triangles,distance"};var stations=new[]{("east12",S(-31,62),S(-48,63,.4f)),("east8",S(-37,62),S(-48,63,.4f)),("east5",S(-40,62),S(-48,63,.4f)),("bank",S(-44,62),S(-48,63,.4f)),("water",S(-44.2f,62,1.10f),S(-48,63,.6f)),("west",S(-77,69),S(-69,70,.4f)),("north",S(-61,92),S(-58,83,.4f))};
 foreach(var (id,eye,aim) in stations){
 cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);while(!pond.Bound)yield return null;
 var band=UnityEngine.Object.FindAnyObjectByType<LotusMiddleBand>();if(!band)throw new Exception("Wrong additive detail loaded");double settle=EditorApplication.timeSinceStartup+1.3;while(EditorApplication.timeSinceStartup<settle)yield return null;
 foreach(bool reference in new[]{true,false}){
 band.referenceOnly=reference;band.Evaluate(eye);string stage=reference?"original":"middle";
 foreach(var ren in pond.distant.Concat(band.targets.Select(x=>x.GetComponent<MeshRenderer>()))){var mesh=ren.GetComponent<MeshFilter>().sharedMesh;rows.Add(FormattableString.Invariant($"{id},{stage},{ren.name},{ren.enabled},{mesh.name},{mesh.GetIndexCount(0)/3},{Mathf.Sqrt(ren.bounds.SqrDistance(eye)):F5}"));}
 Photo(cam,id+"-"+stage,false);Photo(cam,id+"-"+stage,true);
 }
 }
 File.WriteAllLines(Path.Combine(LotusMiddleEditor.Root,"Reports/stations.csv"),rows);
 }
}
