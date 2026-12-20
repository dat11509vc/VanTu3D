using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VanTu.MP1;
using VanTu.UX00R02B;

public static partial class MP1InteriorCompletion
{
    public static void InstallTempleExperience()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var app = UnityEngine.Object.FindAnyObjectByType<UXApp>();
        var experience = app.GetComponent<TempleExperience>();
        var root = GameObject.Find("MP4 | temple activity points").transform;
        for (int i = root.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(root.GetChild(i).gameObject);

        Transform Point(string id, Vector3 position, Vector3 forward)
        {
            var point = new GameObject(id).transform;
            point.SetParent(root);
            point.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
            return point;
        }

        var boxes = UnityEngine.Object.FindObjectsByType<BoxCollider>();
        TempleExperience.Spot Seat(string id, BoxCollider contact, BoxCollider back, float floor)
        {
            var bounds = contact.bounds;
            Vector3 forward = bounds.center - back.bounds.center;
            forward.y = 0;
            forward.Normalize();
            Vector3 position = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            position += forward * .095f;
            Vector3 approach = position + forward * .60f;
            approach.y = floor;
            return new TempleExperience.Spot
            {
                id = id, anchor = Point(id, position, forward), seat = contact,
                approach = approach, radius = .8f, height = .24f, pitch = 0
            };
        }

        TempleExperience.Spot View(string id, Vector3 foot, Vector3 forward, float pitch, string[] label, bool face = false)
        {
            return new TempleExperience.Spot
            {
                id = id, anchor = Point(id, foot, forward), approach = foot, radius = face ? 1.35f : 1.45f,
                height = .27f, pitch = pitch, label = label, faceView = face
            };
        }

        var west = boxes.Where(c => c.name == "West resting seat").OrderByDescending(c => c.bounds.center.x).ToArray();
        if (west.Length != 2) throw new Exception("Expected two seats at the west pavilion");
        TempleExperience.Spot West(int i) => Seat(i == 0 ? "west-rest" : "west-rest-outer", west[i],
            boxes.Single(c => c.name == "West crest and back" && Mathf.Abs(c.bounds.center.x - west[i].bounds.center.x) < .1f), .485f);
        var east = Seat("east-rest", boxes.Single(c => c.name == "REST seating contact"),
            boxes.Single(c => c.name == "REST timber back"), .485f);
        var water = GameObject.Find("Pond__Water").GetComponent<Renderer>().bounds;
        var pond = new Vector3(-40,.025f,-68);
        var acrossWater = water.center - pond;
        acrossWater.y = 0;
        experience.spots = new[]
        {
            West(0), West(1), east,
            View("lotus-view", pond, acrossWater, 12, new[]{"Ngắm hồ sen","View the lotus pond","观赏莲池"}),
            View("main-hall-court", new Vector3(0,.025f,-6), Vector3.forward, -18,
                new[]{"Ngắm chính điện","View the main hall","观赏大雄宝殿"}),
            View("sanctuary-view", new Vector3(0,3.641f,44), Vector3.forward, -4,
                new[]{"Quan sát nội điện","View the hall","观赏殿内"}, true)
        };
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save temple activities");
    }

    public static void ReviewTempleExperience() => Review("experience");
    public static void ReviewTempleExpansion() => Review("expansion");
    public static void ReviewTempleDeparture() => Review("departure");
    public static void ReviewTempleTouchResidency() => Review("touch-residency");
    public static void ReviewTempleMapReader() => Review("map-reader");

