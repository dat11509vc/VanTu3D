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
using VanTu.MP1;
using VanTu.UX00R02B;

[InitializeOnLoad] public static partial class MP1GardenProduction {
 const string Main="Assets/GableApproach/MP1Visit.unity",Root="D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/",Key="mp1.garden.production";
 static IEnumerator task;static int frame;static double deadline;
 static MP1GardenProduction(){EditorApplication.update+=Tick;}
 public static void Before()=>Begin("before");
 public static void AudioCheck()=>Begin("audio");
 public static void After()=>Begin("after");
 public static void CorrectAndReview(){
  var scene=EditorSceneManager.OpenScene(Main);var root=GameObject.Find(GardenName);if(File.Exists(Root+"garden-final-started.txt"))throw new Exception("Final correction already applied");
  var west=root.transform.Find("Rest terrace west planting");west.position=S(-64.8f,137.15f,0);west.localScale=new Vector3(.75f,.75f,.45f);
  var east=root.transform.Find("Rest terrace east planting");east.position=S(-55.8f,137.2f,0);east.localScale=new Vector3(.65f,.75f,.55f);
  foreach(var f in root.GetComponentsInChildren<MeshFilter>()){var mesh=f.sharedMesh;string path=AssetDatabase.GetAssetPath(mesh);if(!path.StartsWith(GardenDir))throw new Exception("Out of owned asset scope");mesh.colors=mesh.colors.Select(c=>c.linear).ToArray();var b=mesh.bounds;b.Expand(.08f);mesh.bounds=b;EditorUtility.SetDirty(mesh);}
  EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Root+"garden-final-started.txt","Moved two new planting beds clear of existing west-rest paving; applied correct linear vertex colors to newly authored plants only.\n");Begin("final");
 }

 public static void FinalizeAndReview(){var scene=EditorSceneManager.OpenScene(Main);var root=GameObject.Find(GardenName);if(!root)throw new Exception("Missing new garden");foreach(string name in new[]{"Pond west low reeds","Pond west broad leaves"}){var group=root.transform.Find(name);var p=group.position;p.x=-77.4f;group.position=p;}EditorSceneManager.SaveScene(scene);Begin("after");}
 static void Begin(string phase){
  string profile=Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");if(string.IsNullOrEmpty(profile)||File.Exists(profile))throw new Exception("Fresh fixture required");
  CharacterProfile.TryCreate("Khách dạo vườn",CharacterProfile.Female,"tied","linen",out var p);File.WriteAllText(profile,JsonUtility.ToJson(p));
  EditorSceneManager.OpenScene(Main);SessionState.SetString(Key,phase);EditorApplication.EnterPlaymode();
 }
 static void Tick(){if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var a=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!a||!a.Ready||a.EntryGate)return;task=Review(a);deadline=EditorApplication.timeSinceStartup+420;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Garden deadline");if(!task.MoveNext()){SessionState.EraseString(Key);EditorApplication.Exit(0);}
  }catch(Exception e){Debug.LogException(e);SessionState.EraseString(Key);EditorApplication.Exit(8);}
 }
 static Vector3 S(float x,float site,float h=1.65f)=>new(x,h,site-148);
 static void Photo(Camera c,string name,bool portrait=false){int w=portrait?810:1440,h=portrait?1440:810;var rt=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;c.targetTexture=rt;c.aspect=(float)w/h;c.fieldOfView=portrait?67:58;
  var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,request);RenderPipeline.SubmitRenderRequest(c,request);RenderTexture.active=rt;
  var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Root+"Views/garden-"+name+".png",tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);RenderTexture.active=prior;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
 static IEnumerator Review(UXApp app){
  for(int i=0;i<25;i++)yield return null;string phase=SessionState.GetString(Key,"");var pipeline=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=pipeline;
  if(phase=="audio"){var audio=CheckBellAudio(app);while(audio.MoveNext())yield return audio.Current;yield break;}
  foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
  var j=app.GetComponent<MP1Journey>();if(j)j.enabled=false;var c=app.view;c.enabled=false;
  Shader.SetGlobalFloat("_VT_GardenReview",1);Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);ShaderUtil.allowAsyncCompilation=false;
  if(phase=="before"){
   var rows=new List<string>{"kind,name,asset,material,min_x,min_h,min_site,max_x,max_h,max_site"};
   foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
    var b=r.bounds;if(!r.enabled||!((b.min.x< -36&&b.max.x> -83&&b.min.z<10&&b.max.z> -112)||(b.max.x>40&&b.min.x<57&&b.max.z> -51&&b.min.z< -34)))continue;
    var f=r.GetComponent<MeshFilter>();rows.Add(FormattableString.Invariant($"renderer,\"{r.name}\",\"{(f?AssetDatabase.GetAssetPath(f.sharedMesh):"")}\",\"{string.Join("|",r.sharedMaterials.Select(AssetDatabase.GetAssetPath))}\",{b.min.x},{b.min.y},{b.min.z+148},{b.max.x},{b.max.y},{b.max.z+148}"));
   }
   foreach(var r in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)){var b=r.bounds;if(b.max.x< -36&&b.max.z> -112&&b.min.z<10)rows.Add(FormattableString.Invariant($"collider,\"{r.name}\",,,{b.min.x},{b.min.y},{b.min.z+148},{b.max.x},{b.max.y},{b.max.z+148}"));}
   File.WriteAllLines(Root+"garden-existing-context.csv",rows);
  }
  foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{
   ("pond-south",S(-42,44),S(-62,60,.4f)),("pond-east",S(-39,70),S(-62,78,1)),("pond-west",S(-80,68),S(-54,86,3)),
   ("pond-north",S(-42,96),S(-64,81,.7f)),("rest-west",S(-53,136),S(-62,145,.8f)),("rest-close",S(-65,137),S(-63,144,.35f)),
   ("east-garden",S(51.5f,101),S(47,106,.6f)),("axis",S(0,40),S(0,180,9))}){
   if(phase=="placed"&&!id.StartsWith("rest"))continue;
   c.transform.position=eye;c.transform.LookAt(aim);for(int i=0;i<55;i++)yield return null;Photo(c,phase+"-"+id);if(id=="pond-east"||id=="rest-west")Photo(c,phase+"-"+id+"-P",true);
  }
  if(phase=="after"||phase=="final"||phase=="placed"){var verify=CheckGarden(app);while(verify.MoveNext())yield return verify.Current;}
  File.WriteAllText(Root+"garden-"+phase+"-complete.txt","Editor visual capture complete; no Android or owner art approval implied.\n");
 }

}
