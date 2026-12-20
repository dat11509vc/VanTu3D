using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
using VanTu.MP1;

[InitializeOnLoad] public static partial class MP1HallCompletion {
 const string Scene="Assets/GableApproach/MP1Visit.unity", Root="D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/", Key="mp1.hall.completion";
 static IEnumerator task; static int frame; static double deadline;
 static MP1HallCompletion(){EditorApplication.update+=Tick;}
 public static void Before()=>Start("before");
 public static void After(){EnsureDoorSideWinding();Start("after");}
 public static void Measure(){
  EditorSceneManager.OpenScene(Scene);Physics.SyncTransforms();
  var rows=new List<string>{"kind,name,mesh,material,min_x,min_y,min_z,max_x,max_y,max_z"};
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
   var b=r.bounds;if(!r.enabled||b.max.z<24||b.min.z>26||b.min.y>10||b.max.y<3.6)continue;
   var f=r.GetComponent<MeshFilter>();rows.Add(FormattableString.Invariant($"render,{Q(r.name)},{Q(f?AssetDatabase.GetAssetPath(f.sharedMesh):"")},{Q(string.Join("|",r.sharedMaterials.Select(AssetDatabase.GetAssetPath)))},{b.min.x},{b.min.y},{b.min.z},{b.max.x},{b.max.y},{b.max.z}"));
  }
  foreach(var r in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)){
   var b=r.bounds;if(!r.enabled||b.max.z<24||b.min.z>26||b.min.y>10||b.max.y<3.6)continue;
   rows.Add(FormattableString.Invariant($"collider,{Q(r.name)},,,{b.min.x},{b.min.y},{b.min.z},{b.max.x},{b.max.y},{b.max.z}"));
  }
  foreach(float x in new[]{-21f,-14f,14f,21f})foreach(float y in new[]{4f,6f,8f}){
   var ray=new Ray(new Vector3(x,y,28),Vector3.back);
   foreach(var r in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
    var ren=r.GetComponent<Renderer>();if(!ren||!ren.enabled||!ren.bounds.IntersectRay(ray)||!r.sharedMesh)continue;
    using var data=MeshUtility.AcquireReadOnlyMeshData(r.sharedMesh);var d=data[0];using var v=new Unity.Collections.NativeArray<Vector3>(d.vertexCount,Unity.Collections.Allocator.Temp);d.GetVertices(v);
    for(int s=0;s<d.subMeshCount;s++){using var ix=new Unity.Collections.NativeArray<int>(d.GetSubMesh(s).indexCount,Unity.Collections.Allocator.Temp);d.GetIndices(ix,s,true);
     float best=10;Vector3 hit=Vector3.zero;
     for(int k=0;k<ix.Length;k+=3){var a=r.transform.TransformPoint(v[ix[k]]);var b=r.transform.TransformPoint(v[ix[k+1]]);var c=r.transform.TransformPoint(v[ix[k+2]]);var e=b-a;var f=c-a;var p=Vector3.Cross(ray.direction,f);float det=Vector3.Dot(e,p);if(Mathf.Abs(det)<1e-8f)continue;var q=ray.origin-a;float u=Vector3.Dot(q,p)/det;if(u<0||u>1)continue;var t=Vector3.Cross(q,e);float w=Vector3.Dot(ray.direction,t)/det;if(w<0||u+w>1)continue;float z=Vector3.Dot(f,t)/det;if(z<=0||z>=best)continue;best=z;hit=ray.GetPoint(z);}
     if(best<10)rows.Add(FormattableString.Invariant($"ray_{x}_{y},{Q(r.name)},{Q(AssetDatabase.GetAssetPath(r.sharedMesh))},{Q(AssetDatabase.GetAssetPath(ren.sharedMaterials[s]))},{hit.x},{hit.y},{hit.z},,,"));
    }
   }
  }
  File.WriteAllLines(Root+"hall-front-modeling-context.csv",rows);
 }
 static void Start(string phase){
  if(File.Exists(Root+"hall-"+phase+"-complete.txt"))throw new Exception("Preserve completed evidence");
  string profile=Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");
  if(string.IsNullOrEmpty(profile)||File.Exists(profile))throw new Exception("Fresh owned profile required");
  if(!CharacterProfile.TryCreate("Kiểm kiến trúc",CharacterProfile.Female,"short","linen",out var value))throw new Exception("Fixture profile");
  File.WriteAllText(profile,JsonUtility.ToJson(value));
  EditorSceneManager.OpenScene(Scene);Directory.CreateDirectory(Root+"Views");
  SessionState.SetString(Key,phase);EditorApplication.EnterPlaymode();
 }
 static void Tick(){
  if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{
   if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready)return;task=Visit(a);deadline=EditorApplication.timeSinceStartup+360;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Hall completion deadline");
   if(!task.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}
  }catch(Exception e){Debug.LogException(e);SessionState.EraseString(Key);EditorApplication.Exit(8);}
 }
 static Vector3 S(float x,float siteY,float height)=>new(x,height,siteY-148);
 static string Q(string s)=>"\""+s.Replace("\"","\"\"")+"\"";
 static void Snap(Camera c,string name){
  const int w=1440,h=810;c.aspect=(float)w/h;c.fieldOfView=58;
  var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;c.targetTexture=rt;
  try{var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
   RenderTexture.active=rt;var img=new Texture2D(w,h,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,w,h),0,0);img.Apply();File.WriteAllBytes(Root+"Views/hall-"+name+".png",img.EncodeToPNG());UnityEngine.Object.Destroy(img);
  }finally{RenderTexture.active=prev;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);}
 }
 static IEnumerator Visit(UXApp app){
  for(int i=0;i<30;i++)yield return null;string phase=SessionState.GetString(Key,"");
  var pipeline=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=pipeline;
  var c=app.view;c.enabled=false;foreach(var ren in app.actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
  var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();if(courses)courses.enabled=false;
  var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();if(stone)stone.eye=c.transform;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);ShaderUtil.allowAsyncCompilation=false;
  if(phase=="base"){
   foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{
    ("door-east",S(21,179,5.265f),S(21,173.5f,6.4f)),
    ("front",S(14,179,5.265f),S(21,174,4.2f)),
    ("post-close",S(19.1f,180.7f,5.265f),S(17.5f,178.4f,3.92f)),
    ("court",S(30,145,1.65f),S(0,184,12))}){
    c.transform.position=eye;c.transform.LookAt(aim);if(courses)courses.Inspect(eye);for(int i=0;i<35;i++)yield return null;while(stone&&stone.Busy)yield return null;Snap(c,"final-"+id);
   }
   var contacts=new List<string>{"x,end_z,foot_y,face_clearance,blocked"};Physics.SyncTransforms();int failed=0;
   foreach(float x in new[]{-23.3f,-18f,-10.5f,10.5f,18f,23.3f}){
    app.actor.enabled=false;app.actor.transform.position=new Vector3(x,3.64f,28);app.actor.enabled=true;
    var motor=new LocalMotor(app.actor);for(int i=0;i<30;i++)motor.Tick(1f/60);motor.SetIntent(Vector2.down,0);for(int i=0;i<100;i++)motor.Tick(1f/60);
    var p=app.actor.transform.position;float clearance=p.z-25.523f-app.actor.radius;bool blocked=clearance>=-.10f&&p.z<27&&p.y>3.5f&&Mathf.Abs(p.x-x)<.1f;if(!blocked)failed++;
    contacts.Add(FormattableString.Invariant($"{x},{p.z:F4},{p.y:F4},{clearance:F4},{blocked}"));
   }File.WriteAllLines(Root+"hall-footing-contacts.csv",contacts);if(failed>0)throw new Exception("New footing contacts failed "+failed);
   File.WriteAllText(Root+"hall-base-complete.txt","Six wall footing segments integrated, six related contact probes blocked; final player-eye views captured.\n");yield break;
  }
  if(phase=="finish"){
   var doors=GameObject.Find(DoorRoot);var feet=GameObject.Find(FootRoot);var owner=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f=>f.name=="Hall__Stone"&&f.GetComponent<Renderer>().enabled);
   var integrated=owner.sharedMesh;var original=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PostArtLab/SP1 retained Hall__Stone.asset");
   foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("door-west",S(-14,178,5.265f),S(-14,173,6.4f)),("post-close",S(19.1f,180.7f,5.265f),S(17.5f,178.4f,3.92f))}){
    c.transform.position=eye;c.transform.LookAt(aim);if(courses)courses.Inspect(eye);for(int i=0;i<35;i++)yield return null;while(stone&&stone.Busy)yield return null;
    if(id=="post-close"){doors.SetActive(false);feet.SetActive(false);owner.sharedMesh=original;Snap(c,"before-"+id);doors.SetActive(true);feet.SetActive(true);owner.sharedMesh=integrated;}
    Snap(c,"final-"+id);
   }
   // Rebates close each seam on the interior-facing surface, including the formerly bright middle seam.
   var mesh=doors.transform.Find("Closed leaf rebates").GetComponent<MeshFilter>().sharedMesh;
   if(mesh.vertexCount==0)throw new Exception("No rebate geometry");
   File.WriteAllText(Root+"hall-finish-complete.txt","Closed door rebate geometry saved and final close views captured. Existing access tests retained: no collision or route change.\n");yield break;
  }
  var rows=new List<string>{"name,mesh,material,min_x,min_y,min_z,max_x,max_y,max_z"};
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
   var b=r.bounds;if(!r.enabled||b.max.x< -25||b.min.x>25||b.max.z<25||b.min.z>51||b.min.y>4.5||b.max.y<3.5)continue;
   var f=r.GetComponent<MeshFilter>();rows.Add(FormattableString.Invariant($"{Q(r.name)},{Q(f?AssetDatabase.GetAssetPath(f.sharedMesh):"")},{Q(string.Join("|",r.sharedMaterials.Select(AssetDatabase.GetAssetPath)))},{b.min.x},{b.min.y},{b.min.z},{b.max.x},{b.max.y},{b.max.z}"));
  }File.WriteAllLines(Root+"hall-"+phase+"-floor-context.csv",rows);
  if(phase=="after"){
   var doors=GameObject.Find(DoorRoot);var feet=GameObject.Find(FootRoot);
   var stoneOwner=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f=>f.name=="Hall__Stone"&&f.GetComponent<Renderer>().enabled);
   var integrated=stoneOwner.sharedMesh;var original=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PostArtLab/SP1 retained Hall__Stone.asset");
   foreach(var(id,eye,aim) in new(string,Vector3,Vector3)[]{("door-east",S(21,179,5.265f),S(21,173.5f,6.4f)),("door-west",S(-14,178,5.265f),S(-14,173,6.4f))}){
    c.transform.position=eye;c.transform.LookAt(aim);if(courses)courses.Inspect(eye);
    for(int i=0;i<35;i++)yield return null;while(stone&&stone.Busy)yield return null;
    doors.SetActive(false);feet.SetActive(false);stoneOwner.sharedMesh=original;Snap(c,"before-"+id);
    doors.SetActive(true);feet.SetActive(true);stoneOwner.sharedMesh=integrated;Snap(c,"after-"+id);
   }
  }
  foreach(var(id,eye,aim) in new(string,Vector3,Vector3)[]{
   ("court",S(30,145,1.65f),S(0,184,12)),
   ("east-wide",S(13.8f,181.5f,5.265f),S(23,190,4.6f)),
   ("east-close",S(20,188,5.265f),S(24,191,3.9f)),
   ("west-wide",S(-13.8f,181.5f,5.265f),S(-23,190,4.6f)),
   ("rear",S(14,190.8f,5.265f),S(19,197,4.4f)),
   ("front",S(14,179,5.265f),S(21,174,4.2f))}){
   app.actor.enabled=false;app.actor.transform.position=eye-Vector3.up*1.65f;app.actor.enabled=true;
   c.transform.position=eye;c.transform.LookAt(aim);if(courses)courses.Inspect(eye);
   for(int i=0;i<35;i++)yield return null;while(stone&&stone.Busy)yield return null;Snap(c,phase+"-"+id);
  }
  if(phase=="after"){var walk=CheckAccess(app);while(walk.MoveNext())yield return walk.Current;}
  File.WriteAllText(Root+"hall-"+phase+"-complete.txt","Unity main scene, fixed player-eye poses at 1.65 m, existing daylight and materials. No scene save during capture.\n");
 }
}
