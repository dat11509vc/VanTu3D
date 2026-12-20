using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Import authored MP2 art with a shared texture and explicit static LODs.</summary>
public static class MP6SanctuaryAssets
{
    public const string Directory = "Assets/GableApproach/Interior/MP2/SanctuaryFinal";
    public const string Statue = "SanctuaryStatue";
    public const string Altar = "SanctuaryAltar";
    public const string FlowerStand = "SanctuaryFlowerStand";
    static readonly string[] AssetNames = { Statue, Altar, FlowerStand };

    public static void Prepare()
    {
        string texturePath = Directory + "/SanctuarySurface.png";
        if (!File.Exists(texturePath) || AssetNames.Any(n => !File.Exists(ModelPath(n))))
            throw new InvalidOperationException("Sanctuary source art and FBX exports are required.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        bool update = importer.textureType != TextureImporterType.Default || !importer.sRGBTexture ||
            !importer.mipmapEnabled || importer.maxTextureSize != 1024 ||
            importer.wrapMode != TextureWrapMode.Clamp || importer.anisoLevel != 2 ||
            importer.alphaSource != TextureImporterAlphaSource.None;
        if (update)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.anisoLevel = 2;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.SaveAndReimport();
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader || !texture)
            throw new InvalidOperationException("Missing URP Lit or the sanctuary surface atlas.");

        string materialPath = Directory + "/SanctuarySurface.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(shader) { name = "SanctuarySurface" };
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", .12f);
            material.SetFloat("_Smoothness", .35f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            AssetDatabase.CreateAsset(material, materialPath);
        }

        foreach (string name in AssetNames)
        {
            string path = ModelPath(name);
            var model = (ModelImporter)AssetImporter.GetAtPath(path);
            var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), "SanctuarySurface");
            bool remapped = model.GetExternalObjectMap().TryGetValue(key, out var existing) && existing == material;
            if (!remapped || model.importCameras || model.importLights || model.importAnimation ||
                model.isReadable || !model.useFileScale)
            {
                model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                model.materialLocation = ModelImporterMaterialLocation.InPrefab;
                model.AddRemap(key, material);
                model.importCameras = false;
                model.importLights = false;
                model.importAnimation = false;
                model.isReadable = false;
                model.useFileScale = true;
                model.SaveAndReimport();
            }

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var meshes = asset.GetComponentsInChildren<MeshRenderer>(true);
            if (meshes.Length != 3)
                throw new InvalidOperationException($"Expected three LOD renderers in {name}.");
            foreach (var renderer in meshes)
            {
                if (renderer.sharedMaterials.Length != 1 || renderer.sharedMaterial != material)
                    throw new InvalidOperationException($"The sanctuary material failed to remap on {renderer.name}.");
            }
        }
        AssetDatabase.SaveAssets();
    }

    public static string ModelPath(string name) => Directory + "/" + name + ".fbx";

    public static void ConfigureLOD(GameObject instance)
    {
        var renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
        var distances = new[] { .22f, .087f, .012f };
        var levels = new LOD[distances.Length];
        for (int i = 0; i < levels.Length; i++)
        {
            string suffix = "_LOD" + i;
            var renderer = renderers.Single(r => r.name.EndsWith(suffix, StringComparison.Ordinal));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            levels[i] = new LOD(distances[i], new Renderer[] { renderer });
        }
        var group = instance.GetComponent<LODGroup>();
        if (!group) group = instance.AddComponent<LODGroup>();
        group.SetLODs(levels);
        group.RecalculateBounds();
    }
}
