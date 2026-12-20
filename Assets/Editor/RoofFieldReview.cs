using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad]public static class RoofFieldReview {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current/",Key="exterior.roof-field";
 static IEnumerator task;static int frame;static double deadline;
 static RoofFieldReview(){EditorApplication.update+=Tick;}
 public static void Proof(){if(File.Exists(Root+"roof-field-complete.csv"))throw new Exception("Preserve evidence");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=Go(app);deadline=EditorApplication.timeSinceStartup+420;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Roof field timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 sealed class Binding{public MeshRenderer r;public Material[] original,candidate,mask;}
 static IEnumerator Go(UXApp app){
  for(int k=0;k<20;k++)yield return null;app.enabled=false;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/KilnRoof/GroupedLots.png");var originalTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/KilnRoof/KilnLots.png");if(!texture||texture.width!=256||texture.height!=256)throw new Exception("Missing grouped field");
  var bindings=new List<Binding>();var generated=new List<Material>();var clones=new Dictionary<Material,Material>();var masks=new Dictionary<string,Material>();var mapping=new List<string>{"renderer,slot,material,mesh,vertices,triangles"};
  foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
   var old=r.sharedMaterials;var candidate=old.ToArray();var mask=old.ToArray();bool hit=false;
   for(int s=0;s<old.Length;s++){
    var m=old[s];if(!m||!m.HasProperty("_KilnMap")||m.GetTexture("_KilnMap")!=originalTexture)continue;
    string tier=m.name.StartsWith("Low")?"low":m.name.StartsWith("Mid")?"mid":m.name.StartsWith("Top")?"top":throw new Exception("Unexpected kiln owner "+r.name);
    if(!clones.ContainsKey(m)){var clone=new Material(m);clone.SetTexture("_KilnMap",texture);clones[m]=clone;generated.Add(clone);}candidate[s]=clones[m];
    if(!masks.ContainsKey(tier)){var id=new Material(Shader.Find("Universal Render Pipeline/Unlit"));id.SetColor("_BaseColor",tier=="low"?Color.red:tier=="mid"?Color.green:Color.blue);masks[tier]=id;generated.Add(id);}mask[s]=masks[tier];
    var mesh=r.GetComponent<MeshFilter>().sharedMesh;mapping.Add($"{r.name},{s},{AssetDatabase.GetAssetPath(m)},{AssetDatabase.GetAssetPath(mesh)},{mesh.vertexCount},{mesh.GetIndexCount(s)/3}");hit=true;
   }if(hit)bindings.Add(new Binding{r=r,original=old,candidate=candidate,mask=mask});
  }
  if(masks.Count!=3||bindings.Count<3)throw new Exception("All three tiers required");File.WriteAllLines(Root+"roof-field-complete-bindings.csv",mapping);
  File.WriteAllText(Root+"roof-field-complete-import.json",$"{{\"old_format\":\"{originalTexture.format}\",\"new_format\":\"{texture.format}\",\"mips\":{texture.mipmapCount},\"old_mips\":{originalTexture.mipmapCount},\"material_clones\":{clones.Count},\"renderer_bindings\":{bindings.Count},\"new_texture_editor_bytes\":{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture)},\"old_texture_editor_bytes\":{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(originalTexture)}}}");
  var camera=new GameObject("Roof field comparison").AddComponent<Camera>();camera.CopyFrom(app.view);camera.enabled=false;camera.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;camera.GetUniversalAdditionalCameraData().renderPostProcessing=app.view.GetUniversalAdditionalCameraData().renderPostProcessing;
  var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=camera.transform;UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=camera;var upper=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(upper)upper.eye=camera.transform;
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  int done=0;Action<ScriptableRenderContext,Camera> callback=(ctx,c)=>{if(c==camera)done++;};RenderPipelineManager.endCameraRendering+=callback;bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  var rows=new List<string>{"station,aspect,mode,x,y,z,fov,width,height,sha256,matches_baseline"};
  try{foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("court",new(0,1.65f,-40),new(0,14,34)),("southwest",new(-42,1.65f,-2),new(-8,11,34)),("near",new(0,1.65f,-4),new(0,19,34))}){
   camera.transform.position=eye;camera.transform.LookAt(aim);courses.Inspect(eye);
   foreach(bool portrait in new[]{false,true}){
    int width=portrait?540:960,height=portrait?960:540;camera.aspect=(float)width/height;camera.fieldOfView=portrait?58:55;
    var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(width,height,0,rt.format);var image=new Texture2D(width,height,TextureFormat.RGB24,false);camera.targetTexture=rt;camera.enabled=true;string baseline=null;
    try{foreach(string mode in new[]{"baseline","candidate","mask","restored"}){
     foreach(var b in bindings)b.r.sharedMaterials=mode=="candidate"?b.candidate:mode=="mask"?b.mask:b.original;
     int start=done;while(done-start<12)yield return null;while(stone.Busy)yield return null;
     Graphics.Blit(rt,resolved);var previous=RenderTexture.active;RenderTexture.active=resolved;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();RenderTexture.active=previous;var pixels=image.GetRawTextureData<byte>().ToArray();if(pixels.Count(v=>v>5)<pixels.Length/10)throw new Exception("Black capture");
     using var sha=System.Security.Cryptography.SHA256.Create();string hash=BitConverter.ToString(sha.ComputeHash(pixels)).Replace("-","");if(mode=="baseline")baseline=hash;
     if(mode!="restored")File.WriteAllBytes(Root+"Views/roof-field-complete-"+id+(portrait?"-P":"-L")+"-"+mode+".png",image.EncodeToPNG());
     rows.Add(FormattableString.Invariant($"{id},{(portrait?"P":"L")},{mode},{eye.x},{eye.y},{eye.z},{camera.fieldOfView},{width},{height},{hash},{hash==baseline}"));File.WriteAllLines(Root+"roof-field-complete.csv",rows);
     if(mode=="restored"&&hash!=baseline)throw new Exception("Restore differs "+id);
    }}finally{camera.enabled=false;camera.targetTexture=null;UnityEngine.Object.Destroy(image);RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
   }
  }}finally{foreach(var b in bindings)b.r.sharedMaterials=b.original;foreach(var m in generated)UnityEngine.Object.Destroy(m);RenderPipelineManager.endCameraRendering-=callback;UnityEngine.Object.Destroy(camera.gameObject);ShaderUtil.allowAsyncCompilation=async;}
  for(int k=0;k<8;k++)yield return null;
 }
}
