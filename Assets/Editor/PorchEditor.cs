using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
public static partial class PorchEditor {
    [Serializable] public class Field{public int[] size;public float scale;public float[] chroma;}
    static Texture3D Volume(string name,Field spec){
        var q=spec.size;var tex=new Texture3D(q[0],q[1],q[2],TextureFormat.RGBA32,false){name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var raw=File.ReadAllBytes(Path.Combine(Root,"Models/"+name+".rgba"));if(raw.Length!=4*q[0]*q[1]*q[2])throw new Exception(name);
        tex.SetPixelData(raw,0);tex.Apply(false,true);AssetDatabase.CreateAsset(tex,Dir+name+".asset");return tex;
    }
    static Texture2DArray Specular(){
        var tex=new Texture2DArray(64,64,5,TextureFormat.RGBAHalf,true,true){name="Porch radiance",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
        for(int k=0;k<5;k++)for(int level=0;level<tex.mipmapCount;level++)tex.SetPixelData(File.ReadAllBytes(Path.Combine(Root,"Models/Specular/"+k+"-"+level+".half")),level,k);
        tex.Apply(false,true);AssetDatabase.CreateAsset(tex,Dir+"Radiance.asset");return tex;
    }
    public static void Prepare(){
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();var scene=EditorSceneManager.OpenScene(Base);
        var shader=Shader.Find("VanTu/MP1/Timber in reflected daylight");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Wood shader did not import");
        var f=JsonUtility.FromJson<Field>(File.ReadAllText(Path.Combine(Root,"Reports/field.json")));var pos=Volume("Facing",f);var neg=Volume("Away",f);
        var spec=Specular();var set=new HashSet<string>{"Core Wood","Core Redwood","Core Honey","Redwood","Honey","Timber","Deepwood"};var palette=new Dictionary<Material,Material>();var rows=new List<string>{"root,renderer,source,replacement"};
        foreach(var root in new[]{"R35 exterior","R36 exterior workshop"})foreach(var mr in GameObject.Find(root).GetComponentsInChildren<MeshRenderer>()){
            if(!mr.enabled||mr.bounds.min.y>12.3f||mr.name.StartsWith("Roof"))continue;
            var array=mr.sharedMaterials;bool changed=false;
            for(int i=0;i<array.Length;i++){var old=array[i];if(!old||!set.Contains(old.name)||!AssetDatabase.GetAssetPath(old).StartsWith("Assets/R36/"))continue;
                if(!palette.TryGetValue(old,out var m)){
                    m=new Material(old);string[] keywords=old.shaderKeywords;if(!old.IsKeywordEnabled("_ENVIRONMENTREFLECTIONS_OFF"))throw new Exception(old.name+" already has a reflection environment");m.shader=shader;m.shaderKeywords=keywords;m.SetTexture("_PorchRadiance",spec);m.SetTexture("_Facing",pos);m.SetTexture("_Away",neg);m.name=old.name+" in daylight";
                    AssetDatabase.CreateAsset(m,Dir+m.name+".mat");palette.Add(old,m);
                }array[i]=m;changed=true;rows.Add(root+","+mr.name+","+AssetDatabase.GetAssetPath(old)+","+AssetDatabase.GetAssetPath(m));
            }
            if(changed)mr.sharedMaterials=array;
        }
        if(palette.Count!=7)throw new Exception("Unexpected receiver palette "+palette.Count);
        EditorSceneManager.SaveScene(scene,Main);AssetDatabase.SaveAssets();File.WriteAllLines(Path.Combine(Root,"Reports/changed.csv"),rows);
        File.WriteAllLines(Path.Combine(Root,"Reports/deps.txt"),AssetDatabase.GetDependencies(Main,true).Union(AssetDatabase.GetDependencies(Near,true)));
    }
    public static void Build(){
        var t=NamedBuildTarget.Android;EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Main,true),new EditorBuildSettingsScene(Near,true)};PlayerSettings.Android.bundleVersionCode=5;PlayerSettings.productName="Vân Tự MP1";PlayerSettings.SetApplicationIdentifier(t,"com.vantu.mp1.arrival");PlayerSettings.SetScriptingBackend(t,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;EditorUserBuildSettings.buildAppBundle=false;
        var res=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Main,Near},target=BuildTarget.Android,options=BuildOptions.Development,locationPathName=Path.Combine(Root,"Builds/VanTu_MP1_Daylight_ARM64.apk")}).summary;File.WriteAllText(Path.Combine(Root,"Reports/build.txt"),res.result+" errors="+res.totalErrors+" warnings="+res.totalWarnings);if(res.result!=BuildResult.Succeeded)throw new Exception("Android build");
    }
}