    private static IEnumerator ReviewMapReader(UXApp app, MP1Journey journey, string profile)
    {
        app.ReloadSettingsFrom(profile + ".settings");
        app.TestMode = true;
        app.Prefs.hud = true;
        yield return null;
        var camera = app.view;
        var reader = app.GetComponent<MP1MapReader>();
        string initialState = JsonUtility.ToJson(journey.State);
        var porch = new Vector3(-53.8f, .48f, 26.4f - 148);
        var eye = new Vector3(-52.5f, 2.45f, 26.4f - 148);
        var board = new Vector3(-55.45f, 2.12f, 26.4f - 148);
        void Aim(bool toward)
        {
            camera.transform.position = eye;
            camera.transform.LookAt(toward ? board : eye + Vector3.right);
        }
        void Check(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
            Debug.Log("Temple map reader: " + message);
        }
        Place(app, porch);
        foreach (var (width, height, locale, tag) in new[]
        {
            (540, 960, "vi", "portrait"),
            (960, 540, "en", "landscape"),
            (640, 360, "zh-Hans", "compact")
        })
        {
            app.OverrideViewport(width, height, new Rect(18, 14, width - 36, height - 28));
            app.ChangeLocale(locale);
            Aim(true);
            journey.RefreshNearest();
            journey.Rebuild();
            Check(reader.CanRead && journey.Buttons.ContainsKey("read-map"), "map prompt appears in " + tag);
            journey.Buttons["read-map"].onClick.Invoke();
            Check(journey.PanelOpen && app.ExplorationOpen &&
                journey.Buttons.Keys.Count(key => key.StartsWith("map-")) == 6, "six destinations in " + tag);
            var readingEye = camera.transform.position;
            var readingRotation = camera.transform.rotation;
            for (int frame = 0; frame < 8; frame++) yield return null;
            Check(Vector3.Distance(camera.transform.position, readingEye) < .001f &&
                Quaternion.Angle(camera.transform.rotation, readingRotation) < .01f,
                "camera stays on the board while reading in " + tag);
            Picture(camera, "map-reader-" + tag, width, height);
            var origin = app.actor.transform.position;
            journey.Buttons["map-hall"].onClick.Invoke();
            Check(journey.Buttons["map-back"].transform.parent.GetComponentsInChildren<Text>()
                .Any(t => t.text == journey.Title(JourneyPlaces.Index("hall"))), "opens hall card in " + locale);
            Check(app.TryBack() && journey.Buttons.ContainsKey("map-lotus") && app.ExplorationOpen,
                "Back returns to the map list without closing the overlay");
            Check(app.TryBack(), "Back closes the map list");
            Check(!app.ExplorationOpen && app.actor.transform.position == origin, "closing restores control in place");
            if (tag == "portrait")
            {
                Aim(true);
                var marker = camera.WorldToScreenPoint(MP1MapReader.Point(JourneyPlaces.Index("hall")));
                Check(reader.TryTap(marker) && journey.PanelOpen && !journey.Buttons.ContainsKey("map-back"),
                    "direct tap on physical marker still opens the location");
                Check(app.TryBack() && !journey.PanelOpen, "Back closes a direct marker card");
            }
        }
        Aim(false);
        journey.Rebuild();
        Check(!reader.CanRead && !journey.Buttons.ContainsKey("read-map"), "looking away hides the prompt");
        Aim(true);
        var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blocker.transform.position = Vector3.Lerp(eye, MP1MapReader.Surface(new Vector2(.88f, .65f)), .5f);
        blocker.transform.localScale = Vector3.one * .35f;
        Physics.SyncTransforms();
        Check(!reader.CanRead, "obstacle hides the map prompt");
        UnityEngine.Object.DestroyImmediate(blocker);
        Physics.SyncTransforms();
        Place(app, porch + Vector3.right * 3);
        Aim(true);
        journey.Rebuild();
        Check(!reader.CanRead && !journey.Buttons.ContainsKey("read-map"), "distant visitors have no map prompt");
        Check(JsonUtility.ToJson(journey.State) == initialState, "reading does not change visit data");
    }

    private static IEnumerator ReviewTouchResidency(UXApp app, MP1Journey journey, string profile)
    {
        app.ReloadSettingsFrom(profile + ".settings");
        app.TestMode = true;
        app.Prefs.hud = true;
        app.OverrideViewport(540, 960, new Rect(0, 0, 540, 960));
        yield return null;
        var router = app.Router;
        var active = new HashSet<int>();
        var move = app.MoveRegion.center;

        void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
            Debug.Log("Temple touch: " + detail);
        }

        router.Begin(71, move);
        router.Drag(71, move + Vector2.up * router.Radius);
        active.Add(71);
        router.CancelMissing(active);
        Check(router.Role(71) == PointerRole.Move && router.Value.y > .9f,
            "present contact keeps moving");
        active.Clear();
        router.CancelMissing(active);
        Check(!router.HasPointer(71) && router.Value == Vector2.zero && app.Motor.Velocity == Vector3.zero,
            "lost movement contact cancels and stops");

