using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    const string ApprovedTablet = "NT1 | Lịch Đại Tổ Sư";
    const string ApprovedEast = "D2 | Địa Tạng altar";
    const string EastWorshipFolder = "Assets/EastDaylight/Worship/";
    const string EastWorshipScene = "Assets/EastDaylight/D2Craft.unity";

    public static void InstallAndReviewApprovedWorship()
    {
        EditorSceneManager.OpenScene(Scene);
        InstallCollectiveTablet();
        InstallEastWorship();
        const string notices = "Assets/StreamingAssets/ThirdPartyNotices.txt";
        WriteWorshipCredit(notices, "Ancestral Tablet — StanSong", "https://sketchfab.com/3d-models/ancestral-tablet-ba1c6941051b4610913009dca3a23afd",
            "Added the Vietnamese collective dedication to the front; source mesh and texture retained, converted to FBX and URP.");
        WriteWorshipCredit(notices, "Ksitigarbha Bodhisattva - Statue — WhiteLotus (Truong Kieu Van)",
            "https://sketchfab.com/3d-models/ksitigarbha-bodhisattva-statue-86ac52263ea74a16ac2bf8900dcd8456",
            "Selected the original statue, jewel and staff meshes; converted to FBX and URP and placed at uniform scale.");
        AssetDatabase.SaveAssets();
        Review("approved-worship");
    }

    static void WriteWorshipCredit(string file, string credit, string source, string adaptation)
    {
        if (!File.ReadAllText(file).Contains(credit))
            File.AppendAllText(file, $"\n{credit}\n{source}\nCC BY 4.0: https://creativecommons.org/licenses/by/4.0/\nAdaptation: {adaptation}\n");
    }

    static void InstallCollectiveTablet()
    {
        var detail = EditorSceneManager.OpenScene(NorthDetail, OpenSceneMode.Additive);
        var front = detail.GetRootGameObjects().Single(root => root.name == NorthWorshipRoot);
        var table = front.transform.Find("ConsoleTable").gameObject;
        var censer = front.transform.Find(NorthWorshipCenser);
        var previous = front.transform.Find(ApprovedTablet);
        if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        const float tabletZ = 82.747f;
        const float censerZ = 82.542f;
        float support = NorthWorshipTop(table, tabletZ);
        float frontSupport = NorthWorshipTop(table, censerZ);
        if (Mathf.Abs(support - 1.291f) > .025f || Mathf.Abs(frontSupport - support) > .02f)
            throw new InvalidOperationException($"Unexpected table support for long vị: {support:F3} / {frontSupport:F3}.");
        var wood = ApprovedWorshipMaterial(NorthWorshipFolder, "CollectiveTablet", true);
        var inkPath = NorthWorshipFolder + "CollectiveTabletInk.mat";
        var ink = AssetDatabase.LoadAssetAtPath<Material>(inkPath);
        if (!ink)
        {
            ink = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(ink, inkPath);
        }
        ink.SetColor("_BaseColor", new Color(.88f, .68f, .32f));
        ink.SetFloat("_Cull", 0);
        ink.SetFloat("_Smoothness", .32f);
        EditorUtility.SetDirty(ink);
        var tablet = ApprovedWorshipInstance(front.transform, NorthWorshipFolder + "AncestorCollectiveTablet.fbx",
            ApprovedTablet, new Vector3(0, support, tabletZ), .64f, 180);
        foreach (var filter in tablet.GetComponentsInChildren<MeshFilter>())
        {
            bool lettering = filter.name.StartsWith("TabletLettering", StringComparison.Ordinal);
            if (!lettering && (filter.sharedMesh.triangles.Length / 3 != 520 || filter.sharedMesh.uv.Length != filter.sharedMesh.vertexCount))
                throw new InvalidOperationException("The tablet stock mesh no longer matches its source.");
            filter.GetComponent<MeshRenderer>().sharedMaterial = lettering ? ink : wood;
        }
        var burnerBounds = NorthWorshipBounds(censer.gameObject);
        censer.position += new Vector3(0, frontSupport - burnerBounds.min.y, censerZ - burnerBounds.center.z);
        burnerBounds = NorthWorshipBounds(censer.gameObject);
        var tabletBounds = NorthWorshipBounds(tablet);
        var tabletop = NorthWorshipBounds(table);
        if (tabletBounds.min.z - burnerBounds.max.z < .017f ||
            tabletBounds.max.z > tabletop.max.z - .022f || burnerBounds.min.z < tabletop.min.z + .022f)
            throw new InvalidOperationException($"No room for the collective long vị behind the censer: {tabletBounds} / {burnerBounds}.");
        PlaceWorshipLight(tablet.transform, "NT1 | light on collective dedication",
            new Vector3(-.54f, 2.36f, 81.36f), new Vector3(0, 1.73f, tabletZ), 2.15f, 43, 3.2f);
        Debug.Log($"APPROVED NT1 tablet {tabletBounds.size:F3}; z={tabletZ}, y={support}; clear to censer {tabletBounds.min.z-burnerBounds.max.z:F3} m.");
        SaveWorshipDetail(detail);
    }

    static void InstallEastWorship()
    {
        var detail = EditorSceneManager.OpenScene(EastWorshipScene, OpenSceneMode.Additive);
        var prior = detail.GetRootGameObjects().SingleOrDefault(root => root.name == ApprovedEast);
        if (prior) UnityEngine.Object.DestroyImmediate(prior);
        if (detail.GetRootGameObjects().Single().name != "A1-03 | mobile to MP1")
            throw new InvalidOperationException("Unexpected D2 exterior root.");
        var altar = new GameObject(ApprovedEast);
        SceneManager.MoveGameObjectToScene(altar, detail);
        const float x = 55;
        const float floor = .90f;
        const float figureZ = -20.42f;
        const float frontZ = -22.65f;
        Physics.SyncTransforms();
        foreach (float dx in new[] {-.96f, 0f, .96f})
        foreach (float z in new[] {figureZ, frontZ, -24.0f})
        {
            if (!Physics.Raycast(new Vector3(x+dx, 1.38f, z), Vector3.down, out var hit, .69f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y-floor) > .035f)
                throw new InvalidOperationException($"D2 arrangement intersects the floor or a structure at ({x+dx}, {z}).");
        }
        var baseRoot = new GameObject("D2 | stone altar platform");
        baseRoot.transform.SetParent(altar.transform, false);
        baseRoot.transform.position = new Vector3(x, floor, figureZ);
        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/ArrivalMP1/Granite.mat");
        if (!stone) throw new InvalidOperationException("Missing existing temple stone material.");
        var profile = new Assembly((_,_) => Color.white);
        profile.Beam(new Vector3(0, -.012f, 0), new Vector3(0, .12f, 0), 1.56f, .93f, .038f);
        profile.Beam(new Vector3(0, .12f, 0), new Vector3(0, .60f, 0), 1.38f, .80f, .034f);
        profile.Beam(new Vector3(0, .60f, 0), new Vector3(0, .71f, 0), 1.51f, .90f, .032f);
        profile.Store(baseRoot.transform, "D2 stepped stone altar platform", stone, EastWorshipFolder.TrimEnd('/'));
        var baseBounds = NorthWorshipBounds(baseRoot);
        AddWorshipContact(baseRoot, baseBounds);
        var figure = ApprovedWorshipInstance(altar.transform, EastWorshipFolder + "WhiteLotusKsitigarbha.fbx",
            "D2 | WhiteLotus Địa Tạng", new Vector3(x, baseBounds.max.y, figureZ), 2.317f, 180);
        var body = ApprovedWorshipMaterial(EastWorshipFolder, "KsitigarbhaBody", false);
        var pearl = ApprovedWorshipMaterial(EastWorshipFolder, "KsitigarbhaPearl", false);
        var staff = ApprovedWorshipMaterial(EastWorshipFolder, "KsitigarbhaStaff", false);
        var surfaces = figure.GetComponentsInChildren<MeshFilter>();
        if (surfaces.Length != 8 || surfaces.Sum(filter => filter.sharedMesh.triangles.Length / 3) != 644612 ||
            surfaces.Any(filter => filter.sharedMesh.uv.Length != filter.sharedMesh.vertexCount))
            throw new InvalidOperationException("D2 statue does not match the Blender conversion.");
        foreach (var filter in surfaces)
            filter.GetComponent<MeshRenderer>().sharedMaterial =
                filter.name.StartsWith("MinhChau", StringComparison.Ordinal) ? pearl :
                filter.name.StartsWith("TichTruong", StringComparison.Ordinal) ? staff : body;
        var figureBounds = NorthWorshipBounds(figure);
        if (!baseBounds.Contains(new Vector3(figureBounds.min.x, baseBounds.center.y, figureBounds.min.z)) ||
            !baseBounds.Contains(new Vector3(figureBounds.max.x, baseBounds.center.y, figureBounds.max.z)))
            throw new InvalidOperationException($"D2 statue overhangs the stone platform: {figureBounds} / {baseBounds}.");

        var table = PlaceNorthWorshipSource(altar.transform, "ConsoleTable", NorthWorshipMaterial(), 13648,
            new Vector3(x, floor, frontZ), 1.22f, false, 0);
        var tableBounds = NorthWorshipBounds(table);
        AddWorshipContact(table, tableBounds);
        var censerMat = NorthWorshipMaterial(NorthWorshipCenser, "AncestorKcdfCenserBase.jpeg",
            "AncestorKcdfCenserNormal.jpeg", null, 1f-.957705149f);
        var lampMat = NorthWorshipMaterial(NorthWorshipLamp, "AncestorUnhyunCandlestickBase.png",
            "AncestorUnhyunCandlestickNormal.png", "AncestorUnhyunCandlestickMetalSmooth.png");
        foreach (float dx in new[] {-.69f, 0f, .69f})
        {
            bool censer = dx == 0;
            float top = NorthWorshipTop(table, frontZ, x+dx);
            if (top < 1.65f || top > 1.74f)
                throw new InvalidOperationException($"D2 front table does not support the object: {top:F3}.");
            var item = PlaceNorthWorshipSource(altar.transform, censer ? NorthWorshipCenser : NorthWorshipLamp,
                censer ? censerMat : lampMat, censer ? 100000 : 41088,
                new Vector3(x+dx, top, frontZ), censer ? .29f : .40f, true, 0);
            var placed = NorthWorshipBounds(item);
            if (placed.min.z < tableBounds.min.z+.025f || placed.max.z > tableBounds.max.z-.025f)
                throw new InvalidOperationException($"D2 offering object overhangs its table: {placed}.");
        }
        PlaceWorshipLight(altar.transform, "D2 | daylight toward altar",
            new Vector3(54.40f, 4.25f, -24.1f), new Vector3(x, 2.75f, figureZ), 5.5f, 57, 8);
        Debug.Log($"APPROVED D2 altar stone {baseBounds.size:F3}; figure {figureBounds.size:F3}; front table {tableBounds.size:F3}.");
        SaveWorshipDetail(detail);
    }

    static void SaveWorshipDetail(Scene detail)
    {
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(detail);
        if (!EditorSceneManager.SaveScene(detail) || !EditorSceneManager.CloseScene(detail, true))
            throw new InvalidOperationException("Could not save the worship detail scene.");
    }

    static void PlaceWorshipLight(Transform parent, string label, Vector3 origin, Vector3 aim, float range, float angle, float brightness)
    {
        var light = new GameObject(label).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.position = origin;
        light.transform.LookAt(aim);
        light.type = LightType.Spot;
        light.range = range;
        light.spotAngle = angle;
        light.innerSpotAngle = angle * .74f;
        light.intensity = brightness;
        light.color = new Color(.99f, .96f, .91f);
        light.shadows = LightShadows.None;
    }

    static GameObject ApprovedWorshipInstance(Transform parent, string fbx, string label, Vector3 foot, float height, float yaw)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (!model) throw new InvalidOperationException("Missing verified FBX: " + fbx);
        var anchor = new GameObject(label);
        anchor.transform.SetParent(parent, false);
        anchor.transform.rotation = Quaternion.Euler(0, yaw, 0);
        PrefabUtility.InstantiatePrefab(model, anchor.transform);
        anchor.transform.localScale *= height / NorthWorshipBounds(anchor).size.y;
        var bounds = NorthWorshipBounds(anchor);
        anchor.transform.position += foot - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return anchor;
    }

    static void AddWorshipContact(GameObject target, Bounds bounds)
    {
        var collider = target.AddComponent<BoxCollider>();
        collider.center = target.transform.InverseTransformPoint(bounds.center);
        var scale = target.transform.lossyScale;
        collider.size = new Vector3(bounds.size.x / scale.x, bounds.size.y / scale.y, bounds.size.z / scale.z);
    }

    static Material ApprovedWorshipMaterial(string folder, string tag, bool occlusion)
    {
        string path = folder + tag + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        Texture2D Texture(string suffix, bool srgb, bool alpha, bool normal = false)
        {
            string local = folder+tag+suffix+".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(local);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(local);
        }
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap", Texture("Base", true, false));
        var mask = Texture("Packed", false, true);
        material.SetTexture("_MetallicGlossMap", mask);
        material.SetFloat("_Cull", 0);
        material.SetFloat("_Smoothness", 1);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        if (occlusion)
        {
            material.SetTexture("_OcclusionMap", mask);
            material.SetTexture("_BumpMap", Texture("Normal", false, false, true));
            material.EnableKeyword("_OCCLUSIONMAP");
            material.EnableKeyword("_NORMALMAP");
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static IEnumerator CompareApprovedWorship(UXApp app)
    {
        var north = UnityEngine.Object.FindAnyObjectByType<NorthHallResidency>();
        var east = UnityEngine.Object.FindAnyObjectByType<EastHallStream>();
        Place(app, new Vector3(0, .05f, 74.1f));
        float deadline = Time.realtimeSinceStartup+22;
        while (!north.Bound && Time.realtimeSinceStartup < deadline) yield return null;
        var tablet = GameObject.Find(ApprovedTablet);
        if (!north.Bound || !tablet || tablet.scene.path != NorthDetail || tablet.GetComponentsInChildren<MeshRenderer>().Length != 5)
            throw new InvalidOperationException("The tablet did not stream through NT1Close.");
        var camera = app.view;
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        camera.transform.position = new Vector3(0,2.07f,80.68f);
        camera.transform.LookAt(new Vector3(0,1.74f,83.10f));
        camera.fieldOfView = 52;
        Picture(camera, "approved-nt1-altar", 1440, 810);
        app.OverrideViewport(900,1100,new Rect(0,0,900,1100));
        camera.transform.position = new Vector3(.16f,1.93f,81.39f);
        camera.transform.LookAt(new Vector3(0,1.73f,82.72f));
        camera.fieldOfView = 37;
        Picture(camera, "approved-nt1-inscription", 900, 1100);

        Place(app,new Vector3(55,.04f,-35.2f));
        deadline = Time.realtimeSinceStartup+24;
        while (!east.Bound && Time.realtimeSinceStartup < deadline) yield return null;
        var altar = GameObject.Find(ApprovedEast);
        if (!east.Bound || !altar || altar.scene.path != EastWorshipScene)
            throw new InvalidOperationException("The approved D2 altar did not load through EastHallStream.");
        var motor = new LocalMotor(app.actor) {Speed=3.2f};
        for (int i=0; i<215; i++)
        {
            motor.SetIntent(Vector2.up,0);
            motor.Tick(1f/60);
            if (i%8==0) yield return null;
        }
        motor.HardStop();
        var porch = app.actor.transform.position;
        if (porch.y<.87f || porch.z<-28.7f || porch.z>-27.55f)
            throw new InvalidOperationException($"Unexpected D2 porch approach: {porch:F3}.");
        app.OverrideViewport(1440,810,new Rect(0,0,1440,810));
        camera.transform.position = porch + new Vector3(0,1.65f,-1.0f);
        camera.transform.LookAt(new Vector3(55,3.0f,-27.7f));
        camera.fieldOfView = 61;
        Picture(camera, "approved-d2-porch", 1440, 810);
        var contacts = altar.GetComponentsInChildren<BoxCollider>();
        var ray = new Ray(new Vector3(55,1.38f,-24.6f),Vector3.forward);
        if (contacts.Length!=2 || contacts.Any(c => !c.Raycast(ray,out _,5)))
            throw new InvalidOperationException("D2 platform or table collider failed from the approach line.");
        camera.transform.position = new Vector3(55,2.55f,-26.4f);
        camera.transform.LookAt(new Vector3(55,2.42f,-20.53f));
        camera.fieldOfView = 52;
        Picture(camera, "approved-d2-altar", 1440, 810);
        camera.transform.position = new Vector3(57.10f,2.64f,-23.72f);
        camera.transform.LookAt(new Vector3(55,2.28f,-20.79f));
        camera.fieldOfView = 49;
        Picture(camera, "approved-d2-oblique", 1440, 810);
        app.OverrideViewport(900,1100,new Rect(0,0,900,1100));
        camera.transform.position = new Vector3(55.27f,2.94f,-22.65f);
        camera.transform.LookAt(new Vector3(55,2.96f,-20.5f));
        camera.fieldOfView = 46;
        Picture(camera, "approved-d2-face-hands", 900, 1100);
        for (int i=0; i<155; i++)
        {
            motor.SetIntent(Vector2.down,0);
            motor.Tick(1f/60);
            if (i%8==0) yield return null;
        }
        motor.HardStop();
        var exit = app.actor.transform.position;
        if (exit.z>-33 || exit.y>.15f) throw new InvalidOperationException($"D2 return did not reach the courtyard: {exit:F3}.");
        Debug.Log($"APPROVED WORSHIP REVIEW COMPLETE. D2 porch stop {porch:F3}; courtyard return {exit:F3}; both altar contacts passed.");
    }
}
