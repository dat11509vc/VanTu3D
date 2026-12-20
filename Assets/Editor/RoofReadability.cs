using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad] public static class RoofReadability {
 public const string Root="D:/SOURCE/VanTu3D/Docs/Programme/RoofReadability";
 const string Key="roof.readability";static IEnumerator task;static int frame;static double end;
 static RoofReadability(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/EaveResponseStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+200;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static Vector3 S(float x,float y,float h)=>new(x,h,y-148);
 static void Snap(Camera cam,string name,bool portrait){int w=portrait?540:960,h=portrait?960:540;cam.aspect=(float)w/h;cam.fieldOfView=portrait?58:55;var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Root+"/Views/"+name+(portrait?"-P":"-L")+".png",im.EncodeToPNG());UnityEngine.Object.Destroy(im);RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var rr in app.actor.GetComponentsInChildren<Renderer>())rr.enabled=false;
  var cam=new GameObject("Roof review eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=cam.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var renderers=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
  var bindings=renderers.SelectMany(r=>r.sharedMaterials.Select((m,s)=>(r,m,s))).Where(b=>b.m&&b.m.shader.name.StartsWith("VanTu/Kiln/")).ToArray();
  if(bindings.Length!=14)throw new Exception("Unexpected kiln bindings "+bindings.Length);
  var burnt=bindings.Single(b=>b.r.name=="RoofLow__Burnt").r;
  var flat=new Texture2D(2,2,TextureFormat.RGBAFloat,false,true);flat.SetPixels(Enumerable.Repeat(new Color(.5f,.5f,.5f,.23379654f),4).ToArray());flat.Apply();
  var smooth=bindings.Select(b=>{var m=new Material(b.m);m.SetFloat("_BumpScale",0);if(m.HasProperty("_Parallax"))m.SetFloat("_Parallax",0);return m;}).ToArray();
  var uniform=bindings.Select(b=>{var m=new Material(b.m);if(m.HasProperty("_KilnMap"))m.SetTexture("_KilnMap",flat);return m;}).ToArray();
  var info=new List<string>{"renderer,slot,shader,material,mesh,vertices,triangles,bump,parallax,base_map,kiln_map,uv_scale,uv_offset"};
  foreach(var b in bindings){var mesh=b.r.GetComponent<MeshFilter>().sharedMesh;long tris=0;for(int s=0;s<mesh.subMeshCount;s++)tris+=mesh.GetIndexCount(s)/3;string Tex(string p)=>b.m.HasProperty(p)?AssetDatabase.GetAssetPath(b.m.GetTexture(p)):"none";string Vec(Vector2 p)=>p.x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+";"+p.y.ToString("R",System.Globalization.CultureInfo.InvariantCulture);info.Add(FormattableString.Invariant($"{b.r.name},{b.s},{b.m.shader.name},{AssetDatabase.GetAssetPath(b.m)},{AssetDatabase.GetAssetPath(mesh)},{mesh.vertexCount},{tris},{b.m.GetFloat("_BumpScale")},{(b.m.HasProperty("_Parallax")?b.m.GetFloat("_Parallax"):0)},{Tex("_BaseMap")},{Tex("_KilnMap")},{Vec(b.m.GetTextureScale("_BaseMap"))},{Vec(b.m.GetTextureOffset("_BaseMap"))}"));}
  File.WriteAllLines(Root+"/Reports/bindings.csv",info);
  var eyes=new List<string>{"station,x,site_y,height,target_x,target_site_y,target_height"};var counts=new List<string>{"station,mode,raised_patches_enabled,burnt_enabled"};
  foreach(var(id,eye,aim)in new[]{("axis",S(0,107,1.65f),S(0,178,13.2f)),("court",S(23,140,1.65f),S(0,178,12)),("flank",S(42,154,1.65f),S(8,182,16)),("west",S(-23,140,1.65f),S(0,178,12))}){
   cam.transform.position=eye;cam.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
   foreach(string mode in new[]{"current","no-raised","no-relief-map","uniform-lot"}){
    courses.Inspect(eye);burnt.enabled=true;if(mode=="no-raised"){foreach(var patch in courses.patches)patch.enabled=false;burnt.enabled=false;}
    for(int k=0;k<bindings.Length;k++){var b=bindings[k];var mats=b.r.sharedMaterials;mats[b.s]=mode=="no-relief-map"?smooth[k]:mode=="uniform-lot"?uniform[k]:b.m;b.r.sharedMaterials=mats;}
    Snap(cam,id+"-"+mode,false);Snap(cam,id+"-"+mode,true);counts.Add($"{id},{mode},{courses.patches.Count(p=>p.enabled)},{burnt.enabled}");
   }
   eyes.Add(FormattableString.Invariant($"{id},{eye.x},{eye.z+148},{eye.y},{aim.x},{aim.z+148},{aim.y}"));
  }
  File.WriteAllLines(Root+"/Reports/eyes.csv",eyes);File.WriteAllLines(Root+"/Reports/lod-state.csv",counts);
 }
}
