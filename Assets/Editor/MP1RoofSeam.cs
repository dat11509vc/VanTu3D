using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEditor;using UnityEditor.SceneManagement;
using VanTu.UX00R02B;
public static partial class MP1LoadReview {
 public static void RoofNativeRun(){
  if(File.Exists(Root+"roof-native.bin"))throw new Exception("Preserve native survey");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");
  var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();var bases=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>new[]{"RoofLow__Tile","RoofMid__Tile","RoofTop__Tile"}.Contains(r.name)&&r.enabled).OrderBy(r=>r.name).ToArray();
  if(vis.patches.Length!=10||bases.Length!=3)throw new Exception("Roof scope");
  using(var w=new BinaryWriter(File.Create(Root+"roof-native.bin"))){w.Write(1);w.Write(13);foreach(var r in bases.Concat(vis.patches)){
   if(r.transform.localToWorldMatrix!=Matrix4x4.identity)throw new Exception("Need explicit transform handling: "+r.name);var m=r.GetComponent<MeshFilter>().sharedMesh;
   foreach(string text in new[]{r.name,AssetDatabase.GetAssetPath(m)}){var b=System.Text.Encoding.UTF8.GetBytes(text);w.Write(b.Length);w.Write(b);}
   using var data=MeshUtility.AcquireReadOnlyMeshData(m);var d=data[0];int n=d.vertexCount;using var v=new Unity.Collections.NativeArray<Vector3>(n,Unity.Collections.Allocator.Temp);using var normal=new Unity.Collections.NativeArray<Vector3>(n,Unity.Collections.Allocator.Temp);using var uv=new Unity.Collections.NativeArray<Vector2>(n,Unity.Collections.Allocator.Temp);using var seat=new Unity.Collections.NativeArray<Vector4>(n,Unity.Collections.Allocator.Temp);d.GetVertices(v);d.GetNormals(normal);d.GetUVs(0,uv);bool morph=m.HasVertexAttribute(VertexAttribute.TexCoord1);if(morph)d.GetUVs(1,seat);w.Write(n);w.Write(morph?1:0);
   for(int i=0;i<n;i++)foreach(float a in new[]{v[i].x,v[i].y,v[i].z,normal[i].x,normal[i].y,normal[i].z,uv[i].x,uv[i].y,seat[i].x,seat[i].y,seat[i].z,seat[i].w})w.Write(a);
   w.Write(m.subMeshCount);for(int j=0;j<m.subMeshCount;j++){using var ix=new Unity.Collections.NativeArray<int>(d.GetSubMesh(j).indexCount,Unity.Collections.Allocator.Temp);d.GetIndices(ix,j,true);w.Write(ix.Length);foreach(int i in ix)w.Write(i);}
  }}EditorApplication.Exit(0);
 }
 public static void RoofSeamRun(){if(File.Exists(Root+"roof-seam-images.csv"))throw new Exception("Preserve seam evidence");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key+".seam",true);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 public static void RoofEdgeRun(){if(File.Exists(Root+"roof-edge-images.csv"))throw new Exception("Preserve edge study");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key+".seam",true);SessionState.SetBool(Key+".edge",true);SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static IEnumerator RoofSeamGo(UXApp app){
  bool edge=SessionState.GetBool(Key+".edge",false);string prefix=edge?"roof-edge-":"roof-seam-";
  for(int k=0;k<30;k++)yield return null;FreezeReviewInput(app);var c=app.view;foreach(var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))if(cam!=c)cam.enabled=false;foreach(var ren in app.actor.GetComponentsInChildren<Renderer>())ren.enabled=false;
  var vis=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();var targets=vis.patches;var originals=targets.Select(t=>t.sharedMaterial).ToArray();var candidates=new Dictionary<Material,Material>();
  if(edge){var shader=Shader.Find("VanTu/Kiln/Relief edge study");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Study shader");foreach(var t in targets){var mat=t.sharedMaterial;if(candidates.ContainsKey(mat))continue;var clone=new Material(mat);clone.shader=shader;clone.SetVector("_VT_TileLayout",t.name.StartsWith("LOWER")?new Vector4(29,18,1,30.1f):t.name.StartsWith("MIDDLE")?new Vector4(19,6,.87f,21.64f):new Vector4(19,5,.78f,13.9f));candidates.Add(mat,clone);}}
  if(targets.Length!=10||targets.Any(t=>t.shadowCastingMode!=ShadowCastingMode.Off))throw new Exception("Expected v61 caster state");
  var poses=new List<(string id,Vector3 eye,Vector3 aim)>();
  foreach(var l in File.ReadAllLines(Root+"current-tile-surface-poses.csv").Skip(1)){var a=l.Split(',');float F(int i)=>float.Parse(a[i],System.Globalization.CultureInfo.InvariantCulture);poses.Add((a[0],new(F(1),F(2),F(3)),new(F(4),F(5),F(6))));}
  poses.Add(("southwest",new(-42,1.65f,-2),new(-8,11,34)));
  var shots=new List<string>{"station,aspect,mode,sha256,baseline_exact"};var distances=new List<string>{"station,mode,renderer,enabled,min_vertex_distance,max_vertex_distance,max_morph_weight"};
  Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
  int done=0;Action<ScriptableRenderContext,Camera> callback=(ctx,cam)=>{if(cam==c)done++;};RenderPipelineManager.endCameraRendering+=callback;
  try{foreach(var(id,eye,aim)in poses){
   app.actor.enabled=false;app.actor.transform.position=eye-new Vector3(0,1.65f,0);app.actor.enabled=true;c.transform.position=eye;c.transform.LookAt(aim);
   foreach(bool portrait in new[]{false,true}){
    int w=portrait?540:960,h=portrait?960:540;c.aspect=(float)w/h;c.fieldOfView=portrait?58:55;var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var image=new Texture2D(w,h,TextureFormat.RGB24,false);c.targetTexture=rt;c.enabled=true;
    vis.enabled=true;int start=done;while(done-start<180)yield return null;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();while(stone&&stone.Busy)yield return null;
    vis.Inspect(eye);vis.enabled=false;var enabled=targets.Select(t=>t.enabled).ToArray();string baseline=null;
    try{foreach(string mode in (edge?new[]{"baseline","edge-study","restored"}:new[]{"baseline","relief-hidden","near-point","restored"})){
     for(int k=0;k<targets.Length;k++)targets[k].sharedMaterial=mode=="edge-study"?candidates[originals[k]]:originals[k];
     Vector3 survey=mode=="near-point"?aim:eye;Shader.SetGlobalVector("_VT_CourseEye",new Vector4(survey.x,survey.y,survey.z,1));for(int k=0;k<targets.Length;k++)targets[k].enabled=enabled[k]&&mode!="relief-hidden";
     if(!portrait&&mode!="restored")foreach(var t in targets){using var data=MeshUtility.AcquireReadOnlyMeshData(t.GetComponent<MeshFilter>().sharedMesh);using var vertices=new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount,Unity.Collections.Allocator.Temp);data[0].GetVertices(vertices);float lo=float.PositiveInfinity,hi=0;foreach(var v in vertices){float d=Vector3.Distance(t.transform.TransformPoint(v),survey);lo=Mathf.Min(lo,d);hi=Mathf.Max(hi,d);}distances.Add(FormattableString.Invariant($"{id},{mode},{Q(t.name)},{t.enabled},{lo},{hi},{Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,34,hi))}"));}File.WriteAllLines(Root+prefix+"distances.csv",distances);
     start=done;while(done-start<15)yield return null;
     Graphics.Blit(rt,resolved);var previous=RenderTexture.active;RenderTexture.active=resolved;image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();RenderTexture.active=previous;using var sha=System.Security.Cryptography.SHA256.Create();string hash=BitConverter.ToString(sha.ComputeHash(image.GetRawTextureData<byte>().ToArray())).Replace("-","");if(mode=="baseline")baseline=hash;
     if(mode=="baseline"||(mode!="restored"&&hash!=baseline))File.WriteAllBytes(Root+prefix+id+(portrait?"-P":"-L")+"-"+mode+".png",image.EncodeToPNG());shots.Add($"{id},{(portrait?"P":"L")},{mode},{hash},{hash==baseline}");File.WriteAllLines(Root+prefix+"images.csv",shots);if(mode=="restored"&&hash!=baseline)throw new Exception("Restore differs "+id);
    }}finally{for(int k=0;k<targets.Length;k++)targets[k].enabled=enabled[k];vis.enabled=true;vis.Inspect(eye);c.enabled=false;c.targetTexture=null;UnityEngine.Object.Destroy(image);RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
   }
  }}finally{for(int k=0;k<targets.Length;k++)targets[k].sharedMaterial=originals[k];foreach(var mat in candidates.Values)UnityEngine.Object.Destroy(mat);vis.enabled=true;RenderPipelineManager.endCameraRendering-=callback;ShaderUtil.allowAsyncCompilation=async;}
  for(int k=0;k<8;k++)yield return null;
 }
}
