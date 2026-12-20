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
    const string YardCenserAsset = "Assets/GableApproach/HallCompletion/VinhNghiemCenser";
    const string YardCenserName = "MP1 | Dinh huong Vinh Nghiem";
    static readonly Vector2 YardCenserSite = new(7.6f, -6.2f);

    public static void InstallVinhNghiemCenser()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var scene = EditorSceneManager.OpenScene(Scene);
        if (GameObject.Find(YardCenserName)) throw new InvalidOperationException("The Vĩnh Nghiêm censer is already installed.");
        if (!GameObject.Find(IncensePillarName)) throw new InvalidOperationException("The existing courtyard incense stand must be present.");
        Physics.SyncTransforms();
        var ground = CourtyardFloor(YardCenserSite);
        foreach (float x in new[] { -.68f, 0, .68f })
        foreach (float z in new[] { -.72f, 0, .72f })
            if (Mathf.Abs(CourtyardFloor(YardCenserSite + new Vector2(x, z)) - ground) > .017f)
                throw new InvalidOperationException("The censer footprint is uneven.");
        var position = new Vector3(YardCenserSite.x, ground, YardCenserSite.y);
        if (Physics.CheckBox(position + Vector3.up * .81f, new Vector3(.66f,.73f,.70f),
            Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            throw new InvalidOperationException("The censer would overlap an existing collider.");

        var textureImporter = AssetImporter.GetAtPath(YardCenserAsset + "Base.jpg") as TextureImporter;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(YardCenserAsset + ".fbx");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!textureImporter || !prefab || !shader) throw new InvalidOperationException("Missing imported censer asset.");
        textureImporter.maxTextureSize = 2048;
        textureImporter.wrapMode = TextureWrapMode.Clamp;
        textureImporter.mipmapEnabled = true;
        var platform = textureImporter.GetPlatformTextureSettings("Android");
        platform.overridden = true;
        platform.format = TextureImporterFormat.ASTC_6x6;
        textureImporter.SetPlatformTextureSettings(platform);
        textureImporter.SaveAndReimport();

        var material = AssetDatabase.LoadAssetAtPath<Material>(YardCenserAsset + ".mat");
        if (!material)
        {
            material = new Material(shader) { name = "Đá đen Vĩnh Nghiêm" };
            AssetDatabase.CreateAsset(material, YardCenserAsset + ".mat");
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(YardCenserAsset + "Base.jpg"));
        material.SetColor("_BaseColor", new Color(.71f, .72f, .73f, 1));
        material.SetFloat("_Smoothness", .23f);
        EditorUtility.SetDirty(material);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = YardCenserName;
        instance.transform.SetPositionAndRotation(position - Vector3.up * .004f, Quaternion.Euler(0, 180, 0));
        var renderers = instance.GetComponentsInChildren<MeshRenderer>().OrderBy(renderer => renderer.name).ToArray();
        if (renderers.Length != 3 || renderers.Select((item, index) => !item.name.EndsWith("LOD" + index)).Any(item => item))
            throw new InvalidOperationException("Expected one renderer per censer LOD.");
        foreach (var renderer in renderers) renderer.sharedMaterial = material;
        var group = instance.GetComponent<LODGroup>();
        if (!group) group = instance.AddComponent<LODGroup>();
        group.SetLODs(new[] {new LOD(.25f,new Renderer[] {renderers[0]}), new LOD(.085f,new Renderer[] {renderers[1]}),
                             new LOD(.01f,new Renderer[] {renderers[2]})});
        group.RecalculateBounds();
        if (Mathf.Abs(renderers[0].bounds.size.y - 1.72f) > .03f || Mathf.Abs(renderers[0].bounds.min.y - ground) > .025f)
            throw new InvalidOperationException("The imported censer does not match the expected height and floor contact.");

        var foot = instance.AddComponent<BoxCollider>();
        foot.center = Vector3.up * .15f;
        foot.size = new Vector3(.94f,.30f,1.00f);
        var body = instance.AddComponent<CapsuleCollider>();
        body.center = Vector3.up * .78f;
        body.radius = .47f;
        body.height = 1.27f;

        const string notices = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        const string source = "https://sketchfab.com/3d-models/lu-truoc-toa-nha-trung-tam-chua-vinh-nghiem-faa3671b7d1d4a68958c8cf33c3b21c3";
        if (!File.ReadAllText(notices).Contains(source))
            File.AppendAllLines(notices, new[] { "", "Đỉnh hương trước tòa nhà trung tâm Chùa Vĩnh Nghiêm — nklong",
                source, "CC BY 4.0 https://creativecommons.org/licenses/by/4.0/",
                "Changes: removed scanned paving, rescaled, consolidated four colour maps and reduced geometry to three LODs." });

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the courtyard censer.");
        Debug.Log($"Vĩnh Nghiêm censer installed | position={instance.transform.position:F3} | bounds={renderers[0].bounds.size:F3}");
    }

    public static void ReviewVinhNghiemCenser() => Review("vinh-nghiem-censer");

    static IEnumerator CompareVinhNghiemCenser(UXApp app)
    {
        var root = GameObject.Find(YardCenserName);
        if (!root || !GameObject.Find(IncensePillarName) || root.GetComponent<LODGroup>().lodCount != 3 ||
            !root.GetComponent<BoxCollider>() || !root.GetComponent<CapsuleCollider>())
            throw new InvalidOperationException("Saved scene is missing the censer, its collision or the existing incense stand.");
        app.TestMode = true;
        app.enabled = false;
        var camera = app.view;
        camera.enabled = false;
        ShaderUtil.allowAsyncCompilation = false;
        foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>()) canvas.enabled = false;
        foreach (var renderer in app.actor.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
        var center = root.transform.position;
        foreach (var (tag,eye,aim,width,height,fov) in new[] {
            ("courtyard", new Vector3(0,1.66f,-18),new Vector3(2.3f,5.1f,21),1440,810,57f),
            ("walk", center+new Vector3(-2.1f,1.66f,-3.25f),center+Vector3.up*1.0f,1440,810,49f),
            ("vertical", center+new Vector3(-.95f,1.66f,-3.50f),center+Vector3.up*1.35f,810,1440,56f) })
        {
            foreach (bool show in new[] { false, true })
            {
                root.SetActive(show);
                yield return null;
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
                camera.fieldOfView = fov;
                camera.aspect = (float)width / height;
                Picture(camera, $"vinh-nghiem-censer-{tag}-{(show ? "after" : "before")}", width, height);
            }
        }

        var actor = app.actor;
        var start = new Vector2(0,-12);
        Place(app, new Vector3(start.x,CourtyardFloor(start)+.035f,start.y));
        var motor = new LocalMotor(actor) { Speed=3.2f };
        var route = new[] { new Vector2(0,-8.5f), new Vector2(5.6f,-8.5f), new Vector2(9.3f,-8.5f),
            new Vector2(9.3f,-4.45f), new Vector2(5.6f,-4.45f), new Vector2(5.6f,-8.5f), new Vector2(7.6f,-8.5f) };
        foreach (var stop in route)
        {
            var reached = false;
            for (int i=0;i<450;i++)
            {
                var p = actor.transform.position;
                var error = stop-new Vector2(p.x,p.z);
                if (error.sqrMagnitude < .12f * .12f)
                {
                    motor.HardStop();
                    reached = true;
                    break;
                }
                motor.SetIntent(error.normalized,0);
                motor.Tick(1f/60f);
                if (i%20==0) yield return null;
            }
            if (!reached) throw new InvalidOperationException($"Courtyard bypass blocked near {actor.transform.position:F3}.");
            Debug.Log($"Vĩnh Nghiêm courtyard route reached {actor.transform.position:F3}");
        }
        var foot = root.GetComponent<BoxCollider>();
        var ray = new Ray(center + new Vector3(0,.17f,-2), Vector3.forward);
        if (!foot.Raycast(ray, out var face, 3f) || Mathf.Abs(center.z-face.point.z-.50f) > .03f)
            throw new InvalidOperationException("Censer base contact surface is missing.");
        var contacted = false;
        for (int i=0;i<85;i++)
        {
            var delta = center-actor.transform.position;
            if (delta.z < .50f) throw new InvalidOperationException("The visitor crossed into the censer footprint.");
            motor.SetIntent(new Vector2(delta.x,delta.z).normalized, 0);
            motor.Tick(1f/60f);
            if ((actor.collisionFlags & CollisionFlags.Sides) != 0 && delta.z < .94f)
            {
                contacted = true;
                break;
            }
            if (i%20==0) yield return null;
        }
        motor.HardStop();
        float distance = center.z - actor.transform.position.z;
        if (!contacted || distance < .56f || distance > .94f)
            throw new InvalidOperationException($"Unexpected censer collision stop at {actor.transform.position:F3}.");
        Debug.Log($"Vĩnh Nghiêm censer: continuous courtyard bypass and physical contact at {distance:F3} m from center.");
    }
}
