using System;
using System.Linq;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    private const string FinalSanctuaryFolder = "Assets/GableApproach/Interior/MP2/SanctuaryFinal/";
    private const string FinalSanctuaryRoot = "MP6 | sanctuary and flower offering";
    private const string SanctuaryKey = "Sanctuary | soft reflected key";

    public static void InstallSanctuaryRefinement()
    {
        MP6SanctuaryAssets.Prepare();
        var scene = EditorSceneManager.OpenScene(Scene);
        var root = GameObject.Find(FinalSanctuaryRoot).transform;
        var statue = root.Find("SanctuaryStatue");
        MP6SanctuaryAssets.ConfigureLOD(statue.gameObject);
        ConfigureSanctuaryLight(statue, root.Find(SanctuaryKey).GetComponent<Light>());
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the refined sanctuary");
    }

    public static void InstallSanctuaryProduction()
    {
        MP6SanctuaryAssets.Prepare();
        var scene = EditorSceneManager.OpenScene(Scene);
        var experience = UnityEngine.Object.FindAnyObjectByType<TempleExperience>();
        var datum = GameObject.Find("A | future artwork placement datum").transform;
        var previous = datum.parent.Find(FinalSanctuaryRoot);
        experience.spots = experience.spots.Where(spot => spot.id != "sanctuary-flower").ToArray();
        if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var root = new GameObject(FinalSanctuaryRoot).transform;
        root.SetParent(datum.parent, false);

        GameObject Import(string file, Vector3 position)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(FinalSanctuaryFolder + file + ".fbx");
            if (!source) throw new InvalidOperationException("Missing sanctuary art " + file);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            instance.transform.SetParent(root, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 180, 0));
            MP6SanctuaryAssets.ConfigureLOD(instance);
            return instance;
        }

        var statue = Import("SanctuaryStatue", datum.position);
        AddSanctuaryLight(statue.transform, root);
        var altar = Import("SanctuaryAltar", new Vector3(0,3.635f,46.15f));
        var stand = Import("SanctuaryFlowerStand", new Vector3(-1.65f,3.635f,44.8f));
        AddContact(altar.transform, new Vector3(0,.39f,0), new Vector3(1.65f,.78f,.65f));
        AddContact(stand.transform, new Vector3(0,.36f,0), new Vector3(.59f,.72f,.38f));

        experience.offeringFlower = PrepareOfferingLotus();

        Transform Mark(string name, Vector3 position, Quaternion rotation)
        {
            var mark = new GameObject(name).transform;
            mark.SetParent(root, false);
            mark.SetPositionAndRotation(position, rotation);
            return mark;
        }

        var rest = Mark("Flower | final resting pose", new Vector3(-1.70f,4.49f,44.76f), Quaternion.Euler(0, 65, 0));
        var grip = Mark("Flower | reach at release", rest.position + Vector3.up * .02f, Quaternion.identity);
        var offer = Mark("Flower | visitor mark", new Vector3(-1.65f,3.641f,44.29f), Quaternion.identity);
        experience.spots = experience.spots.Append(new TempleExperience.Spot
        {
            id = "sanctuary-flower", anchor = offer, approach = offer.position, radius = .68f, height = .23f,
            faceView = true, pitch = 12, flowerRest = rest, flowerGrip = grip,
            label = new[]{"Dâng hoa", "Offer a flower", "献花"}
        }).ToArray();
        var salute = experience.spots.Single(spot => spot.id == "sanctuary-salute");
        salute.label = new[]{"Chắp tay", "Join palms", "合掌"};
        salute.anchor.name = "Standing worship | join palms or bow";

        var provisional = datum.parent.Find("MP2 | worship staging (provisional)");
        var proxyPlinth = provisional.Find("One-image mounting stand | empty proxy");
        var proxyAltar = provisional.Find("Front layer | empty provisional table");
        if (!proxyPlinth || !proxyAltar) throw new InvalidOperationException("Expected v72 staging proxies");
        proxyPlinth.gameObject.SetActive(false);
        proxyAltar.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save sanctuary production");
    }

    private static void AddSanctuaryLight(Transform statue, Transform parent)
    {
        const int statueLayer = 19;
        foreach (var renderer in statue.GetComponentsInChildren<Renderer>())
            renderer.gameObject.layer = statueLayer;
        var key = new GameObject(SanctuaryKey);
        key.transform.SetParent(parent,false);
        ConfigureSanctuaryLight(statue, key.AddComponent<Light>());
    }

    private static void ConfigureSanctuaryLight(Transform statue, Light light)
    {
        const int statueLayer = 19;
        light.transform.position = statue.position + new Vector3(-.76f,2.46f,-2.96f);
        light.transform.LookAt(statue.position + Vector3.up * 1.22f);
        light.type = LightType.Spot;
        light.color = new Color(1f,.93f,.85f);
        light.intensity = 4.9f;
        light.range = 6f;
        light.innerSpotAngle = 24;
        light.spotAngle = 47;
        light.shadows = LightShadows.None;
        light.cullingMask = 1 << statueLayer;
    }

    private static GameObject PrepareOfferingLotus()
    {
        string path = FinalSanctuaryFolder + "OfferingLotus.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (!importer) throw new InvalidOperationException("Missing authored offering flower");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidOperationException("Missing existing URP Lit shader");
        var palette = new (string name,Color color,float smoothness)[]
        {
            ("Lotus Stem",new Color(.24f,.38f,.11f),.27f),
            ("Lotus Sepals",new Color(.35f,.47f,.18f),.25f),
            ("Lotus Petals Rose",new Color(.79f,.37f,.44f),.29f),
            ("Lotus Petals Blush",new Color(.89f,.59f,.64f),.25f),
            ("Lotus Petals Inner",new Color(.96f,.76f,.74f),.28f),
            ("Lotus Heart",new Color(.93f,.69f,.23f),.24f)
        };
        foreach (var (name,color,smoothness) in palette)
        {
            var materialPath = FinalSanctuaryFolder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(shader) { name = name };
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", smoothness);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),name), material);
        }
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.importAnimation = false;
        importer.bakeAxisConversion = true;
        importer.SaveAndReimport();
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var wrapper = new GameObject("Lotus offering");
        try
        {
            var geometry = (GameObject)PrefabUtility.InstantiatePrefab(source, wrapper.scene);
            geometry.transform.SetParent(wrapper.transform,false);
            var renderer = geometry.GetComponentInChildren<MeshRenderer>();
            if (!renderer || renderer.sharedMaterials.Any(m => !m || m.shader != shader))
                throw new InvalidOperationException("Offering lotus materials did not remap");
            var bounds = renderer.bounds;
            Debug.Log($"Full temple: offering mesh dimensions {bounds.size:F3}; rotation {geometry.transform.localEulerAngles:F1}");
            if (bounds.size.z < .25f || bounds.size.y > .18f)
                throw new InvalidOperationException("Expected the authored offering lotus to extend along local Z");
            return PrefabUtility.SaveAsPrefabAsset(wrapper, FinalSanctuaryFolder + "OfferingLotus.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(wrapper); }
    }

    private static void AddContact(Transform parent, Vector3 center, Vector3 size)
    {
        var contact = new GameObject("Furniture contact");
        contact.transform.SetParent(parent, false);
        contact.layer = 10;
        var collider = contact.AddComponent<BoxCollider>();
        collider.center = center;
        collider.size = size;
    }

    public static void SmokeTempleProduction() => Review("full-temple");

    private static IEnumerator ReviewFullTemple(UXApp app, MP1Journey journey, string profile)
    {
        var steps = PlayFullTemple(app, journey, profile);
        while (steps.MoveNext())
        {
            if (steps.Current is IEnumerator step)
            {
                while (step.MoveNext())
                {
                    if (step.Current is IEnumerator wait)
                        while (wait.MoveNext()) yield return null;
                    else yield return null;
                }
            }
            else yield return null;
        }
    }

    private static IEnumerator PlayFullTemple(UXApp app, MP1Journey journey, string profile)
    {
        var experience = app.GetComponent<TempleExperience>();
        var actor = app.actor.transform;
        if (Environment.GetEnvironmentVariable("VT_MP1_HALL_AUDIO") == "1")
        {
            yield return Environment.GetEnvironmentVariable("VT_MP1_HALL_AUDIO_SCOPE") == "continuity"
                ? VerifyAudioContinuity(app, journey) : VerifyHallAudio(app, journey);
            yield break;
        }
        if (Environment.GetEnvironmentVariable("VT_MP1_INFORMATION_ACTIVITY") == "1")
        {
            yield return ReviewInformationActivity(app, journey, profile);
            yield break;
        }
        if (Environment.GetEnvironmentVariable("VT_MP1_OBSERVATION_REVIEW") == "1")
        {
            yield return ReviewObservation(app, profile);
            yield break;
        }
        if (Environment.GetEnvironmentVariable("VT_MP1_LOTUS_WIND_REVIEW") == "1")
        {
            yield return ReviewLotusWind(app, profile);
            yield break;
        }
        var visitor = actor.GetComponentInChildren<VisitorLocomotion>();
        var sceneRoot = GameObject.Find(FinalSanctuaryRoot);
        var stand = experience.spots.Single(p => p.id == "sanctuary-flower");
        bool portrait = File.ReadAllText(profile).Contains("\"male\"");
        int width = portrait ? 540 : 960, height = portrait ? 960 : 540;
        app.ReloadSettingsFrom(profile+".settings");
        app.TestMode = true;
        app.OverrideViewport(width,height,new Rect(20,15,width-40,height-40));
        app.Prefs.movementSpeed = 3.2f;
        var target = RenderTexture.GetTemporary(width,height,24);
        app.view.targetTexture = target;

        void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
            Debug.Log("Full temple: " + detail);
        }
        IEnumerator Wait(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until) yield return null;
        }
        IEnumerator WaitFor(Func<bool> condition, float timeout, string message)
        {
            float until = Time.unscaledTime + timeout;
            while (!condition() && Time.unscaledTime < until) yield return null;
            Check(condition(),message);
        }
        void Tap(Button button)
        {
            Check(button.gameObject.activeInHierarchy, "visible: " + button.GetComponentInChildren<Text>().text);
            ExecuteEvents.Execute(button.gameObject,
                new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                ExecuteEvents.pointerClickHandler);
        }
        IEnumerator Walk(Vector3 point)
        {
            float until = Time.unscaledTime + 9;
            Vector3 Error()
            {
                var error = point - actor.position;
                return new Vector3(error.x,0,error.z);
            }
            while (Error().magnitude > .085f && Time.unscaledTime < until)
            {
                var direction = Quaternion.Euler(0,-app.Follow.ViewYaw,0) * Error();
                app.Router.Value = Vector2.ClampMagnitude(new Vector2(direction.x,direction.z) * 2.2f,1);
                yield return null;
            }
            app.Router.Value = Vector2.zero;
            app.Motor.HardStop();
            Check(Error().magnitude < .14f, $"walked to {point.x:F2}/{point.z:F2}");
        }
        void Frame(string title)
        {
            var active = RenderTexture.active;
            var image = new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,width,height),0,0);
                image.Apply();
                string series = Environment.GetEnvironmentVariable("VT_MP1_TEMPLE_EVIDENCE") ?? "full-temple";
                File.WriteAllBytes(Evidence + "Views/" + series + "-" +
                    (portrait ? "portrait" : "landscape") + "-" + title + ".png", image.EncodeToPNG());
            }
            finally { RenderTexture.active = active; UnityEngine.Object.Destroy(image); }
        }

        Check(sceneRoot && sceneRoot.GetComponentsInChildren<LODGroup>().Count(group => group.enabled) == 3,
            "authored statue and LOD are in MP1Visit");
        Check(sceneRoot.GetComponentsInChildren<Light>().Length == 1 &&
            sceneRoot.GetComponentInChildren<Light>().shadows == LightShadows.None,
            "only one localized no-shadow light for the statue");
        Check(visitor && visitor.CeremonyHand && visitor.name.Contains("R04"), "production visitor and offering grip available");
        bool offeringOnly = Environment.GetEnvironmentVariable("VT_MP1_OFFERING_REVIEW") == "1";
        Place(app,new Vector3(0,3.641f,33.5f));
        actor.rotation = Quaternion.identity;
        yield return Wait(.45f);
        if (offeringOnly) Place(app,stand.approach + new Vector3(.25f,0,-.77f));
        else
        {
            var salute = experience.spots.Single(p => p.id == "sanctuary-salute");
            yield return Walk(salute.approach);
            yield return Wait(.4f);
            var feet = actor.position;
            var zoom = app.Follow.ZoomGoal;
            Tap(experience.Primary);
            yield return WaitFor(() => experience.Current == TempleExperience.Activity.Salute &&
                visitor.CeremonyProgress is > .45f and < .90f, 3, "salute plays on the visitor");
            Check(Vector3.Distance(feet,actor.position) < .02f, "feet stay at worship mark");
            Frame("salute");
            if (Environment.GetEnvironmentVariable("VT_MP1_PALM_REVIEW") == "1")
            {
                var animator = visitor.GetComponent<Animator>();
                var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
                var center = (left.position + right.position) * .5f;
                var side = actor.InverseTransformDirection(left.position - right.position).x < 0 ? -1 : 1;
                var wristField = typeof(VisitorLocomotion).GetField("leftPalmFrame",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var rightField = typeof(VisitorLocomotion).GetField("rightPalmFrame",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var leftNormal = left.rotation * (Quaternion)wristField.GetValue(visitor) * Vector3.up;
                var rightNormal = right.rotation * (Quaternion)rightField.GetValue(visitor) * Vector3.up;
                Check(Vector3.Dot(leftNormal, -actor.right * side) > .85f &&
                    Vector3.Dot(rightNormal, actor.right * side) > .85f, "held salute palms face one another");
                Check(Vector3.Distance(left.position, right.position) is > .025f and < .105f,
                    "wrist spacing keeps both hands at the chest");
                var previousPosition = app.view.transform.position;
                var previousRotation = app.view.transform.rotation;
                app.view.transform.position = center + actor.forward * 1.02f + actor.right * .54f + Vector3.up * .31f;
                app.view.transform.LookAt(center + Vector3.up * .14f);
                Picture(app.view, portrait ? "visitor-palms-male-detail" : "visitor-palms-female-detail", width, height);
                app.view.transform.SetPositionAndRotation(previousPosition, previousRotation);
                app.view.targetTexture = target;
            }
            if (salute.holdSalute) Tap(experience.Primary);
            yield return WaitFor(() => !app.ActivityOpen, 3, "salute ends and returns to walking");
            Check(Mathf.Abs(zoom-app.Follow.ZoomGoal)<.01f, "salute restores user zoom");
            Tap(experience.Secondary);
            yield return WaitFor(() => experience.Current == TempleExperience.Activity.Bow &&
                visitor.CeremonyProgress is > .48f and < .70f, 4, "bow plays in place");
            Frame("bow");
            experience.SendMessage("OnApplicationPause",true);
            yield return Wait(.4f);
            Check(!app.ActivityOpen, "background cancels bow");
        }

        var flowerEntry = stand.approach + new Vector3(.25f,0,-.46f);
        yield return Walk(flowerEntry);
        yield return Wait(.4f);
        Check(Vector3.Distance(actor.position,stand.approach) > .35f,
            "flower action available outside the original interaction radius");
        var entry = actor.position;
        Tap(experience.Primary);
        Check(Vector3.Distance(entry,actor.position) < .01f && visitor.CeremonyHand.childCount == 0,
            "flower entry keeps position until walking to the mark");
        Tap(experience.Primary);
        yield return Wait(.25f);
        Check(!app.ActivityOpen && stand.flowerRest.childCount == 0 &&
            Vector3.Distance(entry,actor.position) < .025f, "cancel during approach leaves no flower or movement");
        Tap(experience.Primary);
        yield return WaitFor(() => visitor.CeremonyHand.childCount == 1, 2, "flower attaches to hand");
        Check(Vector3.Distance(actor.position,stand.approach) < .045f &&
            Vector3.Angle(actor.forward,stand.anchor.forward) < 4, "visitor reaches and faces the flower mark");
        Tap(experience.Primary);
        yield return Wait(.5f);
        Check(!app.ActivityOpen && visitor.CeremonyHand.childCount == 0 && stand.flowerRest.childCount == 0,
            "cancel before placement leaves no flower");
        Tap(experience.Primary);
        yield return WaitFor(() => visitor.CeremonyHand.childCount == 1 &&
            visitor.CeremonyProgress >= .54f, 4, "visitor reaches toward the tray with the flower");
        if (offeringOnly) Frame("reach");
        yield return WaitFor(() => stand.flowerRest.childCount == 1, 2, "flower transfers to stand");
        if (offeringOnly)
        {
            var offset = stand.flowerRest.GetChild(0).position - stand.flowerRest.position;
            float distance = offset.magnitude;
            float angle = Vector3.Angle(stand.flowerRest.GetChild(0).forward,stand.flowerRest.forward);
            Check(distance < .125f && angle < 30, $"release near tray ({distance:F3} m, {angle:F1} degrees, offset {offset:F3})");
        }
        yield return Wait(.24f);
        Check(Vector3.Distance(stand.flowerRest.GetChild(0).position,stand.flowerRest.position) < .012f,
            "flower settles on tabletop");
        var statue = sceneRoot.transform.Find("SanctuaryStatue");
        bool Inside(Vector3 point)
        {
            var projected = app.view.WorldToViewportPoint(point);
            return projected.z > 0 && projected.x > .06f && projected.x < .94f &&
                projected.y > .18f && projected.y < .92f;
        }
        Check(Inside(statue.position + Vector3.up * 1.86f) &&
            Inside(stand.flowerRest.position) && Inside(actor.position + Vector3.up * 1.60f),
            "offering frames visitor, flower and statue together");
        Frame("offer");
        yield return WaitFor(() => !app.ActivityOpen, 3, "flower offering restores walking");
        Check(stand.flowerRest.childCount == 1 && visitor.CeremonyHand.childCount == 0,
            "offering leaves one physical flower on the tray");

        if (offeringOnly)
        {
            yield return Walk(stand.approach + new Vector3(.50f,0,-.55f));
            Check(stand.flowerRest.childCount == 1 && !app.ActivityOpen, "flower stays after walking away");
            app.view.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            yield break;
        }

        yield return Walk(new Vector3(0,3.641f,44.20f));
        yield return Wait(.35f);
        Tap(experience.Primary);
        yield return Wait(1.2f);
        var view = app.view.WorldToViewportPoint(statue.position + Vector3.up * 1.3f);
        Check(experience.Current == TempleExperience.Activity.Viewing && app.Follow.AvatarHidden &&
            view.x > .25f && view.x < .75f && view.y > .15f && view.y < .88f, "statue centred and unobstructed in observation");
        Frame("sanctuary");
        app.OverrideViewport(height,width,new Rect(20,15,height-40,width-40));
        yield return Wait(.3f);
        Check(experience.Current == TempleExperience.Activity.Viewing && app.Follow.AvatarHidden &&
            Mathf.Abs(app.Follow.ZoomGoal - 2.20f) < .01f && experience.Primary.gameObject.activeInHierarchy,
            "changing layout keeps observation active and its exit available");
        app.OverrideViewport(width,height,new Rect(20,15,width-40,height-40));
        yield return Wait(.3f);
        Tap(experience.Primary);
        yield return Walk(new Vector3(3.35f,3.641f,43.8f));
        yield return Walk(new Vector3(3.35f,3.641f,46.8f));
        yield return Walk(new Vector3(3.35f,3.641f,43.8f));
        yield return Walk(new Vector3(-3.35f,3.641f,43.8f));
        yield return Walk(new Vector3(-3.35f,3.641f,46.8f));
        yield return Walk(new Vector3(-3.35f,3.641f,43.8f));
        yield return Walk(new Vector3(0,3.641f,43.8f));
        yield return Walk(new Vector3(0,3.641f,44.20f));
        Check(!app.ActivityOpen, "both sanctuary side aisles remain accessible");
        journey.OpenNearby();
        Check(journey.PanelOpen && !app.ActivityOpen && journey.Nearest == JourneyPlaces.Index("sanctuary-practice"),
            "sanctuary card opens after observation");
        journey.Close();
        foreach (var (locale,label) in new[]{("en","Offer a flower"),("zh-Hans","献花")})
        {
            app.ChangeLocale(locale);
            yield return Walk(stand.approach);
            yield return Wait(.30f);
            Check(experience.Primary.GetComponentInChildren<Text>().text == label, "localized offering label " + locale);
        }
        Check(journey.State.visited.Length == 0, "activities add no progress flags");
        app.view.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
    }

    private static IEnumerator ReviewInformationActivity(UXApp app, MP1Journey journey, string profile)
    {
        app.TestMode = true;
        app.ReloadSettingsFrom(profile + ".settings");
        app.Prefs.hud = true;
        yield return null;
        var experience = app.GetComponent<TempleExperience>();
        var actor = app.actor.transform;
        var visitor = actor.GetComponentInChildren<VisitorLocomotion>();
        var originalState = JsonUtility.ToJson(journey.State);

        void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
            Debug.Log("Information activity: " + detail);
        }
        void Tap(Button button)
        {
            ExecuteEvents.Execute(button.gameObject,
                new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                ExecuteEvents.pointerClickHandler);
        }
        IEnumerator Await(Func<bool> ready, float seconds, string detail)
        {
            float deadline = Time.unscaledTime + seconds;
            while (!ready() && Time.unscaledTime < deadline) yield return null;
            Check(ready(), detail);
        }
        void Visit(string id, Vector3 offset)
        {
            var spot = experience.spots.Single(p => p.id == id);
            Place(app, spot.approach + offset);
            app.Follow.Yaw = spot.anchor.eulerAngles.y;
            app.Follow.Pitch = spot.pitch;
            actor.rotation = spot.anchor.rotation;
        }

        app.OverrideViewport(540, 960, new Rect(18, 14, 504, 932));
        app.ChangeLocale("vi");
        Visit("lotus-view", Vector3.right * 2);
        yield return Await(() => journey.Buttons.ContainsKey("info"), 2, "pond information visible outside activity range");
        Tap(journey.Buttons["info"]);
        Check(journey.PanelOpen && !journey.Buttons.ContainsKey("local-activity"), "distant pond card stays informational");
        journey.Close();
        Visit("lotus-view", Vector3.zero);
        yield return null;
        journey.OpenMapPoint(JourneyPlaces.Index("lotus"));
        Check(journey.PanelOpen && !journey.Buttons.ContainsKey("local-activity"), "map card never starts a local activity");
        journey.Close();
        yield return Await(() => journey.Buttons.ContainsKey("info") &&
            Mathf.Abs(Mathf.DeltaAngle(app.Follow.ViewYaw, app.Follow.Yaw)) < 3, 3,
            "nearby pond card available with the camera looking toward the pond");
        Tap(journey.Buttons["info"]);
        yield return Await(() => !experience.Primary.gameObject.activeSelf, 2, "card hides the duplicate world action");
        var action = journey.Buttons["local-activity"];
        Check(action.GetComponentInChildren<Text>().text == "Ngắm hồ sen", "pond card offers its Vietnamese activity");
        Picture(app.view, "temple-information-pond-portrait", 540, 960);
        var foot = actor.position;
        Tap(action);
        Check(!journey.PanelOpen && !app.ExplorationOpen && app.ActivityOpen &&
            experience.ActiveSpotId == "lotus-view", "pond card hands control to the viewing activity");
        yield return Await(() => app.Follow.AvatarHidden &&
            Mathf.Abs(app.Follow.ActualDistance - .65f) < .06f, 3, "pond activity settles at its authored view");
        Picture(app.view, "temple-information-pond-view", 540, 960);
        Tap(experience.Primary);
        Check(!app.ActivityOpen && actor.position == foot, "leaving pond view returns control in place");

        foreach (var (width, height, locale, title) in new[]
        {
            (960, 540, "en", "Join palms"),
            (640, 360, "zh-Hans", "合掌")
        })
        {
            app.OverrideViewport(width, height, new Rect(18, 14, width - 36, height - 28));
            app.ChangeLocale(locale);
            Visit("sanctuary-salute", Vector3.zero);
            yield return Await(() => journey.Nearest == JourneyPlaces.Index("sanctuary-practice") &&
                journey.Buttons.ContainsKey("info"), 2, "sanctuary information visible in " + locale);
            Tap(journey.Buttons["info"]);
            yield return Await(() => !experience.Primary.gameObject.activeSelf &&
                !experience.Secondary.gameObject.activeSelf, 2, "card hides both standing-area prompts");
            action = journey.Buttons["local-activity"];
            var actionRect = (RectTransform)action.transform;
            var viewport = action.transform.parent.Find("Information body viewport").GetComponent<RectTransform>();
            Check(action.GetComponentInChildren<Text>().text == title &&
                viewport.anchoredPosition.y >= actionRect.anchoredPosition.y + actionRect.rect.height &&
                viewport.rect.height > 24, "localized action leaves room to read in " + locale);
            Check(!viewport.GetComponent<ScrollRect>(), "sanctuary description fits without scrolling in " + locale);
            Picture(app.view, "temple-information-sanctuary-" + locale, width, height);
            Tap(action);
            yield return Await(() => experience.Current == TempleExperience.Activity.Salute &&
                visitor.CeremonyProgress > .46f, 3, "visitor joins palms from the card in " + locale);
            Tap(experience.Primary);
            yield return Await(() => !app.ActivityOpen && !app.ExplorationOpen, 3, "lowering hands restores control");
        }
        foreach (var (id, activity) in new[]
        {
            ("sanctuary-view", TempleExperience.Activity.Viewing),
            ("sanctuary-flower", TempleExperience.Activity.Flower)
        })
        {
            Visit(id, Vector3.zero);
            yield return null;
            Tap(journey.Buttons["info"]);
            Check(journey.Buttons.TryGetValue("local-activity", out action) &&
                action.GetComponentInChildren<Text>().text == experience.spots.Single(p => p.id == id).label[2],
                "card resolves the local action at " + id);
            Tap(action);
            Check(experience.Current == activity && experience.ActiveSpotId == id, "card opens " + id);
            Tap(experience.Primary);
            Check(!app.ActivityOpen && visitor.CeremonyHand.childCount == 0, "cancel restores walking before the gesture");
        }
        Check(JsonUtility.ToJson(journey.State) == originalState, "activity handoff does not change visit state");
    }

    private static IEnumerator ReviewLotusWind(UXApp app, string profile)
    {
        app.TestMode = true;
        app.ReloadSettingsFrom(profile + ".settings");
        app.Prefs.hud = true;
        var experience = app.GetComponent<TempleExperience>();
        var pond = UnityEngine.Object.FindAnyObjectByType<PondResidency>();
        var spot = experience.spots.Single(item => item.id == "lotus-view");
        Place(app, spot.approach);
        app.OverrideViewport(960,540,new Rect(16,14,928,512));
        app.Follow.Yaw = spot.anchor.eulerAngles.y;
        app.Follow.Pitch = spot.pitch;
        yield return null;
        if (!experience.Primary.gameObject.activeInHierarchy) throw new Exception("Missing pond activity");
        experience.Primary.onClick.Invoke();
        float deadline = Time.unscaledTime + 20;
        while (Time.unscaledTime < deadline && (!pond.Bound || !app.Follow.AvatarHidden ||
            Mathf.Abs(app.Follow.ActualDistance - .65f) > .025f)) yield return null;
        if (experience.ActiveSpotId != "lotus-view" || !pond.Bound || !app.Follow.AvatarHidden ||
            Shader.GetGlobalFloat("_VT_LotusWind") != 1 || pond.loads != 1)
            throw new Exception("MP1Visit should load the close lotus scene and enable motion");

        var material = pond.distant[0].sharedMaterial;
        var reflection = pond.reflected[0].sharedMaterial.shader;
        foreach (var shader in new[] { material.shader, reflection })
        {
            var subshader = ShaderUtil.GetShaderData(shader).GetSubshader(0);
            int expectedPasses = shader == reflection ? 1 : 3;
            if (subshader.PassCount != expectedPasses) throw new Exception("Incomplete lotus shader: " + shader.name);
            foreach (var platform in new[] { UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x,
                UnityEditor.Rendering.ShaderCompilerPlatform.Vulkan })
            for (int i = 0; i < expectedPasses; i++)
            {
                var result = subshader.GetPass(i).CompileVariant(UnityEditor.Rendering.ShaderType.Vertex,
                    Array.Empty<string>(), platform, BuildTarget.Android);
                if (!result.Success || result.ShaderData == null || result.ShaderData.Length == 0)
                    throw new Exception($"{shader.name} pass {i} on {platform}: " +
                        string.Join("; ", result.Messages.Select(message => message.message)));
                Debug.Log($"Lotus wind: {shader.name}, pass {i}, {platform} compiled.");
            }
        }

        Shader.SetGlobalFloat("_VT_PondReviewClock", 1);
        Shader.SetGlobalFloat("_VT_PondReviewSeconds", 3.25f);
        Shader.SetGlobalFloat("_VT_GardenReview", 1);
        Shader.SetGlobalFloat("_VT_LotusReviewClock", 1);
        try
        {
            Shader.SetGlobalFloat("_VT_LotusWind", 0);
            Picture(app.view, "lotus-motion-still", 960, 540);
            Shader.SetGlobalFloat("_VT_LotusWind", 1);
            Shader.SetGlobalFloat("_VT_LotusReviewSeconds", .8f);
            Picture(app.view, "lotus-motion-a", 960, 540);
            Shader.SetGlobalFloat("_VT_LotusReviewSeconds", 3.1f);
            Picture(app.view, "lotus-motion-b", 960, 540);
            app.OverrideViewport(540,960,new Rect(16,14,508,932));
            yield return null;
            Picture(app.view, "lotus-motion-portrait", 540, 960);
            var shaderErrors = new[] { material.shader, reflection }
                .Where(ShaderUtil.ShaderHasError).SelectMany(ShaderUtil.GetShaderMessages)
                .Select(message => message.message).ToArray();
            if (shaderErrors.Length > 0) throw new Exception(string.Join("\n", shaderErrors));
        }
        finally
        {
            Shader.SetGlobalFloat("_VT_PondReviewClock", 0);
            Shader.SetGlobalFloat("_VT_GardenReview", 0);
            Shader.SetGlobalFloat("_VT_LotusReviewClock", 0);
            Shader.SetGlobalFloat("_VT_LotusWind", 1);
        }
        if (!app.TryBack() || app.ActivityOpen || Vector3.Distance(spot.approach, app.actor.transform.position) > .025f)
            throw new Exception("Pond activity did not return control in place");
        Debug.Log("Lotus wind: pond activity, streamed close geometry, shader passes, and return to walking verified.");
    }

    private static IEnumerator ReviewObservation(UXApp app, string profile)
    {
        app.TestMode = true;
        app.ReloadSettingsFrom(profile + ".settings");
        app.Prefs.hud = true;
        var experience = app.GetComponent<TempleExperience>();
        yield return null;
        var surface = GameObject.Find("Temple activity controls").transform.Find("Observation drag surface");
        void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
            Debug.Log("Temple observation: " + detail);
        }
        void Tap(Button button) => ExecuteEvents.Execute(button.gameObject,
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
            ExecuteEvents.pointerClickHandler);
        PointerEventData Finger(int id, Vector2 delta = default) => new(EventSystem.current)
            { pointerId = id, button = PointerEventData.InputButton.Left, delta = delta };
        IEnumerator Wait(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until) yield return null;
        }
        foreach (var (id, tag, width, height) in new[]
        {
            ("lotus-view", "pond", 540, 960),
            ("west-rest", "rest", 960, 540),
            ("sanctuary-view", "hall", 960, 540)
        })
        {
            string sanctuaryArt = Environment.GetEnvironmentVariable("VT_MP1_SANCTUARY_ART_REVIEW");
            if (!string.IsNullOrEmpty(sanctuaryArt) && tag != "hall") continue;
            app.OverrideViewport(width,height,new Rect(16,14,width-32,height-28));
            var spot = experience.spots.Single(item => item.id == id);
            Place(app, spot.approach);
            app.Follow.Yaw = spot.anchor.eulerAngles.y + 16;
            app.Follow.Pitch = 14;
            yield return Wait(.3f);
            float yaw = app.Follow.Yaw, pitch = app.Follow.Pitch;
            var foot = app.actor.transform.position;
            Tap(experience.Primary);
            Check(experience.ActiveSpotId == id, "opens " + id);
            if (spot.seat)
            {
                float seatDeadline = Time.unscaledTime + 2.4f;
                while (experience.Current == TempleExperience.Activity.ApproachingSeat &&
                    Time.unscaledTime < seatDeadline) yield return null;
                Check(experience.Current == TempleExperience.Activity.Seated, "seat reached before quiet view");
                Check(!surface.gameObject.activeInHierarchy, "seated portrait remains fixed");
                Tap(experience.Secondary);
            }
            if (!string.IsNullOrEmpty(sanctuaryArt))
            {
                yield return Wait(.95f);
                var root = GameObject.Find(FinalSanctuaryRoot).transform;
                var group = root.Find("SanctuaryStatue").GetComponent<LODGroup>();
                var lods = group.GetLODs();
                Check(lods.Length == 3 && lods.All(lod => lod.renderers.Length == 1 &&
                    lod.renderers[0] && lod.renderers[0].GetComponent<MeshFilter>().sharedMesh),
                    "all three statue meshes bound");
                Picture(app.view, "sanctuary-art-" + sanctuaryArt + "-landscape", width, height);
                app.OverrideViewport(540,960,new Rect(16,14,508,932));
                yield return Wait(.55f);
                Picture(app.view, "sanctuary-art-" + sanctuaryArt + "-portrait", 540, 960);
                ExecuteEvents.Execute(surface.gameObject, Finger(1), ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(surface.gameObject, Finger(1, new Vector2(52,0)), ExecuteEvents.dragHandler);
                yield return Wait(.35f);
                Picture(app.view, "sanctuary-art-" + sanctuaryArt + "-oblique", 540, 960);
                Check(app.TryBack() && !app.ActivityOpen && Vector3.Distance(app.actor.transform.position, foot) < .025f,
                    "sanctuary view returns to walking in place");
                yield break;
            }
            Check(surface.gameObject.activeInHierarchy, "drag available in " + tag);
            var hint = surface.Find("Observation hint").GetComponent<Text>();
            Check(hint.gameObject.activeInHierarchy && hint.text.Length > 0, "gesture hint appears in " + tag);
            float basis = app.Follow.Yaw, tilt = app.Follow.Pitch;
            ExecuteEvents.Execute(surface.gameObject, Finger(1), ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(surface.gameObject, Finger(2), ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(surface.gameObject, Finger(2, new Vector2(900,900)), ExecuteEvents.dragHandler);
            Check(app.Follow.Yaw == basis && app.Follow.Pitch == tilt, "second finger does not move the camera");
            ExecuteEvents.Execute(surface.gameObject, Finger(1, new Vector2(1600,1400)), ExecuteEvents.dragHandler);
            Check(!hint.gameObject.activeInHierarchy, "gesture hint hides after dragging");
            Check(Mathf.Abs(Mathf.DeltaAngle(basis, app.Follow.Yaw) - (tag == "hall" ? 15 : 24)) < .01f &&
                Mathf.Abs(app.Follow.Pitch - tilt + 10) < .01f, "drag clamps in " + tag);
            float deadline = Time.unscaledTime + 3;
            while (Time.unscaledTime < deadline &&
                (Mathf.Abs(Mathf.DeltaAngle(app.Follow.ViewYaw, app.Follow.Yaw)) >= 2 || !app.Follow.AvatarHidden))
                yield return null;
            Check(Mathf.Abs(Mathf.DeltaAngle(app.Follow.ViewYaw, app.Follow.Yaw)) < 2 &&
                app.Follow.AvatarHidden && Vector3.Distance(app.actor.transform.position, foot) < .025f,
                $"camera moves while the visitor stays put in {tag} ({app.Follow.ViewYaw:F1}/{app.Follow.Yaw:F1}, hidden {app.Follow.AvatarHidden}, displacement {Vector3.Distance(app.actor.transform.position, foot):F3} m)");
            float closeDeadline = Time.unscaledTime + 4;
            while (app.Follow.ActualDistance > app.Follow.ZoomGoal + .03f && Time.unscaledTime < closeDeadline)
                yield return null;
            Check(app.Follow.ActualDistance <= app.Follow.ZoomGoal + .03f,
                $"camera finishes entering the close view in {tag} ({app.Follow.ActualDistance:F2}/{app.Follow.ZoomGoal:F2} m)");
            Picture(app.view,"observation-pullback-" + tag,width,height);
            if (tag == "hall")
            {
                app.OverrideViewport(540,960,new Rect(16,14,508,932));
                yield return Wait(.4f);
                Check(Mathf.Abs(Mathf.DeltaAngle(basis, app.Follow.Yaw) - 9) < .01f,
                    "portrait narrows the sanctuary view while active");
                float rotated = app.Follow.Yaw;
                ExecuteEvents.Execute(surface.gameObject, Finger(1,new Vector2(-1600,0)), ExecuteEvents.dragHandler);
                Check(app.Follow.Yaw == rotated, "rotation ends the old drag");
                var statue = GameObject.Find("SanctuaryStatue").transform;
                var projected = app.view.WorldToViewportPoint(statue.position + Vector3.up * 1.3f);
                Check(projected.z > 0 && projected.x > .12f && projected.x < .88f &&
                    projected.y > .12f && projected.y < .92f, "statue remains in frame at portrait limit");
                Picture(app.view,"observation-pullback-hall-portrait",540,960);
            }
            bool heldDuringPullback = app.Follow.AvatarHidden && app.Follow.ActualDistance < 2.5f;
            if (spot.seat)
            {
                Check(app.TryBack(), "Back leaves quiet mode");
                Check(!surface.gameObject.activeInHierarchy && experience.Current == TempleExperience.Activity.Seated,
                    "showing visitor restores the seated camera");
            }
            bool handled = spot.seat || app.TryBack();
            float revealDeadline = Time.unscaledTime + 4;
            do
            {
                yield return null;
                if (app.Follow.ActualDistance < 2.5f)
                {
                    if (!app.Follow.AvatarHidden)
                        throw new InvalidOperationException($"{tag}: visitor appeared during the camera pullback at {app.Follow.ActualDistance:F2} m");
                    heldDuringPullback = true;
                }
            } while (app.Follow.AvatarHidden && Time.unscaledTime < revealDeadline);
            Check(heldDuringPullback && !app.Follow.AvatarHidden,
                $"{tag}: visitor returns after the camera pulls back ({app.Follow.ActualDistance:F2} m)");
            if (spot.seat)
            {
                var animator = app.actor.GetComponentInChildren<Animator>();
                var hip = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                Check(hip.y > spot.anchor.position.y && hip.y < spot.anchor.position.y + .19f,
                    $"returning from quiet reveals a seated pose ({hip.y - spot.anchor.position.y:F2} m above seat)");
                Picture(app.view, "observation-pullback-seat-reveal", width, height);
            }
            if (spot.seat) handled = app.TryBack();
            if (spot.seat) yield return Wait(.95f);
            Check(handled && !app.ActivityOpen && !surface.gameObject.activeInHierarchy &&
                Mathf.Abs(Mathf.DeltaAngle(yaw,app.Follow.Yaw)) < .01f && app.Follow.Pitch == pitch,
                "exit restores the previous walking camera");
        }

        var pond = experience.spots.Single(item => item.id == "lotus-view");
        Place(app, pond.approach);
        app.Follow.Pitch = 10;
        app.Follow.Pinch(10000, 540);
        float zoomDeadline = Time.unscaledTime + 4;
        while (!app.Follow.AvatarHidden && Time.unscaledTime < zoomDeadline) yield return null;
        Check(app.Follow.AvatarHidden, "near walking zoom hides the visitor before the activity");
        Tap(experience.Primary);
        yield return Wait(.7f);
        Check(app.TryBack(), "leave the pond with near walking zoom selected");
        yield return Wait(.7f);
        Check(app.Follow.AvatarHidden && app.Follow.ZoomGoal < .05f,
            "leaving the activity retains the player's near zoom");
        app.Follow.Pinch(-10000, 540);
        zoomDeadline = Time.unscaledTime + 4;
        while (app.Follow.AvatarHidden && Time.unscaledTime < zoomDeadline) yield return null;
        Check(!app.Follow.AvatarHidden, "zooming out after the activity reveals the visitor");
    }

    private static IEnumerator VerifyAudioContinuity(UXApp app, MP1Journey journey)
    {
        app.TestMode = true;
        journey.SendMessage("OnApplicationFocus", true);
        var wind = journey.transform.Find("Garden breeze").GetComponent<AudioSource>();
        var bell = journey.transform.Find("Bell response").GetComponent<AudioSource>();
        var original = app.bell.GetComponentInChildren<GalleryBellTongue>().strike;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException(label);
            Debug.Log("Audio continuity: " + label);
        }
        float limit = Time.unscaledTime + 1.2f;
        while (wind.volume < .068f && Time.unscaledTime < limit) yield return null;
        Check(wind.isPlaying && wind.volume >= .068f, "courtyard wind is active");
        journey.OpenNearby();
        Check(journey.PanelOpen, "arrival information is open");
        limit = Time.unscaledTime + .6f;
        while (Time.unscaledTime < limit) yield return null;
        Check(wind.volume >= .068f, "wind continues while reading");
        journey.Close();

        Place(app, app.bell.position + new Vector3(-1.5f, .15f, 0));
        yield return null;
        int before = app.InteractionCount;
        app.Interact();
        yield return null;
        Check(app.InteractionCount == before + 1 && bell.isPlaying && !original.isPlaying,
            "one accepted strike plays a single voice");
        Check(Vector3.Distance(bell.transform.position, original.transform.position) < .001f &&
            Vector3.Distance(bell.transform.position, app.bell.position) > 1,
            "sound originates at the authored bell voice");
        journey.OpenMapPoint(JourneyPlaces.Index("hall"));
        yield return null;
        Check(journey.PanelOpen && bell.isPlaying, "bell tail continues while reading");
        journey.Close();
        app.Interact();
        Check(app.InteractionCount == before + 1, "reading does not reset strike cooldown");
        journey.SendMessage("OnApplicationPause", true);
        Check(!bell.isPlaying && wind.volume == 0, "background silences bell and wind");
        journey.SendMessage("OnApplicationPause", false);
        yield return null;
        Check(!bell.isPlaying, "resume does not replay the strike");
    }

    private static IEnumerator VerifyHallAudio(UXApp app, MP1Journey journey)
    {
        app.TestMode = true;
        journey.SendMessage("OnApplicationFocus", true);
        if (!journey.State.sound) journey.ToggleSound();
        var wind = journey.transform.Find("Garden breeze").GetComponent<AudioSource>();
        var bird = journey.transform.Find("Garden birds").GetComponent<AudioSource>();
        var bell = journey.transform.Find("Bell response").GetComponent<AudioSource>();

        void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
            Debug.Log("Hall audio: " + detail);
        }
        IEnumerator Sample(Vector3 foot, float expectedWind, float expectedBird, string label)
        {
            Place(app, foot);
            float until = Time.unscaledTime + .85f;
            while (Time.unscaledTime < until) yield return null;
            Check(Mathf.Abs(wind.volume - expectedWind) < .003f &&
                Mathf.Abs(bird.volume - expectedBird) < .003f,
                FormattableString.Invariant($"{label}: wind={wind.volume:F4} bird={bird.volume:F4}"));
        }
        var sample = Sample(new Vector3(0,3.665f,24), .07f, .12f, "porch");
        while (sample.MoveNext()) yield return null;
        sample = Sample(new Vector3(0,3.641f,27), .0425f, .06f, "hall threshold");
        while (sample.MoveNext()) yield return null;
        bird.PlayOneShot(journey.bird);
        Check(bird.isPlaying, "a courtyard call was active before entering");
        sample = Sample(new Vector3(0,3.641f,33.5f), .015f, 0, "inside hall");
        while (sample.MoveNext()) yield return null;
        Check(!bird.isPlaying && wind.isPlaying, "bird tail ends and quiet wind remains indoors");
        sample = Sample(new Vector3(0,3.665f,24), .07f, .12f, "porch on exit");
        while (sample.MoveNext()) yield return null;
        journey.ToggleSound();
        Check(wind.volume == 0 && !bird.isPlaying && !bell.isPlaying, "mute silences the existing three voices");
    }
}
