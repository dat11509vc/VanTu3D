using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string OriginalFruitFolder = FinalSanctuaryFolder + "OriginalOfferings/";
    const string OriginalFruitName = "MP1 | Original fruit scans for review";

    public static void InstallAndReviewOriginalFruit()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var materials = new[] {
            PrepareFruitMaterial("food_pomegranate_01"),
            PrepareFruitMaterial("food_lychee_01")
        };

        var scene = EditorSceneManager.OpenScene(Scene);
        var plate = CurrentAltar().Find(FruitPlateChild);
        if (!plate) throw new InvalidOperationException("Missing existing offering plate.");
        var installed = plate.Find(OriginalFruitName);
        if (installed) UnityEngine.Object.DestroyImmediate(installed.gameObject);
        var group = new GameObject(OriginalFruitName);
        group.transform.SetParent(plate, false);

        var tray = plate.GetComponent<LODGroup>().GetLODs()[0].renderers.Single();
        group.layer = tray.gameObject.layer;
        var probe = tray.gameObject.AddComponent<MeshCollider>();
        probe.sharedMesh = tray.GetComponent<MeshFilter>().sharedMesh;
        try
        {
            PlaceFruit(group.transform, probe, "food_pomegranate_01", materials[0], 8142, .086f,
                new Vector2(-.002f, .006f), 19);
            PlaceFruit(group.transform, probe, "food_lychee_01", materials[1], 6783, .037f,
                new Vector2(-.074f, -.068f), 74);
            PlaceFruit(group.transform, probe, "food_lychee_01", materials[1], 6783, .035f,
                new Vector2(-.096f, -.040f), 128);
        }
        finally { UnityEngine.Object.DestroyImmediate(probe); }

        if (group.GetComponentsInChildren<Collider>().Length != 0)
            throw new InvalidOperationException("The placement must stay inside the existing furniture.");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Offering instance save failed.");

        const string notices = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string credit = "Food Pomegranate 01 and Food Lychee 01 — Oliver Harries / Poly Haven";
        if (!File.ReadAllText(notices).Contains(credit))
            File.AppendAllText(notices, "\n" + credit +
                "\nSources: https://polyhaven.com/a/food_pomegranate_01\nhttps://polyhaven.com/a/food_lychee_01\n" +
                "CC0 1.0 https://creativecommons.org/publicdomain/zero/1.0/\n" +
                "Original scans placed with uniform instance scale and rotation. FBX and Unity smoothness channel mappings for import.\n");
        Review("original-fruit");
    }

    static Material PrepareFruitMaterial(string source)
    {
        string prefix = OriginalFruitFolder + source;
        var normalPath = prefix + "_nor_gl_1k.jpg";
        var normal = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        var smoothPath = prefix + "_metallic_smoothness.png";
        var smoothness = (TextureImporter)AssetImporter.GetAtPath(smoothPath);
        if (normal.textureType != TextureImporterType.NormalMap)
        {
            normal.textureType = TextureImporterType.NormalMap;
            normal.SaveAndReimport();
        }
        if (smoothness.sRGBTexture)
        {
            smoothness.sRGBTexture = false;
            smoothness.alphaSource = TextureImporterAlphaSource.FromInput;
            smoothness.SaveAndReimport();
        }
        var material = AssetDatabase.LoadAssetAtPath<Material>(prefix + ".mat");
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = source };
            AssetDatabase.CreateAsset(material, prefix + ".mat");
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_diff_1k.jpg"));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(smoothPath));
        material.SetFloat("_Smoothness", 1f);
        material.SetFloat("_Cull", 0);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    static void PlaceFruit(Transform parent, Collider tray, string source, Material material, int expectedTriangles,
        float width, Vector2 center, float yaw)
    {
        var path = OriginalFruitFolder + source + ".fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        var meshRenderer = instance.GetComponentsInChildren<MeshRenderer>().Single();
        foreach (var child in instance.GetComponentsInChildren<Transform>())
            child.gameObject.layer = parent.gameObject.layer;
        var filter = meshRenderer.GetComponent<MeshFilter>();
        var mesh = filter.sharedMesh;
        if (mesh.triangles.Length / 3 != expectedTriangles || mesh.uv.Length != mesh.vertexCount)
            throw new InvalidOperationException("The imported model lost triangles or UVs: " + source);
        meshRenderer.sharedMaterial = material;
        var span = meshRenderer.bounds.size;
        instance.transform.localScale *= width / Mathf.Max(span.x, span.z);
        instance.transform.localRotation = Quaternion.Euler(0, yaw, 0) * instance.transform.localRotation;
        var centroid = parent.InverseTransformPoint(meshRenderer.bounds.center);
        instance.transform.localPosition = new Vector3(center.x-centroid.x, 0, center.y-centroid.z);

        // Place the lowest contacting points on the original dish or apples.
        // The collider is a temporary editor probe. It is removed before save.
        float lift = float.NegativeInfinity;
        foreach (var vertex in mesh.vertices)
        {
            var point = filter.transform.TransformPoint(vertex);
            if (tray.Raycast(new Ray(new Vector3(point.x, parent.position.y+.40f, point.z), Vector3.down),
                out var contact, .42f))
                lift = Mathf.Max(lift,contact.point.y-point.y);
        }
        if (float.IsInfinity(lift) || lift > .20f)
            throw new InvalidOperationException("No plausible support surface for " + source);
        instance.transform.localPosition += Vector3.up * (lift + .0004f);
        if (meshRenderer.bounds.size.y < width * .55f || meshRenderer.bounds.size.y > width * 1.8f)
            throw new InvalidOperationException("Incorrect import scale for " + source + ": " + meshRenderer.bounds.size);
        if (Vector2.Distance(center, Vector2.zero) + width*.53f > .133f)
            throw new InvalidOperationException("The fruit would overhang the existing dish: " + source);
        Debug.Log($"ORIGINAL FRUIT {source} {expectedTriangles} triangles, {meshRenderer.bounds.size:F3} m, dish contact height {lift:F3} m.");
    }

    static IEnumerator CompareOriginalFruit(UXApp app)
    {
        var plate = CurrentAltar().Find(FruitPlateChild);
        var candidate = plate.Find(OriginalFruitName).gameObject;
        if (candidate.GetComponentsInChildren<MeshRenderer>().Length != 3)
            throw new InvalidOperationException("Saved offering is incomplete.");
        var compare = CompareSanctuaryFurnishing(app, candidate, "original-fruit");
        while (compare.MoveNext()) yield return compare.Current;
        var camera = app.view;
        var aim = plate.position + Vector3.up * .065f;
        foreach (bool visible in new[] { false, true })
        {
            candidate.SetActive(visible);
            yield return null;
            camera.transform.position = aim + new Vector3(.14f,.24f,-.41f);
            camera.transform.LookAt(aim);
            camera.fieldOfView = 43;
            Picture(camera, "original-fruit-close-" + (visible ? "after" : "before"), 1440,810);
        }
        Debug.Log("ORIGINAL FRUIT PLAY MODE COMPLETE.");
    }
}
