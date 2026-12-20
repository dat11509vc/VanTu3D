using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string CeramicChild = "MP1 | ceramic lotus vases";
    const string MiaChild = "MP1 | Vietnamese ceramic lotus vases";
    const string YaleChild = "MP1 | lotus vases and tripod censer";
    const string CeramicFolder = MP6SanctuaryAssets.Directory + "/";

    public static void ReviewCeramicAltar()
    {
        PrepareCeramicAltar();
        Review("ceramic-altar");
    }

    public static void ReviewMiaAltar()
    {
        PrepareCeramicAltar("SanctuaryAltarMia", "SanctuaryMiaVase");
        SessionState.SetBool(ReviewKey + ".mia-altar", true);
        Review("ceramic-altar");
    }

    public static void InstallMiaAltar()
    {
        var prefab = PrepareCeramicAltar("SanctuaryAltarMia", "SanctuaryMiaVase");
        var scene = EditorSceneManager.OpenScene(Scene);
        var altar = CurrentAltar();
        var current = altar.Find(CeramicChild);
        if (!current || !current.gameObject.activeSelf || altar.Find(MiaChild))
            throw new InvalidOperationException("Expected the existing ceramic candidate.");
        var replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab, altar);
        ConfigureCeramicInstance(replacement, MiaChild);
        current.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save MP1Visit.");
    }

    public static void ReviewYaleAltar()
    {
        PrepareCeramicAltar("SanctuaryAltarYale", "SanctuaryMiaVase", "SanctuaryYaleCenser");
        SessionState.SetBool(ReviewKey + ".yale-altar", true);
        Review("ceramic-altar");
    }

    public static void InstallYaleAltar()
    {
        var prefab = PrepareCeramicAltar("SanctuaryAltarYale", "SanctuaryMiaVase", "SanctuaryYaleCenser");
        var scene = EditorSceneManager.OpenScene(Scene);
        var altar = CurrentAltar();
        var current = altar.Find(MiaChild);
        if (!current || !current.gameObject.activeSelf || altar.Find(YaleChild))
            throw new InvalidOperationException("Expected the existing Mia altar.");
        var replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab, altar);
        ConfigureCeramicInstance(replacement, YaleChild);
        UnityEngine.Object.DestroyImmediate(current.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save MP1Visit.");
    }

    public static void InstallCeramicAltar()
    {
        var prefab = PrepareCeramicAltar();
        var scene = EditorSceneManager.OpenScene(Scene);
        var altar = CurrentAltar();
        if (altar.Find(CeramicChild)) throw new InvalidOperationException("Ceramic altar is already installed.");
        var oldRenderers = altar.GetComponentsInChildren<MeshRenderer>(true);
        var previousGroup = altar.GetComponent<LODGroup>();
        var replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab, altar);
        ConfigureCeramicInstance(replacement);
        if (previousGroup) previousGroup.enabled = false;
        foreach (var renderer in oldRenderers) renderer.enabled = false;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save MP1Visit.");
    }

    static Transform CurrentAltar() => GameObject.Find(FinalSanctuaryRoot).transform.Find("SanctuaryAltar");

    static Material AltarMaterial(string surfaceName)
    {
        string image = CeramicFolder + surfaceName + ".png";
        var texture = (TextureImporter)AssetImporter.GetAtPath(image);
        texture.maxTextureSize = 1024;
        texture.mipmapEnabled = true;
        texture.alphaSource = TextureImporterAlphaSource.None;
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.anisoLevel = 2;
        texture.SaveAndReimport();

        string surfacePath = CeramicFolder + surfaceName + ".mat";
        var surface = AssetDatabase.LoadAssetAtPath<Material>(surfacePath);
        if (!surface)
        {
            surface = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            surface.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(image));
            bool bronze = surfaceName == "SanctuaryYaleCenser";
            surface.SetFloat("_Metallic", bronze ? .20f : 0);
            surface.SetFloat("_Smoothness", bronze ? .28f : .4f);
            AssetDatabase.CreateAsset(surface, surfacePath);
        }
        return surface;
    }

    static GameObject PrepareCeramicAltar(string meshName = "SanctuaryAltarCeramic",
        string surfaceName = "SanctuaryVaseScan", string censerName = null)
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var surfaces = censerName == null ? new[] { AltarMaterial(surfaceName) }
            : new[] { AltarMaterial(surfaceName), AltarMaterial(censerName) };
        string meshPath = CeramicFolder + meshName + ".fbx";
        var model = (ModelImporter)AssetImporter.GetAtPath(meshPath);
        model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        model.materialLocation = ModelImporterMaterialLocation.InPrefab;
        model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "SanctuarySurface"),
            AssetDatabase.LoadAssetAtPath<Material>(CeramicFolder + "SanctuarySurface.mat"));
        foreach (var surface in surfaces)
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), surface.name), surface);
        model.importAnimation = false;
        model.importCameras = false;
        model.importLights = false;
        model.isReadable = false;
        model.SaveAndReimport();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(meshPath);
        var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
        if (renderers.Length != 3 || renderers.Any(r => r.sharedMaterials.Length != surfaces.Length + 1 ||
            !surfaces.All(r.sharedMaterials.Contains) || !r.sharedMaterials.Any(m => m && m.name == "SanctuarySurface")))
            throw new InvalidOperationException("Expected three altar meshes with the remapped materials.");
        return prefab;
    }

    static void ConfigureCeramicInstance(GameObject replacement, string name = CeramicChild)
    {
        replacement.name = name;
        replacement.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        replacement.transform.localScale = Vector3.one;
        MP6SanctuaryAssets.ConfigureLOD(replacement);
        if (replacement.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new InvalidOperationException("The ceramic meshes must not alter altar contact.");
    }

    static IEnumerator CompareCeramicAltar(UXApp app, string profile)
    {
        app.TestMode = true;
        app.ReloadSettingsFrom(profile + ".settings");
        app.Prefs.hud = true;
        app.OverrideViewport(1440, 810, new Rect(0, 0, 1440, 810));
        app.Prefs.movementSpeed = 3.2f;
        var altar = CurrentAltar();
        var yaleInstalled = altar.Find(YaleChild);
        bool yale = yaleInstalled || SessionState.GetBool(ReviewKey + ".yale-altar", false);
        SessionState.EraseBool(ReviewKey + ".yale-altar");
        var miaInstalled = altar.Find(MiaChild);
        bool mia = yale || miaInstalled || SessionState.GetBool(ReviewKey + ".mia-altar", false);
        SessionState.EraseBool(ReviewKey + ".mia-altar");
        bool carved = SessionState.GetBool(ReviewKey + ".carved-altar", false);
        string prefix = carved ? "carved-altar-" : yale ? "yale-altar-" : (mia ? "mia-altar-" : "ceramic-altar-");
        var existing = altar.Find(CeramicChild);
        var oldGroup = altar.GetComponent<LODGroup>();
        var oldRenderers = oldGroup
            ? oldGroup.GetLODs().SelectMany(level => level.renderers).Distinct().ToArray()
            : Array.Empty<Renderer>();
        var replacement = existing ? existing.gameObject : UnityEngine.Object.Instantiate(
            AssetDatabase.LoadAssetAtPath<GameObject>(CeramicFolder + "SanctuaryAltarCeramic.fbx"), altar);
        if (existing)
        {
            var group = replacement.GetComponent<LODGroup>();
            if (!group || group.lodCount != 3 || oldRenderers.Any(renderer => renderer.enabled) ||
                oldGroup && oldGroup.enabled)
                throw new InvalidOperationException("Saved ceramic altar and original visual state are inconsistent.");
            Debug.Log("Ceramic altar: loaded saved scene installation with three LODs.");
        }
        else ConfigureCeramicInstance(replacement);
        var previous = replacement;
        if (mia && !carved)
        {
            if (!existing) throw new InvalidOperationException("Missing the Smithsonian comparison.");
            replacement = miaInstalled ? miaInstalled.gameObject : UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>(CeramicFolder + "SanctuaryAltarMia.fbx"), altar);
            if (!miaInstalled) ConfigureCeramicInstance(replacement, MiaChild);
            if (replacement.GetComponent<LODGroup>()?.lodCount != 3 ||
                replacement.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("Expected three Mia LODs and no new collision.");
            if (miaInstalled && (!replacement.activeSelf || previous.activeSelf))
                throw new InvalidOperationException("The saved scene must show the Mia pair only.");
        }
        if (yale)
        {
            previous = replacement;
            replacement = yaleInstalled ? yaleInstalled.gameObject : UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>(CeramicFolder + "SanctuaryAltarYale.fbx"), altar);
            if (!yaleInstalled) ConfigureCeramicInstance(replacement, YaleChild);
            if (replacement.GetComponent<LODGroup>()?.lodCount != 3 ||
                replacement.GetComponentsInChildren<Collider>(true).Length != 0 ||
                yaleInstalled && !replacement.activeSelf)
                throw new InvalidOperationException("Expected a visible Yale altar, three LODs and no new collision.");
        }
        if (carved)
        {
            ValidateCarvedAltar(altar, replacement);
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(MP6SanctuaryAssets.ModelPath("SanctuaryAltarYale"));
            previous = UnityEngine.Object.Instantiate(original, altar);
            ConfigureCeramicInstance(previous);
            previous.SetActive(false);
        }
        var contact = altar.Find("Furniture contact")?.GetComponent<BoxCollider>();
        if (!contact || !contact.enabled) throw new InvalidOperationException("Missing original altar contact.");
        var experience = app.GetComponent<TempleExperience>();
        var view = experience.spots.Single(item => item.id == "sanctuary-view");
        var flower = experience.spots.Single(item => item.id == "sanctuary-flower");

        void Toggle(bool enable)
        {
            replacement.SetActive(enable);
            if (mia)
            {
                previous.SetActive(!enable);
                return;
            }
            if (oldGroup) oldGroup.enabled = !enable;
            foreach (var renderer in oldRenderers) renderer.enabled = !enable;
        }

        IEnumerator Walk(Vector3 destination, float seconds)
        {
            Vector3 Delta() => Vector3.ProjectOnPlane(destination-app.actor.transform.position, Vector3.up);
            float timeout = Time.unscaledTime + seconds;
            while (Delta().magnitude > .12f && Time.unscaledTime < timeout)
            {
                var direction = Quaternion.Euler(0, -app.Follow.ViewYaw, 0) * Delta();
                app.Router.Value = Vector2.ClampMagnitude(new Vector2(direction.x,direction.z) * 2.2f, 1);
                yield return null;
            }
            app.Router.Value = Vector2.zero;
            app.Motor.HardStop();
            if (Delta().magnitude > .18f) throw new InvalidOperationException("Could not walk to " + destination +
                " from " + app.actor.transform.position);
        }

        IEnumerator Capture(string tag)
        {
            var camera = app.view;
            foreach (bool active in new[] {false, true})
            {
                Toggle(active);
                yield return null;
                Picture(camera, prefix + tag + (active ? "-after" : "-before"), 1440, 810);
            }
        }

        IEnumerator CaptureDoorSightline()
        {
            var camera = app.view;
            var pose = camera.transform;
            foreach (bool active in new[] {false, true})
            {
                Toggle(active);
                yield return null;
                Vector3 position = pose.position;
                Quaternion rotation = pose.rotation;
                float fov = camera.fieldOfView;
                var visitorRenderers = app.actor.GetComponentsInChildren<Renderer>()
                    .Where(renderer => renderer.enabled).ToArray();
                try
                {
                    foreach (var renderer in visitorRenderers) renderer.enabled = false;
                    pose.position = new Vector3(0, 5.265f, 25f);
                    pose.LookAt(new Vector3(0, 6.65f, 48.8f));
                    camera.fieldOfView = 55;
                    Picture(camera, prefix + "door-eye" + (active ? "-after" : "-before"), 1440, 810);
                }
                finally
                {
                    foreach (var renderer in visitorRenderers) renderer.enabled = true;
                    pose.SetPositionAndRotation(position, rotation);
                    camera.fieldOfView = fov;
                }
            }
        }

        Toggle(true);
        Place(app, new Vector3(0, 3.641f, 25.55f));
        app.Follow.Yaw = 0;
        app.Follow.Pitch = 0;
        for (int i = 0; i < 24; i++) yield return null;
        var entry = Capture("entry");
        while (entry.MoveNext()) yield return entry.Current;
        var doorway = CaptureDoorSightline();
        while (doorway.MoveNext()) yield return doorway.Current;
        var middle = Walk(new Vector3(0,3.641f,37.3f), 11);
        while (middle.MoveNext()) yield return middle.Current;
        var approach = Walk(view.approach, 10);
        while (approach.MoveNext()) yield return approach.Current;
        Debug.Log("Ceramic altar: continuous player walk from entrance to observation.");
        float settle = Time.unscaledTime + .35f;
        while (Time.unscaledTime < settle) yield return null;
        ExecuteEvents.Execute(experience.Primary.gameObject,
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
            ExecuteEvents.pointerClickHandler);
        settle = Time.unscaledTime + 1.05f;
        while (Time.unscaledTime < settle) yield return null;
        if (experience.ActiveSpotId != view.id) throw new InvalidOperationException("Cannot open sanctuary view.");
        var near = Capture("near");
        while (near.MoveNext()) yield return near.Current;
        if (!app.TryBack() || app.ActivityOpen) throw new InvalidOperationException("Observation did not return control.");
        if (mia && !yaleInstalled) yield break;
        float attemptUntil = Time.unscaledTime + 1.4f;
        while (Time.unscaledTime < attemptUntil)
        {
            var forward = Quaternion.Euler(0, -app.Follow.ViewYaw, 0) * Vector3.forward;
            app.Router.Value = new Vector2(forward.x, forward.z);
            yield return null;
        }
        app.Router.Value = Vector2.zero;
        app.Motor.HardStop();
        float stoppedAt = app.actor.transform.position.z;
        if (stoppedAt >= 45.51f || stoppedAt <= view.approach.z + .1f)
            throw new InvalidOperationException($"Unexpected stop at the sanctuary boundary: {stoppedAt:F3} m.");
        Debug.Log($"Ceramic altar: player stopped at the original sanctuary boundary ({stoppedAt:F3} m).");
        var aisleEntry = Walk(new Vector3(3.35f, 3.641f, 43.8f), 9);
        while (aisleEntry.MoveNext()) yield return aisleEntry.Current;
        var aisle = Walk(new Vector3(3.35f, 3.641f, 46.8f), 9);
        while (aisle.MoveNext()) yield return aisle.Current;
        var aisleReturn = Walk(new Vector3(3.35f, 3.641f, 43.8f), 9);
        while (aisleReturn.MoveNext()) yield return aisleReturn.Current;
        Debug.Log("Ceramic altar: east side aisle remains accessible.");
        var offering = Walk(flower.approach, 8);
        while (offering.MoveNext()) yield return offering.Current;
        settle = Time.unscaledTime + .35f;
        while (Time.unscaledTime < settle) yield return null;
        if (!experience.Primary.gameObject.activeInHierarchy)
            throw new InvalidOperationException("Offering no longer available.");
        Debug.Log("Ceramic altar: original contact present, observation returns to walking, flower offering reachable.");
        if (carved)
        {
            var camera = app.view;
            Vector3 aim = altar.TransformPoint(new Vector3(0,.65f,0));
            foreach (var shot in new[] {
                (tag:"front-detail", offset:new Vector3(.15f,.55f,-2.15f), width:1440, height:810, field:43f),
                (tag:"side-detail", offset:new Vector3(1.35f,.65f,-1.95f), width:1440, height:810, field:45f),
                (tag:"portrait", offset:new Vector3(.45f,1.03f,-2.55f), width:720, height:1280, field:53f)
            })
            {
                app.OverrideViewport(shot.width, shot.height,
                    new Rect(0, 0, shot.width, shot.height));
                foreach (bool show in new[] { false, true })
                {
                    Toggle(show);
                    yield return null;
                    if (shot.tag == "front-detail")
                        InspectAltarRenderers(altar, show);
                    camera.transform.position = aim + shot.offset;
                    camera.transform.LookAt(aim);
                    camera.fieldOfView = shot.field;
                    Picture(camera, prefix + shot.tag + (show ? "-after" : "-before"), shot.width, shot.height);
                }
            }
        }
    }
}
