using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEditor;
public static class RearHighCapture {
 const string Root="D:/SOURCE/VanTu3D/Docs/Programme/ExteriorCircuit/Current",Dir="Assets/FrameCircuitStudy/";
 static readonly Vector3[] Directions={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
 static Color Sample(Vector3 w,Color[][] faces,Vector3[] right,Vector3[] up){
  int face=0;float best=-2;for(int i=0;i<6;i++){float d=Vector3.Dot(w,Directions[i]);if(d>best){best=d;face=i;}}
  float x=Mathf.Clamp((Vector3.Dot(w,right[face])/best+1)*64-.5f,0,126.9999f),y=Mathf.Clamp((Vector3.Dot(w,up[face])/best+1)*64-.5f,0,126.9999f);
  int ix=(int)x,iy=(int)y;return Color.Lerp(Color.Lerp(faces[face][iy*128+ix],faces[face][iy*128+ix+1],x-ix),Color.Lerp(faces[face][(iy+1)*128+ix],faces[face][(iy+1)*128+ix+1],x-ix),y-iy);
 }
 static float Radical(int i){float sum=0,p=.5f;while(i>0){sum+=(i&1)*p;i>>=1;p*=.5f;}return sum;}
 static Color[] Filter(int size,float rough,Color[][] faces,Vector3[] right,Vector3[] up){
  var result=new Color[size*size];
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){
   float a=(x+.5f)*2/size-1,b=(y+.5f)*2/size-1,c=1-Mathf.Abs(a)-Mathf.Abs(b);
   var n=new Vector3(c<0?(1-Mathf.Abs(b))*(a>=0?1:-1):a,c,c<0?(1-Mathf.Abs(a))*(b>=0?1:-1):b).normalized;
   var t=Vector3.Cross(Mathf.Abs(n.y)>.95f?Vector3.right:Vector3.up,n).normalized;var v=Vector3.Cross(n,t);Color sum=Color.clear;float weight=0;
   for(int j=0;j<256;j++){float phi=2*Mathf.PI*Radical(j),xi=(j+.5f)/256,ct=Mathf.Sqrt((1-xi)/(1+(Mathf.Pow(rough,4)-1)*xi)),st=Mathf.Sqrt(1-ct*ct);var h=t*(Mathf.Cos(phi)*st)+v*(Mathf.Sin(phi)*st)+n*ct;var l=2*ct*h-n;float w=Mathf.Max(0,Vector3.Dot(n,l));sum+=Sample(l,faces,right,up)*w;weight+=w;}
   Color o=sum/weight;o.a=1;if(!float.IsFinite(o.r+o.g+o.b))throw new Exception("Nonfinite filtered HDR");result[y*size+x]=o;
  }return result;
 }
 public static void Audit(bool runtime=false,bool synchronous=false){
  try{
   var m=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Rear high timber.mat");
   var original=AssetDatabase.LoadAssetAtPath<Material>("Assets/CourtyardSky/Core Wood in daylight.mat");
   var atlas=AssetDatabase.LoadAssetAtPath<Texture2DArray>(Dir+"Rear high radiance.asset");
   if(!m||!atlas)throw new Exception("Candidate assets missing");
   if(synchronous){ShaderUtil.allowAsyncCompilation=false;ShaderUtil.CompilePass(m,0,true);}

   int forward=-1;var passNames=new List<string>();for(int i=0;i<m.passCount;i++){string name=m.GetPassName(i);passNames.Add(name);if(string.Equals(name,"Timber daylight",StringComparison.OrdinalIgnoreCase))forward=i;}
   var rows=new List<string>{"Global shader pipeline="+Shader.globalRenderPipeline,"Render pipeline instance="+(RenderPipelineManager.currentPipeline?.GetType().Name??"none"),"Current pipeline="+(GraphicsSettings.currentRenderPipeline?GraphicsSettings.currentRenderPipeline.name:"none"),"Pass names="+string.Join(";",passNames),"Original exact-name pass="+original.FindPass("Timber daylight"),"Forward pass by name ignoring case="+forward,"Desktop shader support="+m.shader.isSupported,"ShaderHasError="+ShaderUtil.ShaderHasError(m.shader),"Forward pass="+m.FindPass("Timber daylight"),"Graphics API="+SystemInfo.graphicsDeviceType,"Radiance="+atlas.width+"x"+atlas.height+"x"+atlas.depth+" mips="+atlas.mipmapCount+" format="+atlas.format,"Radiance runtime reported bytes="+UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(atlas),"Source keywords="+string.Join(";",original.shaderKeywords),"Candidate keywords="+string.Join(";",m.shaderKeywords)};
   foreach(var prop in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_Facing","_Away","_PorchRadiance"})rows.Add(prop+" identical reference="+(m.GetTexture(prop)==original.GetTexture(prop)));
   foreach(var prop in new[]{"_BumpScale","_Metallic","_Smoothness","_OcclusionStrength"})rows.Add(prop+" identical value="+(m.GetFloat(prop)==original.GetFloat(prop)));
   rows.Add("_BaseColor identical="+(m.GetColor("_BaseColor")==original.GetColor("_BaseColor")));
   foreach(var msg in ShaderUtil.GetShaderMessages(m.shader))rows.Add("Compiler message: "+msg.severity+" "+msg.message);
   rows.Add("Android compilation/runtime: NOT_TESTED. Desktop import warning not cleared by this report.");
   File.WriteAllLines(Root+(synchronous?"/rear-shader-synchronous.txt":runtime?"/rear-shader-runtime.txt":"/rear-shader-audit.txt"),rows);
   EditorApplication.Exit(m.shader.isSupported&&!ShaderUtil.ShaderHasError(m.shader)&&forward>=0&&GraphicsSettings.currentRenderPipeline?0:5);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(5);}
 }
 public static void Export(){
  const string folder="E:/VT50G_c57f61a3";string report=Root+"/package";
  if(!File.Exists(report+"/before.json")||!File.Exists(folder+"/settings.gradle"))throw new Exception("Missing package preflight");
  if(new DriveInfo("C").AvailableFreeSpace<6L*1024*1024*1024||new DriveInfo("E").AvailableFreeSpace<3L*1024*1024*1024)throw new Exception("Build reserve");
  if(PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android)!="com.vantu.mp1.arrival"||PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)throw new Exception("Android config");
  int version=PlayerSettings.Android.bundleVersionCode;bool export=EditorUserBuildSettings.exportAsGoogleAndroidProject;
  File.WriteAllText(report+"/settings-before.txt",$"versionCode={version}\nexport={export}\nappend={BuildPipeline.BuildCanBeAppended(BuildTarget.Android,folder)}\n");
  File.WriteAllLines(report+"/dependencies.txt",AssetDatabase.GetDependencies(NorthPorchDelivery.Scenes,true));
  try{
   PlayerSettings.Android.bundleVersionCode=55;EditorUserBuildSettings.exportAsGoogleAndroidProject=true;AssetDatabase.SaveAssets();
   var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.Android,scenes=NorthPorchDelivery.Scenes,locationPathName=folder,options=BuildOptions.Development|BuildOptions.AcceptExternalModificationsToPlayer});
   File.WriteAllText(report+"/export.txt",result.summary.result+" errors="+result.summary.totalErrors+" warnings="+result.summary.totalWarnings+"\n"+string.Join("\n",NorthPorchDelivery.Scenes));
   if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Export failed");
  }finally{PlayerSettings.Android.bundleVersionCode=version;EditorUserBuildSettings.exportAsGoogleAndroidProject=export;AssetDatabase.SaveAssets();}
 }
 public static Material PrepareColumn(){
  string path=Dir+"Rear high redwood.mat";if(File.Exists(path))throw new Exception("Preserve existing column candidate");
  var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/CourtyardSky/Core Redwood in daylight.mat");var timber=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Rear high timber.mat");
  var material=new Material(source){name="Rear high redwood",shader=timber.shader};material.SetTexture("_RearHighRadiance",timber.GetTexture("_RearHighRadiance"));
  AssetDatabase.CreateAsset(material,path);AssetDatabase.SaveAssetIfDirty(material);
  var rows=new List<string>();
  foreach(string prop in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_Facing","_Away","_PorchRadiance"}){
   bool same=source.GetTexture(prop)==material.GetTexture(prop)&&source.GetTextureScale(prop)==material.GetTextureScale(prop)&&source.GetTextureOffset(prop)==material.GetTextureOffset(prop);if(!same)throw new Exception("Column texture changed "+prop);rows.Add(prop+" texture/scale/offset unchanged");
  }
  foreach(string prop in new[]{"_BumpScale","_Metallic","_Smoothness","_OcclusionStrength","_Cull","_Surface","_ZWrite","_Cutoff"})if(source.GetFloat(prop)!=material.GetFloat(prop))throw new Exception("Column scalar "+prop);
  if(source.GetColor("_BaseColor")!=material.GetColor("_BaseColor")||!source.shaderKeywords.SequenceEqual(material.shaderKeywords))throw new Exception("Column color/keywords");
  rows.Add("Source color, scalars, keywords identical. Only shader and high radiance array added. No mesh change.");File.WriteAllLines(Root+"/rear-column-properties.txt",rows);return material;
 }
 public static void CompileMobile(){
  try{
   string output=Root+"/rear-mobile-compile.csv";if(File.Exists(output))throw new Exception("Preserve compile evidence");
   var m=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Rear high timber.mat");var shader=ShaderUtil.GetShaderData(m.shader);var sub=shader.GetSubshader(0);
   var rows=new List<string>{"platform,pass,keywords,success,bytecode_length,sha256,messages"};bool okay=true;
   File.WriteAllText(Root+"/rear-mobile-global-keywords.txt",string.Join("\n",Shader.enabledGlobalKeywords.Select(k=>k.name)));
   foreach(var platform in new[]{UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x,UnityEditor.Rendering.ShaderCompilerPlatform.Vulkan}){
    for(int pass=0;pass<4;pass++){
     var variants=pass==0?new[]{"","_MAIN_LIGHT_SHADOWS_CASCADE _SHADOWS_SOFT FOG_LINEAR","_MAIN_LIGHT_SHADOWS _SHADOWS_SOFT_LOW _ADDITIONAL_LIGHTS EVALUATE_SH_VERTEX","_MAIN_LIGHT_SHADOWS_CASCADE _SHADOWS_SOFT_MEDIUM _ADDITIONAL_LIGHTS FOG_EXP2"}:new[]{""};
     foreach(var extra in variants){
      string[] keywords=m.shaderKeywords.Concat(extra.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)).Distinct().ToArray();
      var result=sub.GetPass(pass).CompileVariant(UnityEditor.Rendering.ShaderType.Vertex,keywords,platform,BuildTarget.Android);
      int size=result.ShaderData?.Length??0;bool valid=result.Success&&size>0;okay&=valid;string hash="";
      if(size>0){using var h=System.Security.Cryptography.SHA256.Create();hash=BitConverter.ToString(h.ComputeHash(result.ShaderData)).Replace("-","");}
      string messages=string.Join(" | ",result.Messages.Select(x=>x.severity+":"+x.message)).Replace("\n"," ").Replace("\r"," ").Replace(",",";");
      rows.Add($"{platform},{m.GetPassName(pass)},{string.Join(";",keywords)},{valid},{size},{hash},{messages}");
      File.WriteAllLines(output,rows);
     }
    }
   }
   File.WriteAllText(Root+"/rear-mobile-compile-status.txt",(okay?"SELECTED_VARIANTS_COMPILED":"COMPILE_FAILED")+"\n14 selected pass/keyword/platform combinations. GLES3x and Vulkan bytecode, not on-device execution, no full build stripping/variant coverage or FPS proof.\n");EditorApplication.Exit(okay?0:5);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(5);}
 }
 public static IEnumerator Build(Camera reference){
  if(File.Exists(Dir+"Rear high radiance.asset"))throw new Exception("Preserve existing radiance proof");
  Directory.CreateDirectory(Root+"/Radiance");var cam=new GameObject("Rear high incident radiance").AddComponent<Camera>();cam.CopyFrom(reference);cam.enabled=false;cam.allowHDR=true;cam.aspect=1;cam.fieldOfView=90;cam.nearClipPlane=.035f;cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;cam.gameObject.AddComponent<Skybox>().material=reference.GetComponent<Skybox>().material;
  var atlas=new Texture2DArray(64,64,3,TextureFormat.RGBAHalf,true,true){name="Rear high radiance",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
  var rt=new RenderTexture(128,128,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);rt.Create();var im=new Texture2D(128,128,TextureFormat.RGBAHalf,false,true);
  var shadows=UnityEngine.Object.FindAnyObjectByType<ArrivalShadow>();Camera oldEye=shadows.eye;shadows.eye=cam;
  var rows=new List<string>{"probe,face,x,y,z,right_x,right_y,right_z,up_x,up_y,up_z,hdr_max"};
  try{
   for(int k=0;k<3;k++){
    cam.transform.position=new Vector3((k-1)*14,12.15f,50.35f);var faces=new Color[6][];var right=new Vector3[6];var up=new Vector3[6];
    for(int j=0;j<6;j++){
     cam.transform.rotation=Quaternion.LookRotation(Directions[j],Mathf.Abs(Directions[j].y)>.9f?Vector3.forward:Vector3.up);right[j]=cam.transform.right;up[j]=cam.transform.up;
     for(int n=0;n<3;n++)yield return null;cam.targetTexture=rt;var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};RenderPipeline.SubmitRenderRequest(cam,req);RenderPipeline.SubmitRenderRequest(cam,req);
     var old=RenderTexture.active;RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,128,128),0,0);im.Apply(false,false);RenderTexture.active=old;cam.targetTexture=null;faces[j]=im.GetPixels();
     float maximum=faces[j].Max(c=>Mathf.Max(c.r,Mathf.Max(c.g,c.b)));if(!float.IsFinite(maximum))throw new Exception("Nonfinite captured HDR");
     File.WriteAllBytes(Root+"/Radiance/"+k+"-"+j+".half",im.GetRawTextureData<byte>().ToArray());var p=cam.transform.position;var a=right[j];var b=up[j];rows.Add(FormattableString.Invariant($"{k},{j},{p.x},{p.y},{p.z},{a.x},{a.y},{a.z},{b.x},{b.y},{b.z},{maximum}"));
    }
    for(int mip=0;mip<7;mip++){atlas.SetPixels(Filter(Mathf.Max(1,64>>mip),Mathf.Min(1,.25f+mip*.1875f),faces,right,up),k,mip);yield return null;}
   }
   atlas.Apply(false,true);AssetDatabase.CreateAsset(atlas,Dir+"Rear high radiance.asset");
   var original=AssetDatabase.LoadAssetAtPath<Material>("Assets/CourtyardSky/Core Wood in daylight.mat");var shader=Shader.Find("VanTu/MP1/Timber with rear high radiance");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Rear high shader");
   var m=new Material(original){name="Rear high timber"};m.shader=shader;m.SetTexture("_RearHighRadiance",atlas);AssetDatabase.CreateAsset(m,Dir+"Rear high timber.mat");AssetDatabase.SaveAssetIfDirty(atlas);AssetDatabase.SaveAssetIfDirty(m);
   File.WriteAllLines(Root+"/rear-probes.csv",rows);File.WriteAllText(Root+"/rear-radiance.txt","3 probes at x=-14,0,14; y=12.15; z=50.35. 18 HDR faces 128 square, GGX 256 samples, 64-square octahedral RGBAHalf with 7 mips. Current v54 scene, original materials during capture; no postprocessing. No geometry changed. No production scene saved.\n");
  }finally{shadows.eye=oldEye;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(im);UnityEngine.Object.Destroy(cam.gameObject);}
 }
}