        var center = new Vector2(app.Usable.center.x, app.Usable.center.y + 35);
        router.Begin(71, center - Vector2.right * 32);
        router.Begin(72, center + Vector2.right * 32);
        router.Drag(71, center - Vector2.right * 64);
        router.Drag(72, center + Vector2.right * 64);
        router.Flush();
        Check(router.Pinching, "two contacts enter pinch");
        active.Add(72);
        router.CancelMissing(active);
        Check(!router.Pinching && router.Role(72) == PointerRole.Ignored,
            "lost pinch partner quarantines remaining contact");
        active.Clear();
        router.CancelMissing(active);
        Check(!router.HasPointer(72), "remaining contact clears when it disappears");

        router.Begin(71, move);
        router.Drag(71, move + Vector2.up * router.Radius);
        journey.OpenNearby();
        Check(journey.PanelOpen && router.Value == Vector2.zero, "information card cancels held input");
        journey.Close();
        active.Add(71);
        router.CancelMissing(active);
        router.Begin(71, move);
        Check(!router.HasPointer(71), "contact stays blocked until lift");
        active.Clear();
        router.CancelMissing(active);
        router.Begin(71, move);
        Check(router.Role(71) == PointerRole.Move, "reused contact ID works after lift");
        router.End(71, move, true);

