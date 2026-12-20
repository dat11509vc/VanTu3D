using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string IncensePillarName = "MP1 | Courtyard stone incense pillar";
    static readonly Vector2 IncensePillarSite = new(-4.6f, -3.3f);

    public static void InstallCourtyardIncense()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/GableApproach/Interior/MP2/Production/Dressed blue grey stone.mat");
        if (!material) throw new InvalidOperationException("Missing courtyard stone finish.");

        string path = MP6SanctuaryAssets.ModelPath("CourtyardStoneIncense");
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (!importer) throw new InvalidOperationException("Missing courtyard incense FBX.");
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.importCameras = importer.importLights = importer.importAnimation = false;
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "CourtyardCutStone"), material);
        foreach (var surface in new[] {
            OfferingGlaze("CourtyardBrownGlaze", new Color(.204f,.145f,.081f), .52f),
            OfferingGlaze("CourtyardBrownFoot", new Color(.201f,.131f,.079f), .23f),
            OfferingGlaze("CourtyardBrownRim", new Color(.127f,.078f,.046f), .48f),
            OfferingGlaze("CourtyardIncenseAsh", new Color(.078f,.070f,.063f), .06f),
            OfferingGlaze("CourtyardIncenseWood", new Color(.22f,.065f,.028f), .12f)
        })
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), surface.name), surface);
        importer.SaveAndReimport();

        var scene = EditorSceneManager.OpenScene(Scene);
        if (GameObject.Find(IncensePillarName))
            throw new InvalidOperationException("Courtyard incense already exists.");
        Physics.SyncTransforms();
        float ground = CourtyardFloor(IncensePillarSite);
        foreach (Vector2 corner in new[] { new Vector2(.26f,.26f), new Vector2(-.26f,.26f),
                                         new Vector2(.26f,-.26f), new Vector2(-.26f,-.26f) })
            if (Mathf.Abs(CourtyardFloor(IncensePillarSite+corner)-ground) > .02f)
                throw new InvalidOperationException("Pillar foot overlaps a step or sloped edge.");

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        root.name = IncensePillarName;
        root.transform.position = new Vector3(IncensePillarSite.x, ground-.001f, IncensePillarSite.y);
        MP6SanctuaryAssets.ConfigureLOD(root);
        AddPillarContact(root, .05f, new Vector3(.584f,.10f,.584f));
        AddPillarContact(root, .90f, new Vector3(.354f,1.60f,.354f));
        AddPillarContact(root, 1.80f, new Vector3(.504f,.20f,.504f));
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the courtyard incense pillar.");
    }

    static float CourtyardFloor(Vector2 site)
    {
        var contacts = Physics.RaycastAll(new Vector3(site.x, 3, site.y), Vector3.down,
            3.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float closest = float.PositiveInfinity;
        foreach (var hit in contacts)
        {
            if (hit.normal.y > .96f && hit.distance < closest)
                closest = hit.distance;
        }
        float floor = 3 - closest;
        if (floor < -.10f || floor > .25f)
            throw new InvalidOperationException($"No flat courtyard surface at {site:F2}.");
        return floor;
    }

    static void AddPillarContact(GameObject root, float centerHeight, Vector3 size)
    {
        var box = root.AddComponent<BoxCollider>();
        box.center = Vector3.up * centerHeight;
        box.size = size;
    }

    public static void ReviewCourtyardIncense() => Review("courtyard-incense");

    static IEnumerator CompareCourtyardIncense(UXApp app)
    {
        var root = GameObject.Find(IncensePillarName);
        if (!root || root.GetComponent<LODGroup>().lodCount != 3 || root.GetComponents<BoxCollider>().Length != 3)
            throw new InvalidOperationException("Saved scene is missing the incense pillar or its collision.");

        app.TestMode = true;
        var pos = root.transform.position;
        var stances = new[] {
            (id: "axis", eye: new Vector3(0,1.68f,-14), aim: new Vector3(0,8,27), fov: 51f),
            (id: "near", eye: pos+new Vector3(2.0f,1.65f,-2.7f), aim: pos+Vector3.up*1.18f, fov: 43f),
            (id: "close", eye: pos+new Vector3(1.0f,2.38f,-1.50f), aim: pos+Vector3.up*1.81f, fov: 38f),
        };
        foreach (var shot in stances)
        {
            foreach (bool show in new[] {false,true})
            {
                root.SetActive(show);
                yield return null;
                app.view.transform.position = shot.eye;
                app.view.transform.LookAt(shot.aim);
                app.view.fieldOfView = shot.fov;
                Picture(app.view, $"courtyard-incense-{shot.id}-{(show ? "after" : "before")}", 1440, 810);
            }
        }
        app.view.transform.position = new Vector3(-1.4f,1.68f,-16);
        app.view.transform.LookAt(new Vector3(-3.1f,5.4f,22));
        app.view.fieldOfView = 57;
        Picture(app.view, "courtyard-incense-portrait", 720, 1280);

        var start = new Vector2(0,-6);
        Place(app, new Vector3(start.x,CourtyardFloor(start)+.035f,start.y));
        var actor = app.actor;
        var motor = new LocalMotor(actor) { Speed=3.2f };
        var rows = new List<string> { "station,x,z,foot_y" };
        IEnumerator Proceed(string name, Vector2 target)
        {
            for (int i=0; i<1200; i++)
            {
                var p = actor.transform.position;
                var error = target-new Vector2(p.x,p.z);
                if (error.magnitude < .11f)
                {
                    motor.HardStop();
                    rows.Add(FormattableString.Invariant($"{name},{p.x:F3},{p.z:F3},{p.y:F3}"));
                    yield break;
                }
                motor.SetIntent(error.normalized,0);
                motor.Tick(1f/60);
                if (i%30==0) yield return null;
            }
            throw new InvalidOperationException($"Stalled before {name}: {actor.transform.position:F3}.");
        }
        foreach (var target in new[] {
            (id:"processional-axis", xy:new Vector2(0,-1.6f)),
            (id:"northeast-of-pillar", xy:new Vector2(-3.3f,-1.75f)),
            (id:"west-bypass", xy:new Vector2(-6,-1.75f)),
            (id:"southwest-of-pillar", xy:new Vector2(-6,-5.4f)),
            (id:"south-approach", xy:new Vector2(pos.x,-5.4f))
        })
        {
            var walk = Proceed(target.id, target.xy);
            while (walk.MoveNext()) yield return walk.Current;
        }
        for (int i=0;i<95;i++)
        {
            motor.SetIntent(Vector2.up,0);
            motor.Tick(1f/60);
            if (i%15==0) yield return null;
        }
        motor.HardStop();
        Vector3 stopped = actor.transform.position;
        float clearance = pos.z-stopped.z;
        if (clearance < .24f || clearance > .67f)
            throw new InvalidOperationException($"Expected physical contact on the south approach: {stopped:F3}.");
        rows.Add(FormattableString.Invariant($"contact-south,{stopped.x:F3},{stopped.z:F3},{stopped.y:F3}"));
        var backToAxis = Proceed("return-to-axis", new Vector2(0, stopped.z));
        while (backToAxis.MoveNext()) yield return backToAxis.Current;
        File.WriteAllLines(Evidence+"courtyard-incense-route.csv",rows);
        Debug.Log($"Courtyard incense: 3 LODs; floor {pos.y:F3}; blocked at {clearance:F3} m from pillar centre.");
    }
}

