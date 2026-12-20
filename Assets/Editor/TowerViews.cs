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

[InitializeOnLoad] public static class TowerViews {
 const string Key="tower.siting.views";static IEnumerator task;static int frame;static double deadline;
 static TowerViews(){EditorApplication.update+=Tick;}

 public static void Study()=>Start("study",TowerEditor.Main);
 

 static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseString(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);
 static string Dest(string sub,string name)=>Path.Combine(Environment.GetEnvironmentVariable("VT_TOWER"),sub,name);
 static void Photo(Camera cam,string name,bool portrait,bool film=false){
  int w=film?640:portrait?540:960,h=film?360:portrait?960:540;var target=RenderTexture.GetTemporary(w,h,24);var prior=RenderTexture.active;
  cam.targetTexture=target;cam.aspect=(float)w/h;cam.fieldOfView=portrait?58:55;
  var req=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
  RenderTexture.active=target;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
  File.WriteAllBytes(film?Path.Combine(FilmDir,name+".png"):Dest("Views",name+(portrait?"-P":"-L")+".png"),tex.EncodeToPNG());RenderTexture.active=prior;cam.targetTexture=null;UnityEngine.Object.Destroy(tex);RenderTexture.ReleaseTemporary(target);
 }
 static string FilmDir=>Path.GetFullPath(Path.Combine(Environment.GetEnvironmentVariable("VT_TOWER"),"../../../.utmp/NorthCourt-film"));


 static IEnumerator Survey(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;
  foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Porch eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;cam.enabled=false;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;
  UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>().eye=cam.transform;
  var course=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();course.enabled=false;
  var original=new Dictionary<MeshRenderer,Material[]>();var labels=new Dictionary<MeshRenderer,Material[]>();var colors=new Dictionary<Material,Color>();
  foreach(var (name,tier,col) in new[]{("Low","LOWER",Color.red),("Mid","MIDDLE",Color.green),("Top","UPPER",Color.blue)}){
   var shell=GameObject.Find("R35 exterior").transform.Find("Roof"+name+"__Tile").GetComponent<MeshRenderer>();
   foreach(var mr in course.patches.Where(o=>o.name.StartsWith(tier)).Append(shell)){
    original[mr]=mr.sharedMaterials;var arr=mr.sharedMaterials;var mark=new Material(Shader.Find("Hidden/VTQA/KilnMask"));
    colors.Add(mark,col);mark.SetFloat("_Raised",mr==shell?0:1);arr[0]=mark;labels[mr]=arr;
   }
  }
  var historic=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshRenderer>(true).Single(x=>x.name=="RoofLow__Burnt"&&x.enabled);
  var mk=new Material(Shader.Find("Hidden/VTQA/KilnMask"));colors[mk]=Color.red;original[historic]=historic.sharedMaterials;labels[historic]=new[]{mk};
  var tower=GameObject.Find(TowerEditor.Module).transform.GetChild(0).gameObject;
  var mrTower=tower.GetComponent<MeshRenderer>();var dressed=mrTower.sharedMaterials;
  var ink=new Material(Shader.Find("Hidden/VTQA/KilnMask"));ink.SetFloat("_Raised",0);
  var obs=UnityEngine.Object.FindAnyObjectByType<EastHallStream>();obs.observer=cam.transform;
  var west=UnityEngine.Object.FindAnyObjectByType<WestBayStream>();west.visitor=cam.transform;
  var north=UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();north.visitor=cam.transform;
  var pond=UnityEngine.Object.FindAnyObjectByType<PondResidency>();pond.observer=cam.transform;
  UnityEngine.Object.FindAnyObjectByType<NorthElevationVisibility>().eye=cam.transform;
  var residency=new List<string>{"station,site,west_detail,NT1_detail,pond_detail,D2_detail"};
  var rows=new List<string>{"station,site,eye_x,eye_site_y,height,distance_plan,apex_viewport_x,apex_viewport_y,apex_depth"};
  foreach(var (id,eye,aim) in new[]{
    ("gate",S(0,25),S(0,182,13)),("court",S(30,120),S(0,182,15)),
    ("pond",S(-59,47),S(-10,164,9)),("bell",S(-57.2f,106.9f,2.12f),S(-4,178,13)),
    ("ancestor",S(-6,225,2.1f),S(0,183,9)),("rear-walk",S(-32,208),S(-47,170,6)),
    ("west-walk",S(-40,151),S(-51,175,6)),("water-edge",S(-40,62),S(-34,68,6.1f)),
    ("A-foot",S(-40,57),S(-34,68,6.3f)),("B-foot",S(-41.5f,162.7f),S(-54,173,6.3f))}){
    cam.transform.position=eye;cam.transform.LookAt(aim);course.Inspect(eye);for(int j=0;j<75;j++)yield return null;
    double settle=EditorApplication.timeSinceStartup+2.0;
    while(EditorApplication.timeSinceStartup<settle)yield return null;
    if(id=="ancestor")while(!north.Bound)yield return null;
    if(id=="water-edge"||id=="pond"||id=="bell")while(!pond.Bound)yield return null;
    if(id=="bell"||id=="west-walk"||id=="B-foot")while(!west.Bound)yield return null;
    foreach(string site in new[]{"v46","A","B"}){
     TowerEditor.SetSite(tower,site);
     for(int j=0;j<5;j++)yield return null;
     residency.Add($"{id},{site},{west.Bound},{north.Bound},{pond.Bound},{obs.Bound}");
     Photo(cam,site+"-"+id,false);Photo(cam,site+"-"+id,true);
     cam.aspect=16f/9;cam.fieldOfView=55f;var apex=cam.WorldToViewportPoint(tower.transform.position+Vector3.up*13.580f);
     var off=tower.transform.position-eye;
     rows.Add(FormattableString.Invariant($"{id},{site},{eye.x:F3},{eye.z+148:F3},{eye.y:F3},{new Vector2(off.x,off.z).magnitude:F2},{apex.x:F4},{apex.y:F4},{apex.z:F3}"));
     foreach(var pass in new[]{"id","black"}){
      if(site=="v46"){
       foreach(var pair in colors)pair.Key.SetColor("_Tint",pass=="id"?pair.Value:Color.black);
       foreach(var pair in labels)pair.Key.sharedMaterials=pair.Value;
      }else{ink.SetColor("_Tint",pass=="id"?Color.white:Color.black);mrTower.sharedMaterials=dressed.Select(m=>ink).ToArray();}
      Photo(cam,site+"-"+id+"-"+pass,false);Photo(cam,site+"-"+id+"-"+pass,true);
     }
     foreach(var pair in original)pair.Key.sharedMaterials=pair.Value;mrTower.sharedMaterials=dressed;
    }
  }
  File.WriteAllLines(Dest("Reports","residency.csv"),residency);File.WriteAllLines(Dest("Reports","cameras.csv"),rows);
 }
}


