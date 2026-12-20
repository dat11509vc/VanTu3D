using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MP1AlphaLighting
{
    const string ScenePath = "Assets/GableApproach/MP1Visit.unity";
    const string Folder = "Assets/GableApproach/Interior/AlphaDaylight";
    const string Prefix = "Alpha daylight ";
    const string Evidence = "D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/";
    static readonly Dictionary<string,float> Interior = new()
    {
        ["CB1 Shaft"]=1.58f, ["CB1 Foot"]=1.23f, ["CB1 Pavers"]=1.20f,
        ["SP1 Shaft"]=1.52f, ["SP1 Foot"]=1.18f, ["SP1 FootFar"]=1.18f,
        ["FF1 | lateral timber frame"]=1.60f, ["UF1 | central timber rise"]=1.60f,
        ["HB1 Lime"]=1.38f, ["Rear continuous inner lime"]=1.38f,
        ["HB1 Stone"]=1.24f, ["Rear inner plinth"]=1.24f,
        ["SA1 Clay"]=1.20f, ["SA1 diagonal field"]=1.20f, ["SA1 Stone"]=1.17f,
        ["Column heads and profiled braces"]=1.16f, ["West lateral rafters and boards"]=1.16f,
        ["East lateral rafters and boards"]=1.16f, ["Rear bay wall frame and head rails"]=1.16f,
        ["West longitudinal ledgers"]=1.16f, ["East longitudinal ledgers"]=1.16f,
        ["Rear architectural stone podium"]=1.14f
    };

    static Material Adjust(Material source,float scale)
    {
        string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
        string name=Prefix+guid+" "+Mathf.RoundToInt(scale*100);
        string path=Folder+"/"+name+".mat";
        var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(existing)return existing;
        var result=new Material(source){name=name};
        if(result.HasProperty("_Gain"))
            result.SetFloat("_Gain",source.GetFloat("_Gain")*scale);
        else if(result.HasProperty("_Pigment"))
        {
            Vector4 color=source.GetVector("_Pigment");
            result.SetVector("_Pigment",new Vector4(color.x*scale,color.y*scale,color.z*scale,color.w));
        }
        else if(result.shader.name=="VanTu/Interior/Architectural finish")
        {
            var color=source.GetColor("_Tint");
            result.SetColor("_Tint",new Color(color.r*scale,color.g*scale,color.b*scale,color.a));
        }
        else
        {
            UnityEngine.Object.DestroyImmediate(result);
            return source;
        }
        AssetDatabase.CreateAsset(result,path);
        return result;
    }

    public static void Apply()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        if(AssetDatabase.IsValidFolder(Folder))throw new Exception("Alpha daylight is already integrated");
        AssetDatabase.CreateFolder("Assets/GableApproach/Interior","AlphaDaylight");
        var rows=new List<string>();
        foreach(var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
        {
            float scale=0;
            if(!Interior.TryGetValue(renderer.name,out scale))
            {
                if(renderer.name.StartsWith("Rear inner plinth "))scale=1.24f;
                else if(renderer.transform.parent && renderer.transform.parent.name=="UF1 | central timber rise")scale=1.60f;
                else if(renderer.transform.parent && renderer.transform.parent.name=="FF1 | lateral timber frame")scale=1.60f;
                else continue;
            }
            var b=renderer.bounds;
            if(b.min.x<-24.2f||b.max.x>24.2f||b.min.z<25.25f||b.max.z>49.40f)continue;
            var original=renderer.sharedMaterials;
            var adjusted=original.Select(m=>m?Adjust(m,scale):m).ToArray();
            if(original.SequenceEqual(adjusted))continue;
            renderer.sharedMaterials=adjusted;
            rows.Add(renderer.name+"\t"+scale+"\t"+string.Join(" | ",original.Select(AssetDatabase.GetAssetPath)));
        }
        if(rows.Count<12)throw new Exception("Missing interior receiver assignments: "+rows.Count);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save Alpha daylight");
        File.WriteAllLines(Evidence+"alpha-daylight-receivers.tsv",rows);
    }

    public static void Complete()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var limeFilter=GameObject.Find("NTFar__Lime").GetComponent<MeshFilter>();
        var lime=limeFilter.GetComponent<MeshRenderer>().bounds;
        // AncestorCourt places the building at site 228 and the closed facade at -1.04.
        // The combined lime mesh also includes the forward gable shoulders.
        const float wallZ=228f-1.04f-148f;
        bool matched=limeFilter.sharedMesh.vertices.Select(limeFilter.transform.TransformPoint)
            .Any(v=>Mathf.Abs(v.z-wallZ)<.003f && Mathf.Abs(v.x)<12 && v.y>1 && v.y<4.6f);
        if(!matched||lime.size.x<24f||lime.size.x>27f)
            throw new Exception("Cannot match the closed NT1 facade plane "+lime);
        const string boundName="NT1 front wall camera bound";
        if(GameObject.Find(boundName))throw new Exception("NT1 camera bound already present");
        var facade=GameObject.CreatePrimitive(PrimitiveType.Cube);
        facade.name=boundName;
        facade.transform.SetParent(GameObject.Find("MP1 | NT1 north hall and approaches").transform);
        // Closed facade only. Keep the porch and ramp out of this camera volume.
        float front=wallZ-.13f;
        facade.transform.position=new Vector3(lime.center.x,2.45f,front+.19f);
        facade.transform.localScale=new Vector3(lime.size.x,4.0f,.38f);
        UnityEngine.Object.DestroyImmediate(facade.GetComponent<Collider>());
        var proxy=facade.GetComponent<MeshRenderer>();
        proxy.enabled=false;
        proxy.sharedMaterial=null;
        var clearance=UnityEngine.Object.FindAnyObjectByType<SiteCameraClearance>();
        clearance.obstacles=clearance.obstacles.Append(facade.GetComponent<MeshFilter>()).ToArray();

        foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{Folder}))
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if(!int.TryParse(material.name.Split(' ').Last(),out int level)||level<150||
                !material.HasProperty("_Tint"))continue;
            Color value=material.GetColor("_Tint");
            material.SetColor("_Tint",new Color(value.r*1.20f,value.g*1.20f,value.b*1.20f,value.a));
            EditorUtility.SetDirty(material);
        }

        // The v65 infill has a thick envelope, so it was excluded by the interior-only
        // generic bounds guard. It uses the same diffuse calibration as the adjacent HB1 lime.
        var panel=GameObject.Find("Rear continuous inner lime").GetComponent<MeshRenderer>();
        if(panel.bounds.min.z<49.27f||panel.bounds.max.z>49.73f)
            throw new Exception("Unexpected rear infill position");
        var source=panel.sharedMaterial;
        panel.sharedMaterial=Adjust(source,1.38f);
        File.AppendAllText(Evidence+"alpha-daylight-receivers.tsv",
            panel.name+"\t1.38\t"+AssetDatabase.GetAssetPath(source)+Environment.NewLine);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save camera and rear calibration");
        File.WriteAllText(Evidence+"alpha-nt1-camera-binding.txt",
            $"Existing NT1 lime bounds {lime}\nCamera-only facade {proxy.bounds}\n");
    }

    public static Action RestoreBaselineForCapture()
    {
        var original=new Dictionary<MeshRenderer,Material[]>();
        foreach(var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
        {
            var materials=renderer.sharedMaterials;
            if(!materials.Any(m=>m&&m.name.StartsWith(Prefix)))continue;
            original.Add(renderer,materials);
            renderer.sharedMaterials=materials.Select(m=>
            {
                if(!m||!m.name.StartsWith(Prefix))return m;
                string guid=m.name.Substring(Prefix.Length,32);
                return AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            }).ToArray();
        }
        return ()=>{foreach(var entry in original)if(entry.Key)entry.Key.sharedMaterials=entry.Value;};
    }
}
