using System;using System.IO;using System.Linq;using System.Text;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;using UnityEditor.SceneManagement;using VanTu.UX00R02B;
[InitializeOnLoad]public static partial class BranchVolumeReview {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ApproachGrove/",Key="grove.branch-volume";
 static bool Refined=>SessionState.GetBool(Key+".refined",false);
 static bool Verified=>SessionState.GetBool(Key+".verified",false);
 static string ModelPrefix=>Refined?"branch-volume-refined":"branch-volume";
 static bool LODProof=>SessionState.GetBool(Key+".lod",false);
 static bool LODRenderPath=>SessionState.GetBool(Key+".renderPath",false);
 static bool LODDither=>SessionState.GetBool(Key+".dither",false);
 public static void LodDitherProof(){SessionState.SetBool(Key+".dither",true);LodRenderPath();}
 public static void LodRenderPath(){SessionState.SetBool(Key+".renderPath",true);LodWest();}
 static bool LODWest=>SessionState.GetBool(Key+".lodWest",false);
 public static void LodWest(){SessionState.SetBool(Key+".lodWest",true);LodNorth();}
 static bool LODNorth=>SessionState.GetBool(Key+".lodNorth",false);
 public static void LodNorth(){SessionState.SetBool(Key+".lodNorth",true);LodProof();}
 static bool LODMotion=>SessionState.GetBool(Key+".lodMotion",false);
 public static void LodProof(){SessionState.SetBool(Key+".lod",true);SessionState.SetBool(Key+".refined",true);Proof();}
 public static void LodWalk(){SessionState.SetBool(Key+".lod",true);SessionState.SetBool(Key+".lodMotion",true);SessionState.SetBool(Key+".refined",true);Proof();}
 static string Prefix=>TreeFinal?"branch-tree-final":TreeInstalled?"branch-installed":LODDither?"branch-dither":LODRenderPath?"branch-renderpath":LODMotion?"branch-lod-walk":LODWest?"branch-lod-west":LODNorth?"branch-lod-north":LODProof?"branch-lod":Verified?"branch-volume-verified":ModelPrefix;
 public static void Verify(){SessionState.SetBool(Key+".verified",true);SessionState.SetBool(Key+".refined",true);Proof();}
 public static void Refine(){SessionState.SetBool(Key+".refined",true);Proof();}
 static IEnumerator task;static int frame;static double deadline;
 static BranchVolumeReview(){EditorApplication.update+=Tick;}
 public static void Proof(){if(File.Exists(Root+"Reports/"+Prefix+"-proof.csv"))throw new Exception("Preserve evidence");EditorSceneManager.OpenScene("Assets/NorthPorchStudy/MP1Visit.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;try{if(task==null){var app=UnityEngine.Object.FindAnyObjectByType<UXApp>();if(!app||!app.Ready)return;task=TreeInstalled?TreeInstalledProof(app):LODProof?LodGo(app):Go(app);deadline=EditorApplication.timeSinceStartup+360;}if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Branch volume timeout");if(!task.MoveNext()){SessionState.EraseBool(Key);EditorApplication.Exit(0);}}catch(Exception e){Debug.LogException(e);SessionState.EraseBool(Key);EditorApplication.Exit(5);}}
 static Mesh Build(string id){
  var d=PlinthContinuityEditor.Load(Root+"Models/"+ModelPrefix+"-"+id+".bin");var m=new Mesh{name="Branch volume "+id,indexFormat=IndexFormat.UInt32};m.vertices=d.v;m.normals=d.n;m.tangents=d.t;m.uv=d.uv;m.triangles=d.ix.Single();m.RecalculateBounds();m.UploadMeshData(true);
  var read=PlinthContinuityEditor.Read(m);if(!d.v.SequenceEqual(read.v)||!d.n.SequenceEqual(read.n)||!d.t.SequenceEqual(read.t)||!d.uv.SequenceEqual(read.uv)||!d.ix[0].SequenceEqual(read.ix[0]))throw new Exception("Mesh readback differs");return m;
 }
 static void VerifyOriginal(Mesh actual,string target){
  using var rd=new BinaryReader(File.OpenRead(Root+"Models/grove.bin"));int count=rd.ReadInt32();bool found=false;
  for(int k=0;k<count;k++){string name=Encoding.UTF8.GetString(rd.ReadBytes(rd.ReadInt32()));int nv=rd.ReadInt32(),ni=rd.ReadInt32();
   if(name!=target){rd.BaseStream.Position+=(long)nv*32+(long)ni*4;continue;}
   var d=PlinthContinuityEditor.Read(actual);if(d.v.Length!=nv||d.ix.Length!=1||d.ix[0].Length!=ni)throw new Exception("Source lengths "+target);
   for(int j=0;j<nv;j++){float x=rd.ReadSingle(),y=rd.ReadSingle(),z=rd.ReadSingle(),a=rd.ReadSingle(),b=rd.ReadSingle(),c=rd.ReadSingle();var uv=new Vector2(rd.ReadSingle(),rd.ReadSingle());if(!d.v[j].Equals(new Vector3(x,z,y))||!d.n[j].Equals(new Vector3(a,c,b))||!d.uv[j].Equals(uv))throw new Exception("Source attribute "+target+" vertex "+j);}
   for(int j=0;j<ni;j+=3){int a=rd.ReadInt32(),b=rd.ReadInt32(),c=rd.ReadInt32();if(d.ix[0][j]!=a||d.ix[0][j+1]!=c||d.ix[0][j+2]!=b)throw new Exception("Source index "+target);}
   found=true;
  }if(!found)throw new Exception("Missing source "+target);
 }
 static string Shot(Camera c,string id,bool p,bool save){
  int w=p?540:960,h=p?960:540;c.aspect=(float)w/h;c.fieldOfView=p?58:55;var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,2);var resolved=RenderTexture.GetTemporary(w,h,0,rt.format);var previous=RenderTexture.active;Texture2D img=null;c.targetTexture=rt;
  try{var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);Graphics.Blit(rt,resolved);RenderTexture.active=resolved;img=new Texture2D(w,h,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,w,h),0,0);img.Apply();var bytes=img.GetRawTextureData<byte>().ToArray();if(bytes.Count(v=>v>5)<w*h/10)throw new Exception("Black capture");if(save){var png=img.EncodeToPNG();var prior=Root+"Views/branch-volume-refined-"+id+(p?"-P":"-L")+".png";if(!Verified||!File.Exists(prior)||!png.SequenceEqual(File.ReadAllBytes(prior)))File.WriteAllBytes(Root+"Views/"+Prefix+"-"+id+(p?"-P":"-L")+".png",png);}using var sha=System.Security.Cryptography.SHA256.Create();return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");}finally{c.targetTexture=null;RenderTexture.active=previous;if(img)UnityEngine.Object.Destroy(img);RenderTexture.ReleaseTemporary(resolved);RenderTexture.ReleaseTemporary(rt);}
 }
 static IEnumerator Go(UXApp app){
  for(int i=0;i<20;i++)yield return null;var live=QualitySettings.renderPipeline;app.enabled=false;QualitySettings.renderPipeline=live;foreach(var r in app.actor.GetComponentsInChildren<Renderer>())r.enabled=false;
  var c=new GameObject("One tree review camera").AddComponent<Camera>();c.CopyFrom(app.view);c.enabled=false;c.gameObject.AddComponent<Skybox>().material=app.view.GetComponent<Skybox>().material;var cd=c.GetUniversalAdditionalCameraData();var sd=app.view.GetUniversalAdditionalCameraData();cd.antialiasing=sd.antialiasing;cd.renderPostProcessing=sd.renderPostProcessing;
  UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>().eye=c;var stone=UnityEngine.Object.FindAnyObjectByType<StoneFinishStream>();stone.eye=c.transform;var courses=UnityEngine.Object.FindAnyObjectByType<CourseVisibility>();courses.enabled=false;var range=UnityEngine.Object.FindAnyObjectByType<UpperSpillRange>();if(range)range.eye=c.transform;Shader.SetGlobalFloat("_VT_PondReviewClock",1);Shader.SetGlobalFloat("_VT_PondReviewSeconds",3.25f);
  var tree=GameObject.Find("MP1 | processional grove").transform.Find("Canopy 5");if(!tree||(tree.position-new Vector3(32,0,-102)).sqrMagnitude>.000001f)throw new Exception("Wrong sample tree");
  var leaf=AssetDatabase.LoadAssetAtPath<Material>("Assets/ApproachGrove/Sprigs.mat");var bark=AssetDatabase.LoadAssetAtPath<Material>("Assets/ApproachGrove/Bark.mat");
  var fs=tree.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.GetComponent<MeshRenderer>().sharedMaterial==leaf).ToArray();if(fs.Length!=2)throw new Exception("Expected near/far leaf renderers");
  var originals=fs.Select(f=>f.sharedMesh).ToArray();foreach(var original in originals.Distinct())VerifyOriginal(original,"Grove_0_0_Sprigs");var barkMesh=tree.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.sharedMesh.name=="Grove_0_0_Bark").sharedMesh;VerifyOriginal(barkMesh,"Grove_0_0_Bark");
  var leaves=Build("leaf");var twigs=Build("twigs");var finish=new Material(leaf);var texture=new Texture2D(2,2,TextureFormat.RGBA32,true,false);if(!texture.LoadImage(File.ReadAllBytes(Root+"Models/"+ModelPrefix+"-leaf.png")))throw new Exception("Texture load");texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=2;texture.Apply(true,true);finish.SetTexture("_BaseMap",texture);finish.SetFloat("_AlphaClip",0);finish.DisableKeyword("_ALPHATEST_ON");finish.SetOverrideTag("RenderType","Opaque");finish.renderQueue=2000;
  var twigObject=new GameObject("Single trial twig volume");twigObject.transform.SetParent(fs[0].transform,false);twigObject.AddComponent<MeshFilter>().sharedMesh=twigs;twigObject.AddComponent<MeshRenderer>().sharedMaterial=bark;twigObject.SetActive(false);
  File.WriteAllText(Root+"Reports/"+Prefix+"-readback.json","{\"source_leaf_and_bark_attributes_indices_exact\":true,\"candidate_mesh_readback_exact\":true,\"twig_renderers\":1,\"sample\":\"Canopy 5, x32 z-102\",\"scope\":\"One tree; both leaf LOD slots replaced for static study only. No LOD transition validation.\"}");
  bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;var rows=new List<string>{"camera,aspect,mode,x,y,z,msaa,sha256"};
  try{foreach(var(id,eye,aim)in new(string,Vector3,Vector3)[]{("whole",new(25,1.65f,-111),new(32,3.5f,-102)),("under",new(30,1.65f,-107),new(33,4.1f,-101)),("passing",new(27,1.65f,-102),new(32,4,-102)),("hall",new(27,1.65f,-113),new(8,9,20))}){
   c.transform.position=eye;c.transform.LookAt(aim);courses.Inspect(eye);for(int i=0;i<40;i++)yield return null;while(stone.Busy)yield return null;
   foreach(bool p in new[]{false,true}){string baseline=null;foreach(string mode in new[]{"baseline","candidate","restored"}){
    for(int k=0;k<fs.Length;k++){fs[k].sharedMesh=mode=="candidate"?leaves:originals[k];fs[k].GetComponent<MeshRenderer>().sharedMaterial=mode=="candidate"?finish:leaf;twigObject.SetActive(mode=="candidate");}
    string hash=Shot(c,id+"-"+mode,p,mode!="restored");if(mode=="baseline")baseline=hash;if(mode=="restored"&&hash!=baseline)throw new Exception("Restore mismatch "+id);rows.Add(FormattableString.Invariant($"{id},{(p?"P":"L")},{mode},{eye.x},{eye.y},{eye.z},{((UniversalRenderPipelineAsset)live).msaaSampleCount},{hash}"));File.WriteAllLines(Root+"Reports/"+Prefix+"-proof.csv",rows);
   }}
  }}finally{for(int k=0;k<fs.Length;k++){fs[k].sharedMesh=originals[k];fs[k].GetComponent<MeshRenderer>().sharedMaterial=leaf;}UnityEngine.Object.Destroy(twigObject);UnityEngine.Object.Destroy(leaves);UnityEngine.Object.Destroy(twigs);UnityEngine.Object.Destroy(finish);UnityEngine.Object.Destroy(texture);UnityEngine.Object.Destroy(c.gameObject);ShaderUtil.allowAsyncCompilation=async;}
 }
}
