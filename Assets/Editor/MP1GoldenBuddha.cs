using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string GoldenModel = "GoldenBuddha_74";
    const string GoldenMaterial = "GoldenBuddha_WarmGold";
    const string GoldenFill = "Sanctuary | neutral doorway fill for gold statue";
    const int GoldenTriangles = 1599780;

    public static void ReviewGoldenBuddha() => Review("golden-buddha");

    public static void InstallAndReviewGoldenBuddha()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string path = MP6SanctuaryAssets.ModelPath(GoldenModel);
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.importAnimation = importer.importCameras = importer.importLights = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.weldVertices = false;
        importer.indexFormat = ModelImporterIndexFormat.UInt32;
        importer.isReadable = true;
        importer.SaveAndReimport();

        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var scene = EditorSceneManager.OpenScene(Scene);
        var root = GameObject.Find(FinalSanctuaryRoot).transform;
        var old = root.Find("SanctuaryStatue");
        var statue = (GameObject)PrefabUtility.InstantiatePrefab(source, root);
        // FBX may retain a conversion on its root. Preserve it with the facing turn.
        var rotation = Quaternion.Euler(0, 180, 0) * statue.transform.rotation;
        statue.transform.SetPositionAndRotation(new Vector3(0, 3.966f, 47.138f), rotation);

        var renderer = statue.GetComponentsInChildren<MeshRenderer>().Single();
        var filter = renderer.GetComponent<MeshFilter>();
        if (filter.sharedMesh.GetIndexCount(0)/3 != GoldenTriangles)
            throw new InvalidOperationException("Triangle count differs from the selected Blender statue.");
        CheckGoldenFit(filter);
        renderer.sharedMaterial = PrepareGoldenMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.gameObject.layer = 19;
        var lod = statue.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(.004f, new Renderer[] { renderer }) });
        lod.RecalculateBounds();
        if (!old || old.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new InvalidOperationException("Expected a visual-only predecessor.");
        UnityEngine.Object.DestroyImmediate(old.gameObject);
        statue.name = "SanctuaryStatue";
        PlaceGoldenLight(root.Find(SanctuaryKey).GetComponent<Light>(), statue.transform.position,
            new Vector3(-2.10f, 6.3f, -5.9f), new Vector3(0,4.0f,-.7f), new Color(1f,.95f,.88f), 23f);
        var fill = root.Find(GoldenFill)?.GetComponent<Light>();
        if (!fill)
        {
            fill = new GameObject(GoldenFill).AddComponent<Light>();
            fill.transform.SetParent(root, false);
        }
        PlaceGoldenLight(fill, statue.transform.position,
            new Vector3(1.2f,3.4f,-6.0f), new Vector3(0,3.8f,-.6f), new Color(.97f,.99f,1f), 18f);
        var experience = UnityEngine.Object.FindAnyObjectByType<TempleExperience>();
        var observation = experience.spots.Single(s => s.id == "sanctuary-view");
        // Keep the visitor at the existing observation marker. The higher artwork
        // needs an eye-height camera farther back to see over its lotus petals.
        observation.pitch = -12f;
        observation.viewDistance = 5.83f;
        observation.viewLift = 1.36f;
        EditorUtility.SetDirty(experience);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Failed to save the gold statue.");

        // Release the CPU mesh copy for play. The fit was measured from raw imported vertices.
        importer.isReadable = false;
        importer.SaveAndReimport();
        WriteGoldenCredit();
        Review("golden-buddha");
    }

    static void CheckGoldenFit(MeshFilter filter)
    {
        Bounds total = default;
        Bounds foot = default;
        bool first = true, firstFoot = true;
        float clearanceAtHeadHeight = float.PositiveInfinity;
        foreach (var vertex in filter.sharedMesh.vertices)
        {
            var p = filter.transform.TransformPoint(vertex);
            if (first) { total = new Bounds(p, Vector3.zero); first = false; }
            else total.Encapsulate(p);
            if (p.y <= 5.37f) clearanceAtHeadHeight = Mathf.Min(clearanceAtHeadHeight,p.z);
            if (p.y > 3.986f) continue;
            if (firstFoot) { foot = new Bounds(p, Vector3.zero); firstFoot = false; }
            else foot.Encapsulate(p);
        }
        if (firstFoot || Mathf.Abs(total.size.y - 7.4f) > .01f || Mathf.Abs(foot.min.y - 3.966f) > .003f ||
            Mathf.Abs(foot.size.z - 1.86f) > .025f ||
            foot.min.z < 47.06f || foot.max.z > 49.26f || foot.max.x > 2.74f || foot.min.x < -2.74f ||
            total.max.z > 49.076f || clearanceAtHeadHeight <= 45.165f)
            throw new InvalidOperationException($"Golden fit: height {total.size.y:F4}, depth {foot.size.z:F4}, foot {foot.min:F4} to {foot.max:F4}, rear {total.max.z:F4}, path envelope {clearanceAtHeadHeight:F4}.");
        Debug.Log($"GOLDEN BUDDHA FIT {total.size.y:F4} m; foot {foot.min:F4} to {foot.max:F4}; depth {foot.size.z:F4}; rear {total.max.z:F4}; envelope z under 5.37 m={clearanceAtHeadHeight:F4}.");
    }

    static Material PrepareGoldenMaterial()
    {
        var path = FinalSanctuaryFolder + GoldenMaterial + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = GoldenMaterial };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor",new Color(.32f,.155f,.027f,1f).gamma);
        material.SetFloat("_Metallic",.91f);
        material.SetFloat("_Smoothness",.49f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void PlaceGoldenLight(Light light, Vector3 origin, Vector3 offset, Vector3 aim, Color color, float intensity)
    {
        light.transform.position = origin + offset;
        light.transform.LookAt(origin + aim);
        light.type = LightType.Spot;
        light.color = color;
        light.intensity = intensity;
        light.range = 16;
        light.spotAngle = 75;
        light.innerSpotAngle = 55;
        light.shadows = LightShadows.None;
        light.cullingMask = 1 << 19;
    }

    static void WriteGoldenCredit()
    {
        const string path = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string title = "TUONG PHAT THICH CA MAU NI VANG — hi (kayden4967)";
        if (File.ReadAllText(path).Contains(title)) return;
        File.AppendAllText(path, "\n" + title +
            "\nSource: https://sketchfab.com/3d-models/tuong-phat-thich-ca-mau-ni-vang-185bd6b2ffe945c38a8b0f96da4a653e\n" +
            "CC BY 4.0 https://creativecommons.org/licenses/by/4.0/\n" +
            "Changes in the selected Blender artwork: scaled to 7.40 m, adapted the depth of the lower pedestal, " +
            "and assigned warm gold shading. The Unity scene ports that artwork as an FBX with its full triangle count.\n");
    }

    static IEnumerator CompareGoldenBuddha(UXApp app)
    {
        var root = GameObject.Find(FinalSanctuaryRoot).transform;
        var statue = root.Find("SanctuaryStatue");
        var renderer = statue.GetComponentsInChildren<MeshRenderer>().Single();
        string source = AssetDatabase.GetAssetPath(renderer.GetComponent<MeshFilter>().sharedMesh);
        if (source != MP6SanctuaryAssets.ModelPath(GoldenModel) || Mathf.Abs(renderer.bounds.size.y - 7.4f) > .012f ||
            renderer.sharedMaterial.name != GoldenMaterial)
            throw new InvalidOperationException("Play Mode did not load the selected gold statue.");

        var camera = app.view;
        var experience = UnityEngine.Object.FindAnyObjectByType<TempleExperience>();
        var observe = experience.spots.Single(s => s.id == "sanctuary-view");
        app.TestMode = true;
        app.Prefs.hud = true;
        Place(app, new Vector3(0, 3.641f, 40.5f));
        app.actor.transform.rotation = Quaternion.identity;
        app.Follow.Yaw = 0;
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        float deadline = Time.unscaledTime + 6;
        while (app.actor.transform.position.z < observe.approach.z - .08f && Time.unscaledTime < deadline)
        {
            app.Router.Value = Vector2.up;
            yield return null;
        }
        app.Router.Value = Vector2.zero;
        app.Motor.HardStop();
        yield return null;
        if (!experience.Primary || !experience.Primary.gameObject.activeInHierarchy)
            throw new InvalidOperationException("The existing sanctuary observation point is not available.");
        experience.Primary.onClick.Invoke();
        if (experience.ActiveSpotId != "sanctuary-view")
            throw new InvalidOperationException("Did not open the sanctuary observation point.");
        foreach (var view in new[] { (width:1440,height:810), (width:810,height:1440) })
        {
            app.OverrideViewport(view.width,view.height,new Rect(0,0,view.width,view.height));
            float settle = Time.unscaledTime + 1.25f;
            while (Time.unscaledTime < settle) yield return null;
            var face = camera.WorldToViewportPoint(new Vector3(0,10.33f,46.70f));
            var hands = camera.WorldToViewportPoint(new Vector3(0,7.82f,45.70f));
            Debug.Log($"GOLDEN BUDDHA OBSERVATION {view.width}x{view.height} face {face:F3}; hands {hands:F3}.");
            if (face.y < .07f || face.y > .98f || hands.y < .05f || hands.y > .95f || !app.Follow.AvatarHidden)
                throw new InvalidOperationException("Observation does not show the face and hands.");
            Picture(camera, "golden-buddha-observe-" + (view.width > view.height ? "wide" : "portrait"),
                view.width,view.height);
        }
        experience.Primary.onClick.Invoke();
        if (app.ActivityOpen) throw new InvalidOperationException("Observation did not restore walking.");
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        foreach (var shot in new[] {
            (name:"door", pos:new Vector3(0,5.265f,25f), aim:new Vector3(0,7.38f,47.45f), fov:51f, width:1440,height:810),
            (name:"near", pos:new Vector3(1.15f,5.265f,38.5f), aim:new Vector3(0,7.10f,47.45f), fov:52f, width:1440,height:810),
            (name:"portrait", pos:new Vector3(-1.05f,5.265f,42.1f), aim:new Vector3(0,7.20f,47.35f), fov:63f, width:810,height:1440),
            (name:"face", pos:new Vector3(.2f,8.75f,42.65f), aim:new Vector3(0,10.44f,46.8f), fov:27f, width:960,height:960),
            (name:"hands", pos:new Vector3(1.0f,6.45f,42.4f), aim:new Vector3(0,7.10f,46.3f), fov:30f, width:960,height:960)
        })
        {
            yield return null;
            camera.aspect = (float)shot.width / shot.height;
            camera.transform.position = shot.pos;
            camera.transform.LookAt(shot.aim);
            camera.fieldOfView = shot.fov;
            Picture(camera, "golden-buddha-" + shot.name, shot.width, shot.height);
        }
        Debug.Log($"GOLDEN BUDDHA PLAY MODE COMPLETE: {source}, bounds {renderer.bounds.size:F4}.");
    }
}
