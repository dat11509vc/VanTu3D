using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string FruitPlateChild = "MP1 | Stoneware fruit offering";
    const string FruitPlateModel = "SanctuaryFruitPlate";

    public static void InstallFruitPlate()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var apple = AltarMaterial("SanctuaryPolyHavenApple");
        apple.SetFloat("_Smoothness", .52f);
        EditorUtility.SetDirty(apple);
        var surfaces = new[] {
            apple,
            OfferingGlaze("OfferingIvoryGlaze", new Color(.51f, .51f, .43f), .64f),
            OfferingGlaze("OfferingCobaltBand", new Color(.026f, .080f, .155f), .62f),
            OfferingGlaze("OfferingCeramicFoot", new Color(.26f, .19f, .125f), .32f)
        };
        string path = MP6SanctuaryAssets.ModelPath(FruitPlateModel);
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.importAnimation = importer.importCameras = importer.importLights = false;
        foreach (var surface in surfaces)
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), surface.name), surface);
        importer.SaveAndReimport();

        var scene = EditorSceneManager.OpenScene(Scene);
        var altar = CurrentAltar();
        if (!altar.Find(YaleChild))
            throw new InvalidOperationException("Expected the assembled altar.");

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var existing = altar.Find(FruitPlateChild);
        var root = existing ? existing.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(prefab, altar);
        root.name = FruitPlateChild;
        root.transform.SetLocalPositionAndRotation(new Vector3(-.275f, .813f, -.083f), Quaternion.identity);
        MP6SanctuaryAssets.ConfigureLOD(root);
        var group = root.GetComponent<LODGroup>();
        var levels = group.GetLODs();
        levels[0].screenRelativeTransitionHeight = .058f;
        levels[1].screenRelativeTransitionHeight = .019f;
        levels[2].screenRelativeTransitionHeight = .002f;
        group.SetLODs(levels);
        ValidateFruitPlate(altar, root);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the fruit offering placement.");
    }

    static Material OfferingGlaze(string name, Color color, float smoothness)
    {
        string path = FinalSanctuaryFolder + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void ValidateFruitPlate(Transform altar, GameObject root)
    {
        var contact = altar.Find("Furniture contact")?.GetComponent<BoxCollider>();
        var group = root.GetComponent<LODGroup>();
        if (!contact || !contact.enabled || !group || group.lodCount != 3 ||
            root.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new InvalidOperationException("Fruit offering must use the existing altar clearance and three LODs.");

        var near = group.GetLODs()[0].renderers.Single().bounds;
        Vector3 localCenter = altar.InverseTransformPoint(near.center);
        if (near.size.x < .269f || near.size.x > .275f || near.size.y > .118f ||
            Mathf.Abs(localCenter.x) + near.extents.x > .79f ||
            Mathf.Abs(localCenter.z) + near.extents.z > .28f)
            throw new InvalidOperationException("Fruit offering exceeds the inset tabletop.");
        foreach (var level in group.GetLODs())
        {
            var materials = level.renderers.Single().sharedMaterials;
            if (materials.Any(material => !material) || materials.Length != 4 ||
                !materials.Any(material => material.name == "SanctuaryPolyHavenApple" && material.mainTexture))
                throw new InvalidOperationException("Fruit scan texture and ceramic surfaces must be assigned in all LODs.");
        }
        Debug.Log($"Fruit offering: {near.size:F3}, three LODs, fitted within existing altar contact.");
    }

    public static void ReviewFruitPlate() => Review("fruit-plate");

    static IEnumerator CompareFruitPlate(UXApp app)
    {
        var altar = CurrentAltar();
        var offering = altar.Find(FruitPlateChild).gameObject;
        ValidateFruitPlate(altar, offering);
        var comparison = CompareSanctuaryFurnishing(app, offering, "fruit-plate");
        while (comparison.MoveNext()) yield return comparison.Current;
        var camera = app.view;
        Vector3 aim = offering.transform.position + Vector3.up * .06f;
        camera.transform.position = aim + new Vector3(.23f, .29f, -.49f);
        camera.transform.LookAt(aim);
        camera.fieldOfView = 40f;
        Picture(camera, "fruit-plate-close", 1440, 810);
    }
}

