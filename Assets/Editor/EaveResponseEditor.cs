using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static class EaveResponseEditor {
 public const string Root=EaveResponseTrial.Root,Dir=EaveResponseTrial.Dir,Main=Dir+"MP1Visit.unity";
 public static void Prepare(){
  if(File.Exists(Main))throw new Exception("Candidate exists; do not overwrite");
  File.Copy(Root+"/Source/Reflection.shader",Dir+"Reflection.shader");AssetDatabase.Refresh();
  var shader=Shader.Find("VanTu/MP1/Eave reflected environment");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("shader");
  if(!AssetDatabase.CopyAsset("Assets/EaveLightStudy/Eave radiance.asset",Dir+"Roof radiance.asset"))throw new Exception("array copy");var tex=AssetDatabase.LoadAssetAtPath<Texture2DArray>(Dir+"Roof radiance.asset");
  var sc=EditorSceneManager.OpenScene(EaveLightCapture.Base);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("scene copy");sc=EditorSceneManager.OpenScene(Main);
  var root=GameObject.Find("R35 exterior");var rows=new List<string>{"renderer,slot,tier,source,replacement"};
  foreach(var line in File.ReadAllLines(EaveLightEditor.Root+"/Reports/materials.csv").Skip(1)){
   var q=line.Split(',');int tier=int.Parse(q[2]),slot=int.Parse(q[1]);var old=AssetDatabase.LoadAssetAtPath<Material>(q[3]);var m=new Material(old){name=q[0]+" reflected environment",shader=shader};
   m.shaderKeywords=old.shaderKeywords.Where(k=>k!="_ENVIRONMENTREFLECTIONS_OFF").ToArray();if(tier>0)m.EnableKeyword(tier==1?"_EAVE_MIDDLE":"_EAVE_UPPER");m.SetTexture("_EaveGloss",tex);
   string path=Dir+m.name+".mat";AssetDatabase.CreateAsset(m,path);var mr=root.GetComponentsInChildren<MeshRenderer>().Single(x=>x.enabled&&x.name==q[0]);var mats=mr.sharedMaterials;mats[slot]=m;mr.sharedMaterials=mats;
   rows.Add(string.Join(",",q.Take(4))+","+path);
  }
  EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();File.WriteAllLines(Root+"/Reports/materials.csv",rows);EditorApplication.Exit(0);
 }
}
