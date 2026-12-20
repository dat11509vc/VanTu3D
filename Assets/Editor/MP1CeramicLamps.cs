using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string CeramicLampSet = "MP1 | Pair of Vietnamese ceramic oil lamp stands";
    const string CeramicLampMesh = "SanctuaryCeramicLamp";

    public static void InstallCeramicLamps()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string path = MP6SanctuaryAssets.ModelPath(CeramicLampMesh);
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.isReadable = false;
        var palette = new[]
        {
            (name: "LampGreyBlueGlaze", color: new Color(.063f, .109f, .102f), smoothness: .56f),
            (name: "LampRaisedGlaze", color: new Color(.124f, .163f, .130f), smoothness: .53f),
            (name: "LampUnglazedClay", color: new Color(.209f, .150f, .093f), smoothness: .38f)
        };
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var entry in palette)
        {
            string materialPath = FinalSanctuaryFolder + entry.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(shader) { name = entry.name };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetColor("_BaseColor", entry.color);
            material.SetFloat("_Smoothness", entry.smoothness);
            EditorUtility.SetDirty(material);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), entry.name), material);
        }
        importer.SaveAndReimport();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var scene = EditorSceneManager.OpenScene(Scene);
        var sanctuary = GameObject.Find(FinalSanctuaryRoot).transform;
        if (sanctuary.Find(CeramicLampSet) || !sanctuary.Find("SanctuaryStatue"))
            throw new InvalidOperationException("Expected an empty position beside the installed sanctuary statue.");

        Vector3 datum = GameObject.Find("A | future artwork placement datum").transform.position;
        var group = new GameObject(CeramicLampSet);
        group.transform.SetParent(sanctuary, false);
        foreach (int side in new[] { -1, 1 })
        {
            var stand = (GameObject)PrefabUtility.InstantiatePrefab(model, group.transform);
            stand.name = side < 0 ? "Ceramic oil dish and stand - west" : "Ceramic oil dish and stand - east";
            stand.transform.SetPositionAndRotation(datum + new Vector3(side * 1.30f, -.001f, -.77f), Quaternion.identity);
            MP6SanctuaryAssets.ConfigureLOD(stand);
        }

        ValidateCeramicLamps(group);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the ceramic lamp pair.");
    }

    public static void ReviewCeramicLamps() => Review("ceramic-lamps");

    static IEnumerator CompareCeramicLamps(UXApp app)
    {
        var lamps = GameObject.Find(CeramicLampSet);
        ValidateCeramicLamps(lamps);
        return CompareSanctuaryFurnishing(app, lamps, "ceramic-lamps", true);
    }

    static void ValidateCeramicLamps(GameObject group)
    {
        var lodGroups = group.GetComponentsInChildren<LODGroup>();
        if (lodGroups.Length != 2 || group.GetComponentsInChildren<Collider>(true).Length != 0 ||
            group.GetComponentsInChildren<Light>(true).Length != 0)
            throw new InvalidOperationException("Expected two unlit lamp stands within the existing sanctuary barrier.");

        Vector3 datum = GameObject.Find("A | future artwork placement datum").transform.position;
        var midpoints = lodGroups.Select(lod => lod.transform.position).OrderBy(p => p.x).ToArray();
        if (Mathf.Abs(midpoints[0].x + midpoints[1].x - 2 * datum.x) > .002f ||
            midpoints.Any(p => Mathf.Abs(p.y - datum.y) > .003f || Mathf.Abs(p.z - (datum.z - .77f)) > .002f))
            throw new InvalidOperationException("Lamp stands must rest at matched positions on the existing plinth.");

        foreach (var lod in lodGroups)
        {
            if (lod.lodCount != 3 || lod.size < .74f || lod.size > .75f)
                throw new InvalidOperationException("Unexpected ceramic lamp scale or LOD count.");
            foreach (var level in lod.GetLODs())
            {
                var renderer = level.renderers.Single();
                if (renderer.sharedMaterials.Length != 3 ||
                    renderer.sharedMaterials.Any(material => !material || !material.name.StartsWith("Lamp")))
                    throw new InvalidOperationException("Ceramic materials failed to remap.");
                var bounds = renderer.bounds;
                if (bounds.min.z < 47.06f || bounds.max.z > 49.26f || Mathf.Abs(bounds.min.y - datum.y) > .004f)
                    throw new InvalidOperationException("A lamp is outside the plinth or does not rest on the top.");
            }
        }
        Debug.Log("Ceramic lamps: two 0.744 m stands, three LODs each, no added light or collider.");
    }
}