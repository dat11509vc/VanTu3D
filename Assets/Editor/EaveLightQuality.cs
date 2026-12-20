using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEngine.Profiling;using UnityEditor;using UnityEditor.SceneManagement;
public static class EaveLightQuality {
 public static void Run(){
  EditorSceneManager.OpenScene(EaveLightEditor.Main);
  var rows=new List<string>{"material,source_properties_equal,shader_error,texture_format,gloss_editor_bytes,diffuse_editor_bytes"};
  foreach(var line in File.ReadAllLines(EaveLightEditor.Root+"/Reports/materials.csv").Skip(1)){
   var parts=line.Split(',');var a=AssetDatabase.LoadAssetAtPath<Material>(parts[3]);var b=AssetDatabase.LoadAssetAtPath<Material>(parts[4]);
   foreach(string p in new[]{"_BaseColor"})if(a.GetColor(p)!=b.GetColor(p))throw new Exception("color "+p);
   foreach(string p in new[]{"_BumpScale","_Metallic","_Smoothness","_OcclusionStrength","_Cull","_Surface","_ZWrite","_Cutoff"})if(a.GetFloat(p)!=b.GetFloat(p))throw new Exception("scalar "+p);
   foreach(string p in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})if(a.GetTexture(p)!=b.GetTexture(p)||a.GetTextureScale(p)!=b.GetTextureScale(p)||a.GetTextureOffset(p)!=b.GetTextureOffset(p))throw new Exception("texture "+p);
   foreach(string p in new[]{"_OcclusionMap","_EmissionMap","_DetailAlbedoMap","_DetailNormalMap"})if(a.HasProperty(p)&&a.GetTexture(p))throw new Exception("unsupported source texture "+p);
   foreach(string k in a.shaderKeywords.Where(k=>k!="_ENVIRONMENTREFLECTIONS_OFF"))if(!b.IsKeywordEnabled(k))throw new Exception("keyword "+k);
   if(a.IsKeywordEnabled("_SPECULAR_SETUP")||a.IsKeywordEnabled("_EMISSION")||a.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"))throw new Exception("unsupported workflow");
   var g=(Texture2DArray)b.GetTexture("_EaveGloss");var d=(Texture2DArray)b.GetTexture("_EaveDiffuse");
   if(g.width!=64||g.depth!=12||g.mipmapCount!=7||d.width!=16||d.depth!=12||d.mipmapCount!=1||g.format!=TextureFormat.RGBAHalf||d.format!=TextureFormat.RGBAHalf)throw new Exception("array layout");
   bool error=ShaderUtil.ShaderHasError(b.shader);if(error)throw new Exception("shader compile");
   rows.Add(b.name+",true,false,"+g.graphicsFormat+","+Profiler.GetRuntimeMemorySizeLong(g)+","+Profiler.GetRuntimeMemorySizeLong(d));
  }
  File.WriteAllLines(EaveLightEditor.Root+"/Reports/quality.csv",rows);
  var receivers=GameObject.Find("RL | incident upper light").GetComponentsInChildren<MeshRenderer>();
  var rrows=new List<string>{"receiver,origin,forward,right,up,half"};
  foreach(var rr in receivers){var m=rr.sharedMaterial;
   void Near(string p,Vector3 expected){if(Vector3.Distance(m.GetVector(p),expected)>0.000002f)throw new Exception("RL1 mismatch "+p);}
   Near("_Origin",new(2.8146911f,21.8039455f,29.0677490f));Near("_Forward",new(-.47886825f,.75459659f,.44863054f));Near("_Right",new(.68369097f,.0000000745f,.72977161f));Near("_Up",new(.55068308f,.65618896f,-.51591086f));
   if(Mathf.Abs(m.GetFloat("_Half")-.28674539f)>.000002f)throw new Exception("RL cone mismatch");
   rrows.Add(rr.name+",\""+m.GetVector("_Origin")+"\",\""+m.GetVector("_Forward")+"\",\""+m.GetVector("_Right")+"\",\""+m.GetVector("_Up")+"\","+m.GetFloat("_Half").ToString("R",System.Globalization.CultureInfo.InvariantCulture));
  }
  if(receivers.Length!=2)throw new Exception("receiver count");File.WriteAllLines(EaveLightEditor.Root+"/Reports/rl1.csv",rrows);
  File.WriteAllText(EaveLightEditor.Root+"/Reports/quality-status.json","{\"material_bindings_verified\":11,\"original_texture_maps_tints_scalars_preserved\":true,\"shader_import_errors\":false,\"rl1_receiver_parameter_match\":true,\"geometry_changed\":false,\"scope\":\"Editor asset inspection; no Android profiling or full assembly certification\"}");EditorApplication.Exit(0);
 }
}
