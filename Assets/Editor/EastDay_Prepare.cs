using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static partial class EastLightEditor {
    public const string OriginalEast="Assets/EastHall/D2Craft.unity";
    static Material Finish(string original,string label,Shader sh,Texture2DArray spec){
        var source=AssetDatabase.LoadAssetAtPath<Material>(original);if(!source)throw new Exception(original);
        var m=new Material(source);var keys=source.shaderKeywords;m.shader=sh;m.shaderKeywords=keys;
        m.SetTexture("_EastGloss",spec);
        foreach(string slot in new[]{"_BaseMap","_MetallicGlossMap","_BumpMap","_OcclusionMap"})
            if(m.GetTexture(slot)!=source.GetTexture(slot)||!m.GetTexture(slot))throw new Exception(slot);
        AssetDatabase.CreateAsset(m,Dir+label+".mat");return m;
    }
    public static void Prepare(){
        var sh=Shader.Find("VanTu/MP1/East veranda daylight");if(!sh||ShaderUtil.ShaderHasError(sh))throw new Exception("east daylight shader did not compile");
        var gloss=new Texture2DArray(64,64,3,TextureFormat.RGBAHalf,true,true){name="East rough reflections",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        for(int k=0;k<3;k++)for(int l=0;l<gloss.mipmapCount;l++)gloss.SetPixelData(File.ReadAllBytes(Path.Combine(Root,"Models/Specular/"+k+"-"+l+".half")),l,k);gloss.Apply(false,true);AssetDatabase.CreateAsset(gloss,Dir+"East gloss.asset");
        var changes=new List<string>();
        foreach(bool close in new[]{false,true}){
            string source=close?OriginalEast:Base,dest=close?East:Main,dir=close?"Finish":"FarFinish";
            var mat=Finish("Assets/EastHall/"+dir+"/Wood.mat",close?"Carved wood":"Proxy wood",sh,gloss);
            var sc=EditorSceneManager.OpenScene(source);if(!EditorSceneManager.SaveScene(sc,dest,true))throw new Exception(dest);sc=EditorSceneManager.OpenScene(dest);
            var receivers=sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>(true)).Where(m=>m.sharedMaterial&&AssetDatabase.GetAssetPath(m.sharedMaterial)=="Assets/EastHall/"+dir+"/Wood.mat").ToList();
            if(receivers.Count!=(close?3:1))throw new Exception("wood receivers "+receivers.Count);foreach(var m in receivers){m.sharedMaterial=mat;changes.Add(dest+" / "+m.name);}
            EditorSceneManager.SaveScene(sc);
        }
        EditorBuildSettings.scenes=new[]{Main,East,Pond}.Select(q=>new EditorBuildSettingsScene(q,true)).ToArray();AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/receivers.txt"),changes);
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(East,true)).Union(AssetDatabase.GetDependencies(Pond,true)).Union(AssetDatabase.GetDependencies("Assets/StoneCourt/Resources/StoneCourtDetail.asset",true)));
    }
}
