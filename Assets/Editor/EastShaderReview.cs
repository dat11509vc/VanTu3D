using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEditor;using UnityEngine;
public static partial class EastShaderReview {
 public const string Root="D:/SOURCE/VanTu3D/Docs/Programme/EastDaylight/Reports/",Path="Assets/EastDaylight/EastTimber.shader";
 public static string Initialize(string source){
  const string find="static half4 eastDiffuse;";
  if(source.Split(new[]{find},StringSplitOptions.None).Length!=2)throw new Exception("Expected single uninitialized incident term");
  return source.Replace(find,"static half4 eastDiffuse = half4(0,0,0,0);");
 }
 public static string Structured(string source){
  const string a="half mask=influence(p);if(mask<=0)return GlobalIllumination(brdf,coat,coatMask,gi,occ,p,n,view,screenUV);";
  const string b="return EnvironmentBRDF(brdf,d,spec,Pow4(1.-saturate(dot(n,view))))*occ;";
  if(!source.Contains(a)||!source.Contains(b))throw new Exception("Unexpected EastGI source");
  return source.Replace(a,"half mask=influence(p);half3 result=half3(0,0,0);\n    if(mask<=0){result=GlobalIllumination(brdf,coat,coatMask,gi,occ,p,n,view,screenUV);}\n    else {")
   .Replace(b,"result=EnvironmentBRDF(brdf,d,spec,Pow4(1.-saturate(dot(n,view))))*occ;\n    }\n    return result;");
 }
 public static void Compile()=>CompileSet(false);
 public static void CompileStructured()=>CompileSet(true);
 public static void CompileSaved()=>CompileSet(false,true);
 static void CompileSet(bool structured,bool saved=false){
  string label=saved?"saved":structured?"structured":"initialization";
  string output=Root+"shader-"+label+"-compile.csv";if(File.Exists(output))throw new Exception("Preserve shader audit");
  var source=File.ReadAllText(Path);var rows=new List<string>{"version,platform,keywords,success,bytecode_bytes,bytecode_sha256,messages"};
  foreach(var initialized in saved?new[]{false}:new[]{false,true}){
   var text=initialized?(structured?Structured(source):Initialize(source)):source;
   string version=saved?"saved":initialized?label:"control";
   text=text.Replace("VanTu/MP1/East veranda daylight","Hidden/VanTu/Review/"+version);
   var shader=saved?AssetDatabase.LoadAssetAtPath<Shader>(Path):ShaderUtil.CreateShaderAsset(text,false);
   try{
    var pass=ShaderUtil.GetShaderData(shader).GetSubshader(0).GetPass(0);
    foreach(var platform in new[]{UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x,UnityEditor.Rendering.ShaderCompilerPlatform.Vulkan})
    foreach(var extra in new[]{"","EVALUATE_SH_VERTEX LOD_FADE_CROSSFADE _ADDITIONAL_LIGHTS _MAIN_LIGHT_SHADOWS","EVALUATE_SH_VERTEX INSTANCING_ON LOD_FADE_CROSSFADE _ADDITIONAL_LIGHTS _MAIN_LIGHT_SHADOWS_CASCADE","EVALUATE_SH_MIXED _MAIN_LIGHT_SHADOWS_CASCADE _SHADOWS_SOFT_MEDIUM FOG_LINEAR _REFLECTION_PROBE_BLENDING _REFLECTION_PROBE_BOX_PROJECTION"}){
     string[] keys=("_NORMALMAP _METALLICSPECGLOSSMAP _OCCLUSIONMAP "+extra).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
     var result=pass.CompileVariant(UnityEditor.Rendering.ShaderType.Vertex,keys,platform,BuildTarget.Android);var bytes=result.ShaderData??Array.Empty<byte>();
     string hash;using(var h=System.Security.Cryptography.SHA256.Create())hash=BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","");
     string messages=string.Join(" | ",result.Messages.Select(m=>m.severity+":"+m.message)).Replace(",",";").Replace("\r"," ").Replace("\n"," ");
     rows.Add($"{version},{platform},{string.Join(";",keys)},{result.Success&&bytes.Length>0},{bytes.Length},{hash},{messages}");File.WriteAllLines(output,rows);
    }
    File.WriteAllLines(Root+"shader-"+label+"-"+version+"-messages.txt",ShaderUtil.GetShaderMessages(shader).Select(m=>m.severity+":"+m.message));
   }finally{if(!saved)UnityEngine.Object.DestroyImmediate(shader);}
  }
 }
}
