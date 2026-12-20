using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static partial class StoneEditor {
    public const string Base="Assets/LotusPond/LotusWalk.unity",Dir="Assets/StoneCourt/",Main=Dir+"StoneWalk.unity",East="Assets/EastHall/D2Craft.unity",Pond="Assets/LotusPond/LotusDetail.unity";
    public static string Root=>Environment.GetEnvironmentVariable("STONE_ROOT");
    public static void Survey(){
        EditorSceneManager.OpenScene(Base);var rows=new List<string>{"parent,name,mesh,materials,xmin,ymin,zmin,xmax,ymax,zmax"};
        foreach(var o in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
            if(!o.enabled||!o.bounds.Intersects(new Bounds(new Vector3(0,2,30),new Vector3(67,9,78))))continue;
            var mf=o.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
            var lo=o.bounds.min;var hi=o.bounds.max;
            rows.Add(FormattableString.Invariant($"{o.transform.parent?.name},{o.name},{mf.sharedMesh.name},{string.Join("|",o.sharedMaterials.Select(m=>m?AssetDatabase.GetAssetPath(m):"-"))},{lo.x:F3},{lo.y:F3},{lo.z:F3},{hi.x:F3},{hi.y:F3},{hi.z:F3}"));
        }
        File.WriteAllLines(Path.Combine(Root,"Reports/receivers.csv"),rows);
    }
}
