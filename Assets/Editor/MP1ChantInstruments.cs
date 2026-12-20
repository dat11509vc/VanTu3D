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
    const string ChantSet = "MP1 | Gia tri bell and wooden fish";
    static readonly (string Model, float X, float Yaw)[] ChantPositions =
    {
        ("GiaTriBell", 2.10f, 168f),
        ("GiaTriWoodFish", -2.10f, 193f),
    };
    static readonly (string Name, Color Color, float Metallic, float Smoothness)[] ChantPalette =
    {
        ("ChantBronze", new Color(.49f,.335f,.19f), .48f,.45f),
        ("ChantBronzeRim", new Color(.56f,.41f,.245f), .54f,.48f),
        ("ChantLacquer", new Color(.38f,.15f,.085f), .06f,.44f),
        ("ChantCarving", new Color(.45f,.20f,.10f), .06f,.46f),
        ("ChantWood", new Color(.29f,.163f,.084f), 0f,.35f),
        ("ChantHollow", new Color(.058f,.023f,.013f), 0f,.18f),
        ("ChantGilt", new Color(.55f,.335f,.14f), .22f,.40f),
        ("ChantCloth", new Color(.34f,.095f,.074f), 0f,.17f),
        ("ChantStitch", new Color(.53f,.31f,.127f), 0f,.28f),
    };

    public static void InstallChantInstruments()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var parent = GameObject.Find(FinalSanctuaryRoot).transform;
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var materials = ChantPalette.Select(entry =>
        {
            string path = FinalSanctuaryFolder + entry.Name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader) {name = entry.Name};
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor",entry.Color);
            material.SetFloat("_Metallic",entry.Metallic);
            material.SetFloat("_Smoothness",entry.Smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }).ToArray();
        var group = parent.Find(ChantSet)?.gameObject;
        if (!group)
        {
            group = new GameObject(ChantSet);
            group.transform.SetParent(parent, false);
        }
        foreach (var (name, x, yaw) in ChantPositions)
        {
            string path = MP6SanctuaryAssets.ModelPath(name);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!importer)
                throw new FileNotFoundException("Blender export missing.", path);
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.importAnimation = importer.importCameras = importer.importLights = false;
            importer.isReadable = false;
            foreach (var material in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name), material);
            importer.SaveAndReimport();
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = group.transform.Find(name)?.gameObject ??
                (GameObject)PrefabUtility.InstantiatePrefab(asset, group.transform);
            instance.name = name;
            instance.transform.SetPositionAndRotation(new Vector3(x,3.962f,47.65f), Quaternion.Euler(0,yaw,0));
            MP6SanctuaryAssets.ConfigureLOD(instance);
        }
        ValidateChantInstruments(group);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save the gia trì instruments.");
    }

    static void ValidateChantInstruments(GameObject group)
    {
        if (!group || group.transform.childCount != ChantPositions.Length ||
            group.GetComponentsInChildren<Collider>(true).Length != 0 ||
            group.GetComponentsInChildren<AudioSource>(true).Length != 0)
            throw new InvalidOperationException("Expected two static ensembles behind the existing sanctuary boundary.");
        foreach (var (name, x, yaw) in ChantPositions)
        {
            var instance = group.transform.Find(name);
            var lod = instance.GetComponent<LODGroup>();
            if (!lod || lod.lodCount != 3 || Quaternion.Angle(instance.rotation, Quaternion.Euler(0,yaw,0)) > .05f)
                throw new InvalidOperationException($"Wrong LOD setup on {name}.");
            foreach (var level in lod.GetLODs())
            {
                var renderer = level.renderers.Single();
                var bounds = renderer.bounds;
                if (renderer.sharedMaterials.Any(m => !m || !m.name.StartsWith("Chant",StringComparison.Ordinal)) ||
                    Mathf.Abs(bounds.min.y-3.966f) > .009f ||
                    bounds.max.y > 4.48f || bounds.min.z < 47.09f || bounds.max.z > 48.05f ||
                    (x > 0 ? bounds.min.x < 1.72f || bounds.max.x > 2.68f :
                             bounds.max.x > -1.72f || bounds.min.x < -2.68f))
                    throw new InvalidOperationException($"Unexpected material or footprint on {name}, {bounds}.");
            }
        }
        Debug.Log("Gia tri: two three-LOD instruments seated on the stone platform, outside the lamp footprints.");
    }

    public static void ReviewChantInstruments() => Review("chant-instruments");

    static IEnumerator CompareChantInstruments(UXApp app)
    {
        var group = GameObject.Find(ChantSet);
        ValidateChantInstruments(group);
        app.TestMode = true;
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        Place(app,new Vector3(0,3.641f,43.5f));
        var motor = new LocalMotor(app.actor) {Speed = 2.6f};
        foreach (var target in new[] {new Vector2(2.65f,43.65f), new Vector2(-2.65f,43.65f),
                                      new Vector2(0,43.65f), new Vector2(0,44.85f)})
        {
            bool arrived = false;
            for (int step = 0; step < 460; step++)
            {
                var position = app.actor.transform.position;
                var direction = target-new Vector2(position.x,position.z);
                if (direction.magnitude < .12f)
                {
                    arrived = true;
                    break;
                }
                motor.SetIntent(direction.normalized,0);
                motor.Tick(1f/60);
                if (step%22 == 0) yield return null;
            }
            motor.HardStop();
            if (!arrived)
                throw new InvalidOperationException($"Sanctuary front walk stopped before {target} at {app.actor.transform.position}.");
        }
        for (int step = 0; step < 140; step++)
        {
            motor.SetIntent(Vector2.up,0);
            motor.Tick(1f/60);
            if (step%22 == 0) yield return null;
        }
        motor.HardStop();
        var boundary = app.actor.transform.position.z;
        if (boundary < 45.00f || boundary > 45.29f)
            throw new InvalidOperationException($"Sanctuary boundary at unexpected z={boundary:F3}.");
        Debug.Log($"Gia tri: front walk passed both sides; original sanctuary boundary stopped movement at z={boundary:F3}.");
        var camera = app.view;
        var visitor = app.actor.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        foreach (var renderer in visitor)
            renderer.enabled = false;
        foreach (var view in new[]
        {
            (name:"door", eye:new Vector3(0,5.265f,25f), aim:new Vector3(0,6.65f,48.8f), fov:55f, w:1440,h:810),
            (name:"near", eye:new Vector3(0,5.265f,44.25f), aim:new Vector3(0,4.92f,47.8f), fov:52f, w:1440,h:810),
            (name:"bell", eye:new Vector3(2.35f,4.91f,46.27f), aim:new Vector3(2.10f,4.14f,47.65f), fov:41f, w:1120,h:780),
            (name:"wood-fish", eye:new Vector3(-2.40f,4.95f,46.25f), aim:new Vector3(-2.10f,4.14f,47.65f), fov:41f, w:1120,h:780),
            (name:"portrait", eye:new Vector3(0,5.265f,39.0f), aim:new Vector3(0,5.65f,47.75f), fov:62f, w:810,h:1440)
        })
        foreach (var show in new[] { false, true })
        {
            group.SetActive(show);
            app.OverrideViewport(view.w,view.h,new Rect(0,0,view.w,view.h));
            yield return null;
            camera.transform.position = view.eye;
            camera.transform.LookAt(view.aim);
            camera.fieldOfView = view.fov;
            camera.aspect = (float)view.w/view.h;
            Picture(camera,$"chant-{view.name}-{(show ? "after" : "before")}",view.w,view.h);
        }
    }
}