        for (int i = 0; i < 32; i++) app.PumpInput();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 512; i++) app.PumpInput();
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(bytes == 0, $"idle input pump allocated {bytes} bytes over 512 calls");

        router.Begin(71, move);
        active.Add(71);
        before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 512; i++) router.CancelMissing(active);
        bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(bytes == 0, $"held input scan allocated {bytes} bytes over 512 calls");
        router.End(71, move, true);

        var position = app.actor.transform.position;
        var practice = JourneyPlaces.Index("sanctuary-practice");
        var guide = JourneyPlaces.All[practice];
        Place(app, guide.position);
        foreach (var (locale, instruction) in new[]
        {
            ("vi", "khay bên trái"),
            ("en", "tray on your left"),
            ("zh-Hans", "左手边的托盘")
        })
        {
            app.ChangeLocale(locale);
            yield return null;
            journey.OpenNearby();
            Check(journey.PanelOpen && journey.Buttons["close"].transform.parent
                .GetComponentsInChildren<Text>().Any(text => text.text.Contains(instruction)),
                $"sanctuary card directs to the offering tray in {locale}");
            journey.Close();
        }
        Place(app, position);
    }

    private static IEnumerator ReviewDeparture(UXApp app, MP1Journey journey, string profile)
    {
        app.ReloadSettingsFrom(profile + ".settings");
        app.TestMode = true;
        app.Prefs.hud = true;
        app.Prefs.movementSpeed = 6.4f;
        app.OverrideViewport(540, 960, new Rect(20, 30, 500, 900));
        var experience = app.GetComponent<TempleExperience>();
        var actor = app.actor.transform;
        string savedProfile = File.ReadAllText(profile);
        string savedJourney = JsonUtility.ToJson(journey.State);

        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException(label);
            Debug.Log("Temple departure: " + label);
        }

        IEnumerator Walk(float site)
        {
            float end = Time.unscaledTime + 16;
            Vector3 target = new(0, 0, site - 148);
            while (Time.unscaledTime < end)
            {
                var delta = Vector3.ProjectOnPlane(target - actor.position, Vector3.up);
                if (delta.magnitude < .25f) break;
                var local = Quaternion.Euler(0, -app.Follow.ViewYaw, 0) * delta;
                app.Router.Value = Vector2.ClampMagnitude(new Vector2(local.x, local.z), 1);
                yield return null;
            }
            app.Router.Value = Vector2.zero;
            app.Motor.HardStop();
            Check(Mathf.Abs(actor.position.z + 148 - site) < .25f, $"walked to site {site}");
        }

        yield return null;
        Check(!experience.Primary.gameObject.activeInHierarchy, "departure stays hidden on arrival");
        Check(!journey.PanelOpen && journey.Buttons.ContainsKey("info"), "arrival guide stays optional");
        journey.ToggleGuide();
        Check(!journey.Buttons.ContainsKey("info"), "guide respects the nearby information preference");
        journey.ToggleGuide();
        journey.Buttons["info"].onClick.Invoke();
        var panelText = journey.Buttons["close"].transform.parent.GetComponentsInChildren<Text>();
        Check(journey.PanelOpen && app.ExplorationOpen &&
            panelText.Any(t => t.text.Contains("Kéo ở phần dưới")), "portrait guide explains the active touch layout");
        float initialSettle = Time.unscaledTime + .25f;
        while (Time.unscaledTime < initialSettle) yield return null;
        Picture(app.view, "arrival-guide-portrait", 540, 960);
        app.OverrideViewport(960, 540, new Rect(28, 18, 904, 510));
        app.Prefs.layout = ControlLayout.Right;
        app.ChangeLocale("en");
        yield return null;
        panelText = journey.Buttons["close"].transform.parent.GetComponentsInChildren<Text>();
        Check(panelText.Any(t => t.text.Contains("Drag on the right to walk")),
            "landscape guide follows the chosen control side");
        app.ChangeLocale("zh-Hans");
        yield return null;
        panelText = journey.Buttons["close"].transform.parent.GetComponentsInChildren<Text>();
        Check(panelText.Any(t => t.text.Contains("双指捏合或张开")), "guide is localized in Simplified Chinese");
        Picture(app.view, "arrival-guide-landscape", 960, 540);
        journey.Buttons["close"].onClick.Invoke();
        Check(!app.ExplorationOpen && !journey.PanelOpen, "closing the guide restores walking");
        app.ChangeLocale("vi");
        app.OverrideViewport(540, 960, new Rect(20, 30, 500, 900));
        foreach (float site in new[] { 26f, 4f })
        {
            var walk = Walk(site);
            while (walk.MoveNext()) yield return null;
            yield return null;
        }
        Check(experience.Primary.gameObject.activeInHierarchy &&
            experience.Primary.GetComponentInChildren<Text>().text == "Rời chùa", "return to gate offers departure");
        float yaw = app.Follow.Yaw, pitch = app.Follow.Pitch, zoom = app.Follow.ZoomGoal;
        experience.Primary.onClick.Invoke();
        Check(experience.Current == TempleExperience.Activity.Departure && app.ActivityOpen &&
            experience.Secondary.gameObject.activeInHierarchy, "departure requires confirmation");
        float settle = Time.unscaledTime + 1.2f;
        while (Time.unscaledTime < settle) yield return null;
        Picture(app.view, "departure-portrait", 540, 960);
        experience.Secondary.onClick.Invoke();
        Check(!app.ActivityOpen && Mathf.Abs(app.Follow.Yaw - yaw) < .01f &&
            Mathf.Abs(app.Follow.Pitch - pitch) < .01f && Mathf.Abs(app.Follow.ZoomGoal - zoom) < .01f,
            "keep exploring restores camera and walking");
        var step = Walk(5.2f);
        while (step.MoveNext()) yield return null;
        experience.Primary.onClick.Invoke();
        app.OverrideViewport(960, 540, new Rect(28, 18, 904, 510));
        settle = Time.unscaledTime + .45f;
        while (Time.unscaledTime < settle) yield return null;
        Check(experience.Current == TempleExperience.Activity.Departure &&
            experience.Primary.gameObject.activeInHierarchy && experience.Secondary.gameObject.activeInHierarchy,
            "confirmation remains available after rotation");
        Picture(app.view, "departure-landscape", 960, 540);
        foreach (var (locale, exit, stay) in new[] {
            ("en", "Exit game", "Keep exploring"), ("zh-Hans", "退出游戏", "继续游览") })
        {
            app.ChangeLocale(locale);
            yield return null;
            Check(experience.Primary.GetComponentInChildren<Text>().text == exit &&
                experience.Secondary.GetComponentInChildren<Text>().text == stay, $"confirmation localized in {locale}");
        }
        experience.Primary.onClick.Invoke();
        Check(!app.ActivityOpen && experience.Current == TempleExperience.Activity.None,
            "confirmation releases activity before quitting");
        Check(File.ReadAllText(profile) == savedProfile && JsonUtility.ToJson(journey.State) == savedJourney,
            "departure leaves the profile and visit history intact");
    }

    static IEnumerator ReviewExperience(UXApp app, MP1Journey journey, string profile, bool expansion)
    {
        var steps = RunExperience(app, journey, profile, expansion);
        while (steps.MoveNext())
        {
            if (steps.Current is IEnumerator step)
                while (step.MoveNext()) yield return null;
            else
                yield return null;
        }
    }

    static IEnumerator RunExperience(UXApp app, MP1Journey journey, string profile, bool expansion)
    {
        var experience = app.GetComponent<TempleExperience>();
        if (!experience) throw new Exception("MP4 activities missing from MP1Visit");
        app.ReloadSettingsFrom(profile+".settings");
        journey.State.sound = true;
        journey.SendMessage("OnApplicationFocus",true);
        app.TestMode = true;
        var layout = new Rect(20, 15, 920, 500);
        app.OverrideViewport(960, 540, layout);
        var target = RenderTexture.GetTemporary(960, 540, 24);
        app.view.targetTexture = target;
        void Resize(int width, int height)
        {
            app.view.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            target = RenderTexture.GetTemporary(width,height,24);
            app.view.targetTexture = target;
            app.OverrideViewport(width,height,new Rect(20,15,width-40,height-40));
        }
        var seat = experience.spots.Single(spot => spot.id == "west-rest").anchor.position;
        var actor = app.actor.transform;
        void Check(bool result, string name)
        {
            if (!result) throw new Exception(name);
            Debug.Log("Temple experience: "+name);
        }
        IEnumerator Wait(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while(Time.unscaledTime < end) yield return null;
        }
        IEnumerator Walk(float x, float site, float tolerance = .27f)
        {
            Vector3 goal = new Vector3(x,0,site-148);
            float end = Time.unscaledTime + 28;
            while(Time.unscaledTime < end)
            {
                var delta = goal-actor.position;
                delta.y = 0;
                if(delta.magnitude < tolerance) break;
                var d = Quaternion.Euler(0,-app.Follow.ViewYaw,0)*delta;
                app.Router.Value = Vector2.ClampMagnitude(new Vector2(d.x,d.z)*.85f,1);
                yield return null;
            }
            app.Router.Value = Vector2.zero;
            app.Motor.HardStop();
            Check(Vector2.Distance(new Vector2(actor.position.x,actor.position.z),new Vector2(x,site-148)) < tolerance, $"walk to {x}/{site}");
        }
        void Frame(string label)
        {
            var active = RenderTexture.active;
            var image = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                image.Apply();
                File.WriteAllBytes(Evidence+"Views/"+(expansion ? "temple-expansion-" : "mp4-experience-")+label+".png",image.EncodeToPNG());
            }
            finally { RenderTexture.active=active; UnityEngine.Object.Destroy(image); }
        }
        app.Prefs.movementSpeed = 6.4f;
        Check(JourneyPlaces.All.Count(p => p.published) == 6 && JourneyPlaces.All.All(p =>
            !string.IsNullOrWhiteSpace(p.source) && p.title.Length == 3 && p.body.Length == 3),
            "six existing cards retain source, publication state and three locales");
        if (expansion)
        {
            var before = File.ReadAllText(profile);
            Check(experience.spots.Length == 6 && experience.spots.Count(spot => spot.seat) == 3 &&
                experience.spots.Select(spot => spot.id).Distinct().Count() == 6, "six scene spots including three collider-backed seats");
            Check(JourneyPlaces.All.Count(p => p.status == ContentStatus.Review) == 3 &&
                JourneyPlaces.All.Where(p => !p.published).All(p => !p.mapMarker), "three trilingual cards await publication");
            journey.OpenMapPoint(JourneyPlaces.Index("east-rest"));
            Check(!journey.PanelOpen, "unapproved content remains unavailable");

            IEnumerator Route(params (float x, float site)[] points)
            {
                foreach (var (x, site) in points)
                {
                    var segment = Walk(x, site);
                    while (segment.MoveNext()) yield return null;
                }
            }

            IEnumerator ActivityAt(string id, bool rest)
            {
                var delay = Wait(.35f);
                while (delay.MoveNext()) yield return null;
                Check(experience.Primary.gameObject.activeInHierarchy, "approach shows " + id);
                Vector3 foot = actor.position;
                float zoom = app.Follow.ZoomGoal;
                experience.Primary.onClick.Invoke();
                delay = Wait(rest ? 2.6f : 1.55f);
                while (delay.MoveNext()) yield return null;
                var spot = experience.spots.Single(p => p.id == id);
                if (rest)
                {
                    Check(experience.Current == TempleExperience.Activity.Seated &&
                        Vector3.Distance(actor.position, spot.approach) < .035f, "visitor reached seat mark " + id);
                    foot = actor.position;
                }
                Check(app.ActivityOpen && experience.ActiveSpotId == id && app.Motor.Velocity == Vector3.zero &&
                    Vector3.Distance(actor.position, foot) < .02f, "activity entered " + id);
                Check(Quaternion.Angle(app.view.transform.rotation,
                    Quaternion.Euler(app.Follow.Pitch, app.Follow.Yaw, 0)) < 3f, "camera reached " + id);
                Frame(id);
                if (rest)
                {
                    var rig = actor.GetComponentInChildren<VisitorLocomotion>().GetComponent<Animator>();
                    var hip = rig.GetBoneTransform(HumanBodyBones.Hips);
                    Check(Vector3.Distance(hip.position, spot.anchor.position + Vector3.up * .13f) < .22f,
                        "pelvis near seat at " + id);
                    foreach (var bone in new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot})
                    {
                        var ankle = rig.GetBoneTransform(bone).position;
                        Check(!spot.seat.bounds.Contains(ankle) &&
                            Vector3.Dot(ankle - spot.anchor.position, spot.anchor.forward) > .16f,
                            "foot stays on open side at " + id + " " + bone);
                    }
                    experience.Secondary.onClick.Invoke();
                    delay = Wait(1.4f);
                    while (delay.MoveNext()) yield return null;
                    Check(app.Follow.AvatarHidden && experience.Current == TempleExperience.Activity.Quiet, "quiet view " + id);
                    Frame(id+"-quiet");
                }
                if (id == "sanctuary-view")
                    Check(Vector3.Angle(actor.forward, Vector3.forward) < 3, "visitor faces the sanctuary");
                if (id == "east-rest")
                    experience.SendMessage("OnApplicationPause", true);
                else
                    experience.Primary.onClick.Invoke();
                delay = Wait(rest ? 1.1f : .55f);
                while (delay.MoveNext()) yield return null;
                Check(!app.ActivityOpen && app.Hud.Root.gameObject.activeSelf && app.Router.Value == Vector2.zero &&
                    Mathf.Abs(zoom - app.Follow.ZoomGoal) < .01f && Vector3.Distance(actor.position,foot) < .02f,
                    "walking restored " + id);
            }

            Check(Vector3.Distance(actor.position, new Vector3(0,.05f,4-148)) < .2f, "natural arrival spawn");
            yield return Route((0,11.5f),(-30,11.5f),(-30,28.7f),(-53.95f,28.7f),
                (-65.5f,30.15f),(-65.5f,40),(-40,40),(-40,80));
            yield return ActivityAt("lotus-view", false);
            journey.OpenNearby();
            Check(journey.PanelOpen && journey.Nearest == JourneyPlaces.Index("lotus"), "approved lotus card after viewing");
            journey.Close();
            yield return Route((-40,92),(-59,102),(-48,99),(-48,145.4f),(-53.15f,145.4f),
                (-56.3f,145.4f),(-58.5f,147.65f));
            yield return ActivityAt("west-rest", true);
            yield return Route((-58.5f,146.9f),(-63.5f,147.45f));
            yield return ActivityAt("west-rest-outer", true);
            yield return Route((-58.5f,146.9f),(-56.3f,145.4f),(-53.15f,145.4f),(-48,145.4f),
                (-48,137),(-40,136),(-40,140),(0,142));
            yield return ActivityAt("main-hall-court", false);
            yield return Route((40,142),(40,136),(48,136),(48,140.65f),(51,145.4f),(56.8f,145.4f),(64.87f,146));
            Resize(540,960);
            app.ChangeLocale("zh-Hans");
            yield return ActivityAt("east-rest", true);
            Resize(960,540);
            app.ChangeLocale("vi");
            yield return Route((56.8f,145.4f),(51,145.4f),(48,140.65f),(48,136),(40,136),(40,142),
                (0,142),(0,172.6f),(0,181.5f),(0,192));
            yield return ActivityAt("sanctuary-view", false);
            yield return Route((0,181.5f));
            journey.OpenNearby();
            Check(journey.PanelOpen && journey.Nearest == JourneyPlaces.Index("hall"), "approved hall card after viewing");
            yield return Wait(.45f);
            Frame("hall-card");
            journey.Close();
            Check(File.ReadAllText(profile) == before && journey.State.visited.Length == 0, "activities do not change profile or visit history");
            app.view.targetTexture=null;
            RenderTexture.ReleaseTemporary(target);
            yield break;
        }
        Place(app,new Vector3(-48,.20f,145.4f-148));
        foreach(var point in new[]{(-53.15f,145.4f),(-56.3f,145.4f),(-58.5f,147.7f)})
            yield return Walk(point.Item1,point.Item2);
        yield return Wait(.35f);
        Check(experience.Primary.gameObject.activeInHierarchy, "bench offer is present in range");
        Frame("01-approach");
        experience.Primary.onClick.Invoke();
        yield return Wait(2.1f);
        Check(app.ActivityOpen && experience.Current==TempleExperience.Activity.Seated, "sit is active");
        var visitor=actor.GetComponentInChildren<VisitorLocomotion>();
        var animator=visitor.GetComponent<Animator>();
        var hip=animator.GetBoneTransform(HumanBodyBones.Hips);
        Check(Vector3.Distance(hip.position,seat+Vector3.up*.13f)<.22f,$"pelvis near seat: {hip.position}");
        var foot=actor.position;
        var wind=journey.GetComponentsInChildren<AudioSource>().Single(s=>s.name=="Garden breeze");
        Frame("02-sit");
        Check(wind.volume > 0, $"ambient wind remains unmuted while seated ({wind.volume:F3}, focus={Application.isFocused})");
        experience.Secondary.onClick.Invoke();
        yield return Wait(1.2f);
        Check(app.Follow.AvatarHidden && experience.Current==TempleExperience.Activity.Quiet &&
            !app.Hud.Root.gameObject.activeSelf, "quiet view hides avatar and walking HUD");
        Frame("03-quiet");
        Resize(540,960);
        app.ChangeLocale("en");
        yield return Wait(.65f);
        Check(experience.Primary.GetComponentInChildren<Text>().text=="Stand up", "portrait controls use English");
        Frame("07-quiet-portrait");
        app.ChangeLocale("zh-Hans");
        yield return Wait(.2f);
        Check(experience.Primary.GetComponentInChildren<Text>().text=="起身", "portrait controls use Simplified Chinese");
        app.ChangeLocale("vi");
        Resize(960,540);
        experience.SendMessage("OnApplicationPause",true);
        yield return Wait(.35f);
        Check(!app.ActivityOpen && app.Router.Value==Vector2.zero && Vector3.Distance(foot,actor.position)<.015f,
            "pause cancels activity without moving controller");
        experience.Primary.onClick.Invoke();
        yield return Wait(.65f);
        experience.Primary.onClick.Invoke();
        yield return Wait(.95f);
        Check(!app.ActivityOpen && app.Hud.Root.gameObject.activeSelf, "Stand up restores walking HUD");
        Frame("04-stand");
        foreach(var point in new[]{(-56.3f,145.4f),(-53.15f,145.4f),(-48f,145.4f),
            (-48f,137f),(-40f,136f),(-40f,140f),(0f,142f),(0f,172.6f),(0f,181.5f),(0f,192f)})
            yield return Walk(point.Item1,point.Item2);
        yield return Wait(.4f);
        Check(experience.Primary.gameObject.activeInHierarchy, "hall offer is present at the viewing point");
        experience.Primary.onClick.Invoke();
        yield return Wait(.85f);
        Check(experience.Current==TempleExperience.Activity.Viewing && !journey.PanelOpen, "neutral hall view opens");
        Frame("05-hall");
        experience.Primary.onClick.Invoke();
        yield return Walk(0,181.5f);
        yield return Wait(.4f);
        journey.OpenNearby();
        Check(journey.PanelOpen && !app.ActivityOpen, "existing hall information opens after continuing");
        yield return Wait(.35f);
        Frame("06-information");
        journey.Close();
        app.view.targetTexture=null;
        RenderTexture.ReleaseTemporary(target);
    }
}
