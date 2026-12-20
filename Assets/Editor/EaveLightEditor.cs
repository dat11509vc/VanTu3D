using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static class EaveLightEditor {
 public const string Dir="Assets/EaveLightStudy/",Main=Dir+"MP1Visit.unity";public static string Root=>EaveLightCapture.Root;
 static Texture2DArray Array(string label,int size,bool mips,string prefix){var tex=new Texture2DArray(size,size,12,TextureFormat.RGBAHalf,mips,true){name=label,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};for(int k=0;k<12;k++)for(int m=0;m<tex.mipmapCount;m++){var path=Path.Combine(Root,"Models",prefix+"-"+k+(mips?"-"+m:"")+".half");var bytes=File.ReadAllBytes(path);int n=Math.Max(1,size>>m);if(bytes.Length!=n*n*8)throw new Exception("array size");tex.SetPixelData(bytes,m,k);}tex.Apply(false,true);AssetDatabase.CreateAsset(tex,Dir+label+".asset");return tex;}
 public static void Prepare(){if(AssetDatabase.IsValidFolder(Dir.TrimEnd('/')))throw new Exception("Study already exists; no silent overwrite");Directory.CreateDirectory(Dir);File.Copy(Root+"/Source/EaveLight.shader",Dir+"EaveLight.shader");AssetDatabase.Refresh();var shader=Shader.Find("VanTu/MP1/Measured eave environment");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("shader import");
  var gloss=Array("Eave radiance",64,true,"gloss");var diffuse=Array("Eave irradiance",16,false,"diffuse");var scene=EditorSceneManager.OpenScene(EaveLightCapture.Base);if(!EditorSceneManager.SaveScene(scene,Main,true))throw new Exception("copy scene");scene=EditorSceneManager.OpenScene(Main);
  var root=GameObject.Find("R35 exterior");var cache=new Dictionary<(Material,int),Material>();var rows=new List<string>{"renderer,slot,tier,source,replacement"};
  for(int tier=0;tier<3;tier++){var level=new[]{"Low","Mid","Top"}[tier];foreach(var mr in root.GetComponentsInChildren<MeshRenderer>()){
   if(!mr.enabled||!mr.name.StartsWith("Roof"+level+"__"))continue;string kind=mr.name.Split(new[]{"__"},StringSplitOptions.None)[1];if(!new[]{"Tile","Wood","Honey","Redwood"}.Contains(kind))continue;var mats=mr.sharedMaterials;
   for(int slot=0;slot<mats.Length;slot++){if(kind=="Tile"&&slot!=1)continue;var old=mats[slot];if(old.shader.name!="Universal Render Pipeline/Lit")throw new Exception("Unexpected source shader "+old.name);
    if(!cache.TryGetValue((old,tier),out var m)){m=new Material(old){name=level+" "+old.name+" eave environment"};m.shader=shader;m.shaderKeywords=old.shaderKeywords.Where(k=>k!="_ENVIRONMENTREFLECTIONS_OFF").ToArray();if(tier>0)m.EnableKeyword(tier==1?"_EAVE_MIDDLE":"_EAVE_UPPER");m.SetTexture("_EaveGloss",gloss);m.SetTexture("_EaveDiffuse",diffuse);AssetDatabase.CreateAsset(m,Dir+m.name+".mat");cache[(old,tier)]=m;}mats[slot]=m;rows.Add(mr.name+","+slot+","+tier+","+AssetDatabase.GetAssetPath(old)+","+AssetDatabase.GetAssetPath(m));
   }mr.sharedMaterials=mats;
  }}if(rows.Count!=12)throw new Exception("Expected eleven material bindings, actual "+(rows.Count-1));
  File.WriteAllLines(Root+"/Reports/materials.csv",rows);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
}
