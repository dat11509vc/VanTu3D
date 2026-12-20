using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static class InnerRoofEditor {
 public const string Dir="Assets/InnerRoofStudy/",Main=Dir+"MP1Visit.unity";
 public static void Prepare(){
  const string R=InnerRoofCapture.Root;if(AssetDatabase.IsValidFolder(Dir.TrimEnd('/')))throw new Exception("Study exists; preserve it");
  if(!File.Exists(R+"/capture.txt")||!File.Exists(R+"/filter.json"))throw new Exception("Capture/filter incomplete");
  Directory.CreateDirectory(Dir);File.Copy("D:/SOURCE/VanTu3D/Docs/Programme/InnerRoofReflection/Source/InnerReflection.shader",Dir+"InnerReflection.shader");AssetDatabase.Refresh();var shader=Shader.Find("VanTu/MP1/Inner and outer roof reflection");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Shader import");
  var tex=new Texture2DArray(64,64,12,TextureFormat.RGBAHalf,true,true){name="Inner roof radiance",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
  for(int k=0;k<12;k++)for(int m=0;m<tex.mipmapCount;m++){var bytes=File.ReadAllBytes(R+"/Models/gloss-"+k+"-"+m+".half");int n=Math.Max(1,64>>m);if(bytes.Length!=n*n*8)throw new Exception("Array size");tex.SetPixelData(bytes,m,k);}tex.Apply(false,true);AssetDatabase.CreateAsset(tex,Dir+"Inner roof radiance.asset");
  var sc=EditorSceneManager.OpenScene(InnerRoofCapture.Base);var root=GameObject.Find("R35 exterior");var rows=new System.Collections.Generic.List<string>{"renderer,source,replacement"};
  foreach(var tier in new[]{"Low","Mid","Top"}){var r=root.GetComponentsInChildren<MeshRenderer>().Single(x=>x.enabled&&x.name=="Roof"+tier+"__Wood");var old=r.sharedMaterial;if(old.shader.name!="VanTu/MP1/Eave reflected environment")throw new Exception("Unexpected source");var m=new Material(old){name=r.name+" inner and outer reflection"};m.shader=shader;m.SetTexture("_InnerGloss",tex);string path=Dir+r.name+".mat";AssetDatabase.CreateAsset(m,path);r.sharedMaterial=m;rows.Add(r.name+","+AssetDatabase.GetAssetPath(old)+","+path);}
  File.WriteAllLines(R+"/materials.csv",rows);if(!EditorSceneManager.SaveScene(sc,Main,true))throw new Exception("Save candidate");AssetDatabase.SaveAssets();File.WriteAllText(R+"/candidate.txt",Main+"\nThree Wood renderers only; all geometry and other materials retained.");EditorApplication.Exit(0);
 }
}
