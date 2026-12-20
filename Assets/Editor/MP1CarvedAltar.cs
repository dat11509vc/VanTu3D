using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class MP1InteriorCompletion
{
    const string CarvedAltarModel = "SanctuaryAltarCarved";

    public static void InstallCarvedAltar()
    {
        var prefab = PrepareCeramicAltar(CarvedAltarModel, "SanctuaryMiaVase", "SanctuaryYaleCenser");
        var scene = EditorSceneManager.OpenScene(Scene);
        var altar = CurrentAltar();
        var original = altar.Find(YaleChild);
        if (!original || !original.gameObject.activeSelf)
            throw new InvalidOperationException("The fitted vessel assembly is missing.");
        if (PrefabUtility.GetCorrespondingObjectFromSource(original.gameObject) == prefab)
        {
            ValidateCarvedAltar(altar, original.gameObject);
            return;
        }

        var replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab, altar);
        ConfigureCeramicInstance(replacement, YaleChild);
        ValidateCarvedAltar(altar, replacement);
        var previousBounds = NearAltarBounds(original.gameObject);
        var newBounds = NearAltarBounds(replacement);
        if (Vector3.Distance(previousBounds.min, newBounds.min) > .02f ||
            Vector3.Distance(previousBounds.max, newBounds.max) > .02f)
            throw new InvalidOperationException("The new woodwork or attached vessels exceed the existing assembly envelope.");
        if (original.childCount != 3 ||
            original.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new InvalidOperationException("The previous prefab must only contain the three visual LODs.");

        UnityEngine.Object.DestroyImmediate(original.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the carved altar.");
    }

    static Bounds NearAltarBounds(GameObject root) =>
        root.GetComponent<LODGroup>().GetLODs()[0].renderers.Single().bounds;

    static void ValidateCarvedAltar(Transform altar, GameObject candidate)
    {
        var contact = altar.Find("Furniture contact")?.GetComponent<BoxCollider>();
        var group = candidate.GetComponent<LODGroup>();
        if (!contact || !contact.enabled || contact.center != new Vector3(0,.39f,0) ||
            contact.size != new Vector3(1.65f,.78f,.65f) || !group || group.lodCount != 3 ||
            candidate.GetComponentsInChildren<Collider>(true).Length != 0 ||
            candidate.transform.localPosition != Vector3.zero ||
            candidate.transform.localScale != Vector3.one)
            throw new InvalidOperationException("Unexpected change to the altar placement, LODs or contact collider.");

        foreach (var level in group.GetLODs())
        {
            var renderer = level.renderers.Single();
            var materials = renderer.sharedMaterials;
            if (materials.Length != 3 || materials.Any(m => !m || !m.mainTexture) ||
                !materials.Any(m => m.name == "SanctuaryMiaVase") ||
                !materials.Any(m => m.name == "SanctuaryYaleCenser") ||
                !materials.Any(m => m.name == "SanctuarySurface"))
                throw new InvalidOperationException("The saved altar has lost its scan or lacquer materials.");
        }

        var bounds = NearAltarBounds(candidate);
        Debug.Log($"Carved altar: {bounds.size:F3} m, three LODs, same contact and three bound textures.");
    }

    static void InspectAltarRenderers(Transform altar, bool candidateVisible)
    {
        Bounds contact = altar.Find("Furniture contact").GetComponent<BoxCollider>().bounds;
        contact.Expand(new Vector3(.13f, 1.2f, .14f));
        string[] variants = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
            .Where(renderer => renderer.enabled && !renderer.forceRenderingOff &&
                renderer.name.StartsWith("SanctuaryAltar", StringComparison.Ordinal) &&
                contact.Contains(renderer.bounds.center))
            .Select(renderer => AssetDatabase.GetAssetPath(renderer.GetComponent<MeshFilter>()?.sharedMesh))
            .Distinct()
            .ToArray();
        string expected = MP6SanctuaryAssets.ModelPath(candidateVisible ? CarvedAltarModel : "SanctuaryAltarYale");
        if (variants.Length != 1 || variants[0] != expected)
            throw new InvalidOperationException("Unexpected altar renderers in comparison: " + string.Join(", ", variants));
        Debug.Log($"Only one altar variant visible: {expected}");
    }

    public static void ReviewCarvedAltar() => Review("carved-altar");
}
