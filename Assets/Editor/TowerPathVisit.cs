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
[InitializeOnLoad] public static class TowerPathVisit {
 const string Key="tower.path.visit";static IEnumerator task;static int frame;static double end;
 static TowerPathVisit(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene(TowerPathEditor.Main);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{
 if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+180;}
 if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}
 catch(Exception ex){Debug.LogException(ex);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 public static void Photo(Camera cam,string name,bool portrait){int w=portrait?540:960,h=portrait?960:540;var rt=RenderTexture.GetTemporary(w,h,24);cam.targetTexture=rt;cam.aspect=(float)w/h;cam.fieldOfView=portrait?58:55;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);var prev=RenderTexture.active;RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Path.Combine(TowerPathEditor.Root,"Views",name+(portrait?"-P":"-L")+".png"),im.EncodeToPNG());RenderTexture.active=prev;cam.targetTexture=null;UnityEngine.Object.Destroy(im);RenderTexture.ReleaseTemporary(rt);}
 public static Vector2 Centre(float t)=>new(-48+8*t*t*t*(10+t*(-15+6*t)),158+18*t);
 public static Vector2 Seam(float q){float f=28+9*q;int i=Mathf.Min(36,(int)f);Vector2 Edge(float t){float dx=240*t*t*(1-t)*(1-t),len=Mathf.Sqrt(dx*dx+324);return Centre(t)+new Vector2(-1.17f*18/len,1.17f*dx/len);}return Vector2.Lerp(Edge(i/72f),Edge((i+1)/72f),f-i);}
 public static Vector2 Branch(float u)=>Vector2.Lerp(Seam(.5f),new(-49.7f,170.2f),u);
 public static List<Vector2> Route(){var v=new List<Vector2>{new(-48,158)};for(int j=4;j<=32;j+=4)v.Add(Centre(j/72f));v.Add(Centre(32.5f/72));v.Add(Seam(.5f));for(int j=1;j<=8;j++)v.Add(Branch(j/8f));v.AddRange(new[]{new Vector2(-50.45f,170.2f),new(-50.45f,169.45f),new(-57.55f,169.45f),new(-57.55f,176.55f),new(-50.45f,176.55f),new(-50.45f,170.2f)});return v;}
 static IEnumerator Go(UXApp app){
 for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
 foreach(var x in app.actor.GetComponentsInChildren<Renderer>())x.enabled=false;
 var road=GameObject.Find(TowerPathEditor.Module);var tower=GameObject.Find("B | provisional tower footprint and envelope");
 var cam=new GameObject("Approach eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
 UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;
 var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;var west=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();west.visitor=cam.transform;
 var cameraRows=new List<string>{"id,x,site_y,eye,west_bound"};
 foreach(var (id,eye,aim) in new[]{("gallery",S(-48,154,1.80f),S(-54,173,5.3f)),("join",S(-44.5f,165.8f),S(-54,173,4.4f)),("ring",S(-50.45f,169.45f),S(-54,173,6)),("return",S(-57.55f,176.55f),S(-45,164,3)),("court",S(30,120),S(0,182,15))}){
 cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);double settle=EditorApplication.timeSinceStartup+2;while(EditorApplication.timeSinceStartup<settle)yield return null;if(id!="court")while(!west.Bound)yield return null;
 foreach(bool present in new[]{false,true}){road.SetActive(present);foreach(bool port in new[]{false,true})Photo(cam,id+(present?"-paved":"-grass"),port);}road.SetActive(true);cameraRows.Add(FormattableString.Invariant($"{id},{eye.x},{eye.z+148},{eye.y},{west.Bound}"));}
 File.WriteAllLines(Path.Combine(TowerPathEditor.Root,"Reports/cameras.csv"),cameraRows);
 var motor=app.Motor;var actor=app.actor;var route=Route();var rows=new List<string>{"direction,station,x,site_y,foot,metres"};var sampled=new List<string>{"direction,tick,x,site_y,foot,top,surface"};
 foreach(bool reverse in new[]{false,true}){
 var points=reverse?route.AsEnumerable().Reverse().ToList():route;actor.enabled=false;actor.transform.position=S(points[0].x,points[0].y,.2f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();for(int i=0;i<40;i++)motor.Tick(1f/60);float length=0;int sample=0;
 for(int j=1;j<points.Count;j++){
 int ticks=0;while(ticks++<2000){var p=actor.transform.position;var delta=points[j]-new Vector2(p.x,p.z+148);if(delta.magnitude<.025f)break;motor.SetIntent(delta.normalized*Mathf.Min(.8f,delta.magnitude*8),0);motor.Tick(1f/60);var q=actor.transform.position;length+=new Vector2(q.x-p.x,q.z-p.z).magnitude;
 var hit=Physics.RaycastAll(q+Vector3.up,Vector3.down,2).Where(h=>h.collider!=actor).OrderBy(h=>h.distance).FirstOrDefault();sampled.Add(FormattableString.Invariant($"{reverse},{sample++},{q.x:F5},{q.z+148:F5},{q.y:F5},{hit.point.y:F5},{(hit.collider?hit.collider.name:"none")}"));if(ticks%80==0)yield return null;
 }if(ticks>=2000)throw new Exception("stopped "+reverse+" "+j+" "+actor.transform.position);var pos=actor.transform.position;rows.Add(FormattableString.Invariant($"{reverse},{j},{pos.x:F5},{pos.z+148:F5},{pos.y:F5},{length:F5}"));}
 }
 // Check both sides of the branch and shared seam with vertical probes.
 var probe=new List<string>{"u,q,x,site_y,height,surface"};for(int i=0;i<=20;i++)foreach(float q in new[]{.1f,.5f,.9f}){float u=i/20f;var xy=Vector2.Lerp(Seam(q),new(-49.7f,169.2f+2*q),u);var hit=Physics.RaycastAll(S(xy.x,xy.y,2),Vector3.down,4).Where(h=>h.collider!=actor).OrderBy(h=>h.distance).FirstOrDefault();probe.Add(FormattableString.Invariant($"{u:F2},{q:F2},{xy.x:F5},{xy.y:F5},{hit.point.y:F6},{(hit.collider?hit.collider.name:"none")}"));}
 File.WriteAllLines(Path.Combine(TowerPathEditor.Root,"Reports/walk.csv"),rows);File.WriteAllLines(Path.Combine(TowerPathEditor.Root,"Reports/surface-route.csv"),sampled);File.WriteAllLines(Path.Combine(TowerPathEditor.Root,"Reports/branch-probes.csv"),probe);
 }
}
