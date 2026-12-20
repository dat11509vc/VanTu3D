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
    const string PondStatuePath = "Assets/LotusPond/SamyangAvalokitesvara";
    const string PondStatueName = "MP1 | Quan Am Samyang-dong";

    public static void ReviewPondAvalokitesvara()
    {
        Review("pond-avalokitesvara");
    }

    public static void InstallPondAvalokitesvara()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        if (GameObject.Find(PondStatueName))
            throw new InvalidOperationException("The pond statue is already installed.");
        foreach (bool metallic in new[] { false, true })
        {
            string path = PondStatuePath + (metallic ? "Metal.png" : "Base.png");
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Missing baked statue texture: " + path);
            importer.sRGBTexture = !metallic;
            importer.alphaSource = metallic ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = metallic ? 1024 : 2048;
            var platform = importer.GetPlatformTextureSettings("Android");
            platform.overridden = true;
            platform.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(platform);
            importer.SaveAndReimport();
        }
        BuildPondAvalokitesvara();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the pond statue in MP1Visit.");

        const string noticePath = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string credit = "Sinsu 1637 — National Museum of Korea";
        if (!File.ReadAllText(noticePath).Contains(credit))
        {
            File.AppendAllText(noticePath, "\n" + credit +
                "\nGilt-bronze Standing Avalokitesvara Bodhisattva from Samyang-dong, Seoul.\n" +
                "Source: https://vcm.museum.go.kr/MUSEUM/contents/M0505000000.do?schM=view&searchId=search&relicId=1978\n" +
                "Korea Open Government License (KOGL) Type 1.\n" +
                "https://www.mcst.go.kr/site/s_open/kogl/koglType.jsp?pTab=02\n" +
                "Changes: rescaled and reduced to three LODs. Gilded bronze material and stone support by Vân Tự 3D.\n");
        }
        AssetDatabase.SaveAssets();
    }

    static void BuildPondAvalokitesvara()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PondStatuePath + ".fbx");
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var water = GameObject.Find("Pond__Water").GetComponent<Renderer>().bounds;
        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/LotusPond/Cut bank.mat");
        var pond = GameObject.Find("MP1 | lotus pond");
        if (!prefab || !lit || !pond || !stone)
            throw new InvalidOperationException("Expected the existing pond, bronze candidate and its stone support material.");

        var bronze = new Material(lit) { name = "Samyang gilded bronze" };
        bronze.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PondStatuePath + "Base.png"));
        bronze.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PondStatuePath + "Metal.png"));
        bronze.SetFloat("_Smoothness", .65f);
        bronze.EnableKeyword("_METALLICSPECGLOSSMAP");
        AssetDatabase.CreateAsset(bronze, PondStatuePath + ".mat");

        var study = new GameObject(PondStatueName);
        study.transform.SetParent(pond.transform, false);
        var center = new Vector3(water.center.x + 7f, water.max.y, water.center.z + 1.5f);
        var approach = new Vector3(-40f, 1.65f, -68f);
        var front = Vector3.ProjectOnPlane(approach - center, Vector3.up).normalized;
        if (front == Vector3.zero || !water.Contains(center))
            throw new InvalidOperationException("Cannot orient the pond study from the existing approach.");
        study.transform.SetPositionAndRotation(center, Quaternion.LookRotation(front));
        var statue = (GameObject)PrefabUtility.InstantiatePrefab(prefab, study.transform);
        statue.name = "Samyang Avalokitesvara";
        statue.transform.localPosition = Vector3.up * .312f;
        var meshes = statue.GetComponentsInChildren<MeshRenderer>(true).OrderBy(renderer => renderer.name).ToArray();
        if (meshes.Length != 3 || meshes.Select((renderer, index) => renderer.name.EndsWith("LOD" + index)).Any(matches => !matches))
            throw new InvalidOperationException("Expected the three named statue LODs.");
        foreach (var renderer in meshes)
        {
            renderer.sharedMaterial = bronze;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        var existingGroup = statue.GetComponent<LODGroup>();
        var group = existingGroup ? existingGroup : statue.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.23f, new Renderer[] { meshes[0] }),
            new LOD(.075f, new Renderer[] { meshes[1] }), new LOD(.015f, new Renderer[] { meshes[2] }) });
        group.RecalculateBounds();
        if (Mathf.Abs(meshes[0].bounds.size.y - 2.5f) > .03f)
            throw new InvalidOperationException("Imported stature does not match the Blender dimension.");

        var plinth = new Assembly();
        void PlinthCourse(float radius, float bottom, float top)
        {
            const int sides = 36;
            var outline = Enumerable.Range(0, sides)
                .Select(i => 2 * Mathf.PI * i / sides)
                .Select(angle => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius)
                .ToArray();
            plinth.Prism(Vector3.up * bottom, Vector3.up * top, outline);
        }
        PlinthCourse(.63f, -.34f, .15f);
        PlinthCourse(.67f, .15f, .20f);
        PlinthCourse(.59f, .20f, .31f);
        plinth.Store(study.transform, "Samyang stone plinth", stone, "Assets/LotusPond");
    }

    static IEnumerator ComparePondAvalokitesvara(UXApp app)
    {
        var study = GameObject.Find(PondStatueName);
        var pond = UnityEngine.Object.FindAnyObjectByType<PondResidency>();
        var water = GameObject.Find("Pond__Water").GetComponent<Renderer>().bounds;
        var bankCollider = GameObject.Find("Pond__Granite").GetComponent<MeshCollider>();
        var statue = study ? study.transform.Find("Samyang Avalokitesvara") : null;
        if (!statue || !pond || !bankCollider || !bankCollider.enabled ||
            statue.GetComponent<LODGroup>().lodCount != 3 || study.GetComponentsInChildren<Collider>().Length != 0)
            throw new InvalidOperationException("Expected the installed statue and original shoreline collision.");
        var center = study.transform.position;
        var approach = new Vector3(-40f, 1.65f, -68f);
        var front = study.transform.forward;
        var pipeline = QualitySettings.renderPipeline;
        app.enabled = false;
        QualitySettings.renderPipeline = pipeline;
        var camera = app.view;
        camera.enabled = false;
        ShaderUtil.allowAsyncCompilation = false;
        foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>()) canvas.enabled = false;
        foreach (var renderer in app.actor.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
        var aim = center + Vector3.up * 1.55f;
        var side = Vector3.Cross(Vector3.up, front);
        var bank = new Vector3(water.max.x + 1.5f, approach.y, center.z);
        foreach (var (tag, eye, width, height) in new[] {
            ("approach", approach, 1440, 810),
            ("portrait", approach, 810, 1440),
            ("east-bank", bank, 1440, 810) })
        {
            app.OverrideViewport(width, height, new Rect(0, 0, width, height));
            Place(app, eye - Vector3.up * 1.65f);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
            camera.fieldOfView = 58;
            var timeout = Time.realtimeSinceStartup + 15;
            while (!pond.Bound && Time.realtimeSinceStartup < timeout) yield return null;
            if (!pond.Bound) throw new InvalidOperationException("Lotus detail did not load from a pond view.");
            for (int i = 0; i < 4; i++) yield return null;
            study.SetActive(false);
            Picture(camera, "samyang-installed-pond-" + tag + "-before", width, height);
            study.SetActive(true);
            Picture(camera, "samyang-installed-pond-" + tag + "-after", width, height);
            Debug.Log($"Pond statue check {tag} | eye={eye} | statue={statue.position}");
        }
        var close = center + front * 5f + side * 1.5f + Vector3.up * 1.65f;
        camera.transform.SetPositionAndRotation(close, Quaternion.LookRotation(aim - close));
        Picture(camera, "samyang-installed-pond-close-inspection", 1040, 780);

        Place(app, new Vector3(-40, .07f, -68));
        var actor = app.actor;
        var motor = new LocalMotor(actor) { Speed = 3.2f };
        var waypoints = new[] { new Vector2(-40, -75), new Vector2(-40, -85), new Vector2(-40, -68) };
        foreach (var waypoint in waypoints)
        {
            bool reached = false;
            for (int i = 0; i < 520; i++)
            {
                var position = actor.transform.position;
                var delta = waypoint - new Vector2(position.x, position.z);
                if (delta.sqrMagnitude < .14f * .14f)
                {
                    motor.HardStop();
                    reached = true;
                    break;
                }
                motor.SetIntent(delta.normalized, 0);
                motor.Tick(1f / 60);
                if (i % 20 == 0) yield return null;
            }
            if (!reached) throw new InvalidOperationException("East bank walk blocked before " + waypoint);
            Debug.Log("Pond statue bank route reached " + actor.transform.position.ToString("F3"));
        }
        if (!bankCollider.Raycast(
            new Ray(new Vector3(-40f, water.max.y + .22f, -77.5f), Vector3.left), out _, 8f))
            throw new InvalidOperationException("The original stone pond bank must stop an inward approach.");
    }
}
