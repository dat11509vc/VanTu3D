using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string EwerMesh = "SanctuaryMiaWaterEwer";
    const string EwerChild = "MP1 | Vietnamese celadon water ewer";

    public static void InstallWaterEwer()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var surfaces = new[] { AltarMaterial("SanctuaryMiaEwerBody"), AltarMaterial("SanctuaryMiaEwerLid") };
        foreach (var surface in surfaces)
        {
            surface.SetFloat("_Smoothness", .42f);
            EditorUtility.SetDirty(surface);
        }
        string path = MP6SanctuaryAssets.ModelPath(EwerMesh);
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        foreach (var surface in surfaces)
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), surface.name), surface);
        importer.SaveAndReimport();

        var scene = EditorSceneManager.OpenScene(Scene);
        var altar = CurrentAltar();
        if (!altar.Find(YaleChild) || altar.Find(EwerChild))
            throw new InvalidOperationException("Expected the installed Yale altar and an empty ewer position.");

        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), altar);
        root.name = EwerChild;
        root.transform.SetLocalPositionAndRotation(new Vector3(.272f, .812f, .105f), Quaternion.identity);
        MP6SanctuaryAssets.ConfigureLOD(root);
        var group = root.GetComponent<LODGroup>();
        var levels = group.GetLODs();
        levels[0].screenRelativeTransitionHeight = .058f;
        levels[1].screenRelativeTransitionHeight = .019f;
        levels[2].screenRelativeTransitionHeight = .002f;
        group.SetLODs(levels);
        group.RecalculateBounds();
        ValidateWaterEwer(root);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the ewer placement.");
    }

    public static void ReviewWaterEwer() => Review("water-ewer");

    static void ValidateWaterEwer(GameObject root)
    {
        if (root.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new InvalidOperationException("The ewer must stay within the existing altar clearance.");
        var group = root.GetComponent<LODGroup>();
        if (group.lodCount != 3 || group.size < .17f || group.size > .19f)
            throw new InvalidOperationException("Unexpected ewer scale or number of LODs.");
        foreach (LOD level in group.GetLODs())
        {
            var materials = level.renderers.Single().sharedMaterials;
            if (materials.Length != 2 || materials.Any(material =>
                !material || !material.mainTexture || !material.name.StartsWith("SanctuaryMiaEwer")))
                throw new InvalidOperationException("Both scanned surfaces must be assigned in every LOD.");
        }
        Debug.Log($"Mia 33200: {group.lodCount} LODs, world size {group.size:F3} m, no added collider.");
    }

    static IEnumerator CompareWaterEwer(UXApp app)
    {
        var altar = CurrentAltar();
        var ewer = altar.Find(EwerChild).gameObject;
        ValidateWaterEwer(ewer);
        return CompareSanctuaryFurnishing(app, ewer, "mia-ewer");
    }

    static IEnumerator CompareSanctuaryFurnishing(UXApp app, GameObject furnishing, string label, bool wideDetail = false)
    {
        var camera = app.view;
        var altar = CurrentAltar();
        Vector3 aim = altar.TransformPoint(new Vector3(0, .93f, 0));
        foreach (var view in new[]
        {
            (name: "door", pos: new Vector3(0, 5.265f, 25f), aim: new Vector3(0, 6.65f, 48.8f), fov: 55f),
            (name: "near", pos: new Vector3(.85f, 5.265f, 43.8f), aim: aim, fov: 48f),
            (name: "detail", pos: aim + (wideDetail ? new Vector3(.30f, .66f, -2.65f) : new Vector3(.60f, .33f, -1.90f)), aim: aim, fov: wideDetail ? 50f : 41f)
        })
        {
            foreach (bool visible in new[] { false, true })
            {
                furnishing.SetActive(visible);
                yield return null;
                camera.transform.position = view.pos;
                camera.transform.LookAt(view.aim);
                camera.fieldOfView = view.fov;
                Picture(camera, label + "-" + view.name + (visible ? "-after" : "-before"), 1440, 810);
            }
        }
    }
}