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

[InitializeOnLoad] public static class ShadeContact {
 const string Key="eastshade.contacts";static IEnumerator task;static int frame;static double deadline;
 static ShadeContact(){EditorApplication.update+=Tick;}
 public static void Control()=>Start("v44",PorchBoardsEditor.Main);
 public static void Study()=>Start("study","Assets/EastShadeStudy/MP1Visit.unity");
 
 public static void Product()=>Start("v45",GableApproachEditor.Product);
 static void Start(string tag,string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,tag);EditorApplication.EnterPlaymode();}
 static void Finish(int code){SessionState.EraseString(Key);EditorApplication.Exit(code);}
 static void Tick(){
  if(SessionState.GetString(Key,"")==""||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Survey(app);deadline=EditorApplication.timeSinceStartup+170;}
   if(EditorApplication.timeSinceStartup>deadline)throw new Exception("timeout");if(!task.MoveNext())Finish(0);
  }catch(Exception e){Debug.LogException(e);Finish(4);}
 }
 static Vector3 S(float x,float y,float h=1.65f)=>new(x,h,y-148);

 static IEnumerator Survey(UXApp app){
    for(int i=0;i<20;i++)yield return null;
    app.enabled=false;var root=GameObject.Find(EastShadeEditor.Module);var actor=app.actor;var motor=app.Motor;Physics.SyncTransforms();
    var walk=root.transform.Find("Garden Walk").GetComponent<MeshCollider>();var seat=root.transform.Find("Garden Seat").GetComponent<MeshCollider>();
    var centres=new[]{new Vector2(51.50000f,101.00000f),new Vector2(51.49391f,101.22260f),new Vector2(51.47608f,101.44057f),new Vector2(51.44710f,101.65411f),new Vector2(51.40760f,101.86349f),new Vector2(51.35820f,102.06895f),new Vector2(51.29953f,102.27069f),new Vector2(51.23218f,102.46896f),new Vector2(51.15681f,102.66400f),new Vector2(51.07399f,102.85604f),new Vector2(50.98438f,103.04531f),new Vector2(50.88857f,103.23205f),new Vector2(50.78720f,103.41650f),new Vector2(50.68088f,103.59888f),new Vector2(50.57022f,103.77944f),new Vector2(50.45586f,103.95840f),new Vector2(50.33840f,104.13600f),new Vector2(50.21846f,104.31247f),new Vector2(50.09668f,104.48806f),new Vector2(49.97364f,104.66299f),new Vector2(49.85000f,104.83749f),new Vector2(49.72635f,105.01182f),new Vector2(49.60333f,105.18619f),new Vector2(49.48154f,105.36084f),new Vector2(49.36160f,105.53600f),new Vector2(49.24414f,105.71191f),new Vector2(49.12978f,105.88881f),new Vector2(49.01913f,106.06693f),new Vector2(48.91280f,106.24651f),new Vector2(48.81143f,106.42775f),new Vector2(48.71563f,106.61093f),new Vector2(48.62601f,106.79627f),new Vector2(48.54321f,106.98400f),new Vector2(48.46782f,107.17435f),new Vector2(48.40047f,107.36757f),new Vector2(48.34180f,107.56387f),new Vector2(48.29240f,107.76350f),new Vector2(48.25290f,107.96669f),new Vector2(48.22393f,108.17368f),new Vector2(48.20609f,108.38471f),new Vector2(48.20000f,108.60000f)};var samples=new List<string>{"sample,offset,x,site_y,surface_m"};
    for(int i=0;i<centres.Length;i++){
     var dir=(centres[Math.Min(i+1,centres.Length-1)]-centres[Math.Max(i-1,0)]).normalized;
     var n=new Vector2(dir.y,-dir.x);foreach(float off in new[]{-.84f,0f,.84f}){
      var pt=centres[i]+n*off;if(i==0||i==centres.Length-1){pt=centres[i]+new Vector2(off,0);pt.y+=i==0?.004f:-.004f;}
      if(!walk.Raycast(new Ray(S(pt.x,pt.y,1),Vector3.down),out var h,1.2f)||Mathf.Abs(h.point.y)>.001f)throw new Exception("walk surface "+i+" "+pt);
      samples.Add(FormattableString.Invariant($"{i},{off},{pt.x:F3},{pt.y:F3},{h.point.y:F4}"));
     }
    }
    var c=new Vector2(51.07708f,106.60558f);var normal=new Vector2(0.82563f,0.56422f);var ax=new Vector2(-0.56422f,0.82563f);
    var contacts=new List<string>{"element,mode,stop_x,stop_site_y,distance_from_origin,receiver"};
    foreach(var (label,point,dir) in new[]{("stone shoe",c+.83f*ax,-normal),("south trunk",new Vector2(48.10f,102.24f),Vector2.left),("west trunk",new Vector2(44.1f,105.4f),Vector2.up)}){
     foreach(bool on in new[]{false,true}){
      root.SetActive(on);var start=point-dir*1.65f;actor.enabled=false;actor.transform.position=S(start.x,start.y,.06f);actor.enabled=true;Physics.SyncTransforms();motor.HardStop();
      for(int j=0;j<60;j++){motor.SetIntent(dir,0);motor.Tick(1f/60);}
      var pos=actor.transform.position;var xy=new Vector2(pos.x,pos.z+148);var hit=Physics.RaycastAll(pos+Vector3.up*(label=="stone shoe"?.21f:.8f),new Vector3(dir.x,0,dir.y),2f,~0,QueryTriggerInteraction.Ignore).Where(h=>h.transform.IsChildOf(root.transform)).OrderBy(h=>h.distance).FirstOrDefault();
      if(on&&!hit.collider)throw new Exception("missing obstacle "+label+" "+xy);
      contacts.Add(FormattableString.Invariant($"{label},{on},{xy.x:F4},{xy.y:F4},{(start-xy).magnitude:F4},{(hit.collider?hit.collider.name:"none")}"));
     }
    }
    File.WriteAllLines(Path.Combine(EastShadeEditor.Root,"Reports/surface.csv"),samples);File.WriteAllLines(Path.Combine(EastShadeEditor.Root,"Reports/stops.csv"),contacts);
 }
}
