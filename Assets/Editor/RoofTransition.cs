using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using Unity.Collections;using VanTu.UX00R02B;
[InitializeOnLoad] public static class RoofTransition {
 const string Root="E:/VanTuEvidence/RoofTransition",Key="roof.transition.v50";static IEnumerator task;static int frame;static double end;
 static RoofTransition(){EditorApplication.update+=Tick;}
 public static void Run(){Directory.CreateDirectory(Root+"/Frames");Directory.CreateDirectory(Root+"/Edges");EditorSceneManager.OpenScene("Assets/EaveResponseStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 public static void Probe(){SessionState.SetBool(Key+".probe",true);Run();}
 public static void ProbeStrip(){Probe();}
 public static void ProbeShading(){SessionState.SetBool(Key+".shading",true);Probe();}
 static void ShadeProbe(Camera cam){
  var r=GameObject.Find("R35 exterior").GetComponentsInChildren<MeshRenderer>().Single(o=>o.name=="Facade__Wood"&&o.enabled);var original=r.sharedMaterial;var shader=Shader.Find("Hidden/VanTu/RoofTransitionShadingProbe");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("probe shader failed");var m=new Material(original);m.shader=shader;var fallback=Shader.GetGlobalVector("_GlossyEnvironmentColor");var spec=Shader.GetGlobalFloat("_VT_PorchDisableSpecular");
  foreach(string mode in new[]{"baseline","clone-control","no-environment","no-normal-map","face-normal","no-direct-spec"}){
   Shader.SetGlobalFloat("_VT_ProbeNoEnvironment",mode=="no-environment"?1:0);Shader.SetGlobalFloat("_VT_ProbeFaceNormal",mode=="face-normal"?1:0);Shader.SetGlobalFloat("_VT_ProbeDisableSpecular",mode=="no-environment"?1:spec);m.SetFloat("_BumpScale",mode=="no-normal-map"?0:original.GetFloat("_BumpScale"));if(mode=="no-direct-spec")m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");else m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");r.sharedMaterial=mode=="baseline"?original:m;Snap(cam,"/Edges/shading-"+mode,true,true);
  }
  r.sharedMaterial=original;Shader.SetGlobalFloat("_VT_PorchDisableSpecular",spec);Shader.SetGlobalFloat("_VT_ProbeFaceNormal",0);File.WriteAllText(Root+"/shading-probe.txt","Original material: "+AssetDatabase.GetAssetPath(original)+"\nOriginal ENVIRONMENTREFLECTIONS_OFF: "+original.IsKeywordEnabled("_ENVIRONMENTREFLECTIONS_OFF")+"\nCaptured fallback: "+fallback+"\nShader has error: "+ShaderUtil.ShaderHasError(shader));
 }
 static bool Hit(Ray r,Vector3 a,Vector3 b,Vector3 c,out float t){t=0;var ab=b-a;var ac=c-a;var p=Vector3.Cross(r.direction,ac);float det=Vector3.Dot(ab,p);if(Mathf.Abs(det)<1e-9f)return false;var q=r.origin-a;float u=Vector3.Dot(q,p)/det;if(u<0||u>1)return false;var v=Vector3.Cross(q,ab);float w=Vector3.Dot(r.direction,v)/det;if(w<0||w+u>1)return false;t=Vector3.Dot(ac,v)/det;return t>0;}
 static void ProbeRays(Camera cam){
  var pixels=new[]{(290,142),(305,130),(325,113),(345,92),(360,80),(302,100)};var rays=pixels.Select(p=>cam.ViewportPointToRay(new Vector3((p.Item1+.5f)/540,1-(p.Item2+.5f)/960,0))).ToArray();var best=Enumerable.Repeat(float.PositiveInfinity,rays.Length).ToArray();var lines=new string[rays.Length];var owners=new MeshRenderer[rays.Length];
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
   var f=r.GetComponent<MeshFilter>();if(!r.enabled||!f||!f.sharedMesh||!rays.Any(ray=>r.bounds.IntersectRay(ray)))continue;var m=f.sharedMesh;using var data=MeshUtility.AcquireReadOnlyMeshData(m);var d=data[0];using var v=new NativeArray<Vector3>(d.vertexCount,Allocator.Temp);d.GetVertices(v);var matrix=r.localToWorldMatrix;
   for(int s=0;s<m.subMeshCount;s++){using var ix=new NativeArray<int>(d.GetSubMesh(s).indexCount,Allocator.Temp);d.GetIndices(ix,s,true);for(int t=0;t<ix.Length;t+=3){var a=matrix.MultiplyPoint3x4(v[ix[t]]);var b=matrix.MultiplyPoint3x4(v[ix[t+1]]);var c=matrix.MultiplyPoint3x4(v[ix[t+2]]);for(int k=0;k<rays.Length;k++){if(!Hit(rays[k],a,b,c,out float distance)||distance>=best[k])continue;best[k]=distance;owners[k]=r;var pos=rays[k].GetPoint(distance);var material=r.sharedMaterials[Math.Min(s,r.sharedMaterials.Length-1)];lines[k]=FormattableString.Invariant($"{pixels[k].Item1},{pixels[k].Item2},{r.name},{s},{t/3},{pos.x},{pos.y},{pos.z},{AssetDatabase.GetAssetPath(m)},{AssetDatabase.GetAssetPath(material)},{material.shader.name}");}}}
  }
  File.WriteAllLines(Root+"/under-roof-strip-rays.csv",new[]{"px,py,renderer,submesh,triangle,x,y,z,mesh,material,shader"}.Concat(lines));
  var mask=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mask.SetColor("_BaseColor",Color.magenta);foreach(var r in owners.Where(o=>o).Distinct())r.sharedMaterials=r.sharedMaterials.Select(m=>mask).ToArray();Snap(cam,"/Edges/under-roof-strip-id",true,true);
 }
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);end=EditorApplication.timeSinceStartup+480;}if(EditorApplication.timeSinceStartup>end)throw new Exception("timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static void Snap(Camera cam,string path,bool portrait,bool png){int w=portrait?540:960,h=portrait?960:540;cam.aspect=(float)w/h;cam.fieldOfView=portrait?58:55;var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(Root+path+(portrait?"-P":"-L")+(png?".png":".jpg"),png?im.EncodeToPNG():im.EncodeToJPG(93));UnityEngine.Object.Destroy(im);RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);}
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var rp=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=rp;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var cam=new GameObject("West court transition eye").AddComponent<Camera>();cam.CopyFrom(app.view);cam.enabled=false;cam.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=cam;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=cam.transform;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=cam.transform;var c=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();c.enabled=false;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  if(c.patches.Length!=10)throw new Exception("patch count changed");
  if(SessionState.GetBool(Key+".probe",false)){cam.transform.position=new Vector3(-23,1.65f,10);cam.transform.LookAt(new Vector3(0,13.2f,30));c.Inspect(cam.transform.position);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;if(SessionState.GetBool(Key+".shading",false)){ShadeProbe(cam);SessionState.EraseBool(Key+".shading");}else{Snap(cam,"/Edges/under-roof-original",true,true);ProbeRays(cam);}SessionState.EraseBool(Key+".probe");yield break;}
  var rows=new List<string>{"frame,site_x,site_y,eye_height,patch,bounds_distance,enabled,triangles"};var edges=new List<string>{"frame,changed_patches"};bool[] prior=null;
  for(int f=0;f<=120;f++){
   var eye=new Vector3(-23,1.65f,125+33f*f/120-148);cam.transform.position=eye;cam.transform.LookAt(new Vector3(0,13.2f,30));c.Inspect(eye);
   for(int t=0;t<(f==0?40:2);t++)yield return null;while(stone.Busy)yield return null;
   var now=c.patches.Select(p=>p.enabled).ToArray();var changed=prior==null?new int[0]:Enumerable.Range(0,now.Length).Where(i=>now[i]!=prior[i]).ToArray();
   for(int i=0;i<c.patches.Length;i++){var p=c.patches[i];var m=p.GetComponent<MeshFilter>().sharedMesh;long tris=0;for(int s=0;s<m.subMeshCount;s++)tris+=m.GetIndexCount(s)/3;rows.Add(FormattableString.Invariant($"{f},{eye.x},{eye.z+148},{eye.y},{p.name},{Mathf.Sqrt(p.bounds.SqrDistance(eye))},{p.enabled},{tris}"));}
   Snap(cam,"/Frames/"+f.ToString("000"),false,false);Snap(cam,"/Frames/"+f.ToString("000"),true,false);
   if(changed.Length>0){
    edges.Add(f+","+string.Join(";",changed.Select(i=>c.patches[i].name)));
    foreach(bool p in new[]{false,true}){
     c.Inspect(eye);Snap(cam,"/Edges/"+f.ToString("000")+"-normal",p,true);
     foreach(int i in changed)c.patches[i].enabled=prior[i];Snap(cam,"/Edges/"+f.ToString("000")+"-previous-state",p,true);
     foreach(var r in c.patches)r.enabled=true;Snap(cam,"/Edges/"+f.ToString("000")+"-all-on",p,true);
    }c.Inspect(eye);
   }
   if(f%30==0){Snap(cam,"/Edges/"+f.ToString("000")+"-station",false,true);Snap(cam,"/Edges/"+f.ToString("000")+"-station",true,true);Debug.Log("ROOF_TRANSITION_FRAME "+f);}
   prior=now;
  }
  File.WriteAllLines(Root+"/states.csv",rows);File.WriteAllLines(Root+"/edges.csv",edges);
  File.WriteAllText(Root+"/capture.json","{\"frames_per_orientation\":121,\"eye_height\":1.65,\"path_length_m\":33,\"playback_fps\":15,\"camera_path_not_motor_test\":true,\"source_scene\":\"Assets/EaveResponseStudy/MP1Visit.unity\"}");
 }
}
