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
[InitializeOnLoad] public static class LeafSurvey {
 const string Key="leaf-survey";static IEnumerator task;static int frame;static double end;
 public static string Root=>Environment.GetEnvironmentVariable("VT_LEAF_DISTANCE");
 static LeafSurvey(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene(HorizonEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
 try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+160;}
 if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}
 catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 public static void Photo(Camera cam,string name,bool portrait){int w=portrait?540:960,h=portrait?960:540;cam.aspect=(float)w/h;cam.fieldOfView=portrait?58:55;
 var rt=RenderTexture.GetTemporary(w,h,24);cam.targetTexture=rt;var prev=RenderTexture.active;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;
 var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Path.Combine(Root,"Views",name+(portrait?"-P":"-L")+".png"),im.EncodeToPNG());RenderTexture.active=prev;cam.targetTexture=null;UnityEngine.Object.Destroy(im);RenderTexture.ReleaseTemporary(rt);}
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static IEnumerator Go(UXApp app){
 for(int j=0;j<20;j++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
 foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
 var c=new GameObject("plant eye").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
 UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;
 var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
 var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=c.transform;
 var rows=new List<string>{"station,object,scene,triangles,bounds_distance,enabled"};
 Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
 foreach(var s in new[]{("east12",S(-31,62),S(-48,63,.4f)),("east6",S(-37,62),S(-48,63,.4f)),("bank",S(-44,62),S(-48,63,.4f)),("west12",S(-88,69),S(-72,70,.4f)),("grove",S(-30,86),S(-31,115,4)),("garden",S(38,104),S(51,105,2))}){
 c.transform.position=s.Item2;c.transform.LookAt(s.Item3);course.Inspect(s.Item2);double t=EditorApplication.timeSinceStartup+2;while(EditorApplication.timeSinceStartup<t)yield return null;
 if(s.Item1!="grove"&&s.Item1!="garden")while(!pond.Bound)yield return null;
 var near=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(x=>x.gameObject.scene.name=="LotusDetail").ToArray();
 foreach(var r in pond.distant.Concat(near))rows.Add(FormattableString.Invariant($"{s.Item1},{r.name},{r.gameObject.scene.name},{r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3},{Mathf.Sqrt(r.bounds.SqrDistance(s.Item2)):F4},{r.enabled}"));
 if(s.Item1=="grove"){
 var groups=UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);foreach(int level in new[]{0,1}){foreach(var g in groups)if(g.name.StartsWith("Canopy"))g.ForceLOD(level);foreach(bool port in new[]{false,true})Photo(c,s.Item1+"-"+level,port);}foreach(var g in groups)g.ForceLOD(-1);
 }else if(s.Item1=="garden"){Photo(c,"garden",false);Photo(c,"garden",true);}
 else{pond.enabled=false;foreach(bool high in new[]{false,true}){foreach(var r in pond.distant)r.enabled=!high;foreach(var r in near)r.enabled=high;foreach(var r in pond.reflected)r.enabled=true;foreach(bool port in new[]{false,true})Photo(c,s.Item1+(high?"-high":"-far"),port);}pond.enabled=true;}
 }
 var inv=new List<string>{"group,level,threshold,renderer,triangles"};foreach(var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)){int i=0;foreach(var l in g.GetLODs()){foreach(var r in l.renderers){var m=r.GetComponent<MeshFilter>()?.sharedMesh;inv.Add($"{g.name},{i},{l.screenRelativeTransitionHeight},{r.name},{(m?m.GetIndexCount(0)/3:0)}");}i++;}}
 File.WriteAllLines(Path.Combine(Root,"Reports/survey.csv"),rows);File.WriteAllLines(Path.Combine(Root,"Reports/lods.csv"),inv);
 }
}
