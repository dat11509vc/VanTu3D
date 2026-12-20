using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static partial class PorchEditor {
    public const string Base="Assets/RoofCourses/Courses.unity", Main="Assets/PorchLight/Daylight.unity", Near="Assets/EastHall/D2Craft.unity", Dir="Assets/PorchLight/";
    public static string Root=>Environment.GetEnvironmentVariable("PORCH_ROOT");
    [Serializable] public class SurveyData{public Vector3 towardsSun; public float intensity; public Color sunColor,ambient;public string mode;}
    public static void Survey(){
        EditorSceneManager.OpenScene(Base);var sun=RenderSettings.sun;var data=new SurveyData{towardsSun=-sun.transform.forward,intensity=sun.intensity,sunColor=sun.color,ambient=RenderSettings.ambientLight,mode=RenderSettings.ambientMode.ToString()};
        File.WriteAllText(Path.Combine(Root,"Reports/day.json"),JsonUtility.ToJson(data,true));
        var rows=new List<string>{"root,renderer,material,ymin,ymax"};foreach(var root in new[]{"R35 exterior","R36 exterior workshop"})foreach(var mr in GameObject.Find(root).GetComponentsInChildren<MeshRenderer>())foreach(var m in mr.sharedMaterials)if(m)rows.Add(FormattableString.Invariant($"{root},{mr.name},{AssetDatabase.GetAssetPath(m)},{mr.bounds.min.y:F2},{mr.bounds.max.y:F2}"));
        File.WriteAllLines(Path.Combine(Root,"Reports/receivers.csv"),rows);
    }
}
