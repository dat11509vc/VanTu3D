using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VanTu.MP1;
using VanTu.UX00R02B;

[InitializeOnLoad]
public static class MP6VisitorProfileReview
{
    private const string Key = "MP6VisitorProfileReview";
    private static int phase;
    private static float until, deadline;
    private static bool loading;
    private static UXApp app;
    private static VisitorAppearance visitor;
    private static VisitorLocomotion locomotion;
    private static TempleExperience experience;
    private static Animator animator;
    private static RenderTexture preview;
    private static TempleExperience.Spot seat;
    private static Vector3 origin, initialHip;
    private static Vector3 seatEntry;
    private static Bounds stair;
    private static bool capturedStair;
    private static string Profile => Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");

    static MP6VisitorProfileReview() => EditorApplication.update += Review;

    public static void PreviewOnly()
    {
        Begin();
        SessionState.SetBool(Key + ".preview", true);
    }

    public static void Begin()
    {
        if (string.IsNullOrEmpty(Profile) || File.Exists(Profile))
            throw new InvalidOperationException("Expected a fresh isolated profile path.");
        Environment.SetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH", Profile + ".journey");
        EditorSceneManager.OpenScene(MP1VisitorAssets.Visit);
        SessionState.SetBool(Key + ".preview", false);
        SessionState.SetBool(Key + ".garment", Environment.GetEnvironmentVariable("VT_MP1_GARMENT_REVIEW") == "1");
        SessionState.SetBool(Key + ".clothing", Environment.GetEnvironmentVariable("VT_MP1_CLOTHING_REVIEW") == "1");
        SessionState.SetString(Key + ".seat", Environment.GetEnvironmentVariable("VT_MP1_SEAT_REVIEW") ?? "");
        SessionState.SetString(Key, Environment.GetEnvironmentVariable("VT_MP3_BODY") == "male" ? "male" : "female");
        EditorApplication.EnterPlaymode();
    }

    private static void Review()
    {
        var body = SessionState.GetString(Key, "");
        if (!Application.isPlaying || body.Length == 0) return;
        bool garment = SessionState.GetBool(Key + ".garment", false);
        string seatId = SessionState.GetString(Key + ".seat", "");
        try
        {
            if (phase == 0)
            {
                var creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
                if (!creation || !creation.app.Ready || !creation.app.EntryGate ||
                    !GameObject.Find("Portrait camera")) return;
                app = creation.app;
                app.TestMode = true;
                deadline = Time.unscaledTime + (garment ? 90 : 30);
                var options = body == "female" ? (1, 2, 2) : (0, 0, garment ? 2 : 0);
                Press($"Appearance 0 {options.Item1}");
                Press($"Appearance 1 {options.Item2}");
                Press($"Appearance 2 {options.Item3}");
                until = Time.unscaledTime + .45f;
                phase++;
            }

            if (Time.unscaledTime > deadline) throw new InvalidOperationException("R04 profile review timed out.");
            if (Time.unscaledTime < until || loading) return;
            string hair = body == "female" ? "tied" : "short";
            string outfit = body == "female" || garment ? "long-tunic" : "lay-blue";
            if (phase == 1)
            {
                var camera = GameObject.Find("Portrait camera").GetComponent<Camera>();
                var portrait = camera.targetTexture;
                Expect(portrait && portrait.IsCreated(), "R04 portrait is rendered");
                if (SessionState.GetBool(Key + ".clothing", false))
                {
                    Capture(portrait, body, "long-tunic");
                    Press("Appearance 2 0");
                    until = Time.unscaledTime + .35f;
                    phase = 21;
                    return;
                }
                if (SessionState.GetBool(Key + ".preview", false))
                {
                    Expect(!camera.enabled && portrait.width == 768, "portrait camera sleeps between edits");
                    var before = ReadPortrait(portrait);
                    var drag = new PointerEventData(EventSystem.current) { delta = new Vector2(155, 0) };
                    ExecuteEvents.Execute(GameObject.Find("3D preview"), drag, ExecuteEvents.dragHandler);
                    Expect(camera.enabled, "drag schedules a new frame");
                    preview = portrait;
                    initialPortrait = before;
                    until = Time.unscaledTime + .35f;
                    phase = 10;
                    return;
                }
                Capture(portrait, body, "portrait");
                GameObject.Find("Character name").GetComponent<InputField>().text = "Nguyễn An";
                Press("Enter temple");
                Expect(!app.EntryGate, "creation enters temple");
                CheckProfile(body,hair,outfit);
                var loadingScene = SceneManager.LoadSceneAsync(MP1VisitorAssets.Visit);
                if (loadingScene == null) throw new InvalidOperationException("MP1 scene cannot reload.");
                loading = true;
                loadingScene.completed += _ => loading = false;
                phase++;
            }
            else if (phase == 21 || phase == 22)
            {
                var camera = GameObject.Find("Portrait camera").GetComponent<Camera>();
                Capture(camera.targetTexture, body, phase == 21 ? "lay-blue" : "linen");
                Press(phase == 21 ? "Appearance 2 1" : "Appearance 2 2");
                until = Time.unscaledTime + .35f;
                phase = phase == 21 ? 22 : 1;
                if (phase == 1) SessionState.EraseBool(Key + ".clothing");
            }
            else if (phase == 10)
            {
                var camera = GameObject.Find("Portrait camera").GetComponent<Camera>();
                var rotated = ReadPortrait(preview);
                Expect(!camera.enabled && !initialPortrait.SequenceEqual(rotated), "rotated portrait appears and camera returns to sleep");
                File.WriteAllBytes("D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/Views/visitor-preview-" +
                    body + ".png", rotated);
                GameObject.Find("Character name").GetComponent<InputField>().text = "Nguyễn An";
                Press("Enter temple");
                Expect(!app.EntryGate && app.view.enabled, "creation closes preview and restores game view");
                SessionState.EraseString(Key);
                SessionState.EraseBool(Key + ".preview");
                EditorApplication.Exit(0);
            }
            else if (phase == 2)
            {
                var creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
                if (!creation || !creation.app.Ready || creation.app.EntryGate) return;
                app = creation.app;
                app.TestMode = true;
                visitor = app.actor.GetComponentsInChildren<VisitorAppearance>().SingleOrDefault();
                if (!visitor) return;
                Expect(visitor.name.StartsWith("R04Visitor_", StringComparison.Ordinal) && visitor.bodyId == body &&
                    visitor.hairstyles.Single(option => option.renderer.gameObject.activeSelf).id == hair &&
                    visitor.outfits.Single(option => option.renderer.gameObject.activeSelf).id == outfit,
                    "new prefab and exact legacy IDs restored after reload");
                CheckProfile(body,hair,outfit);
                locomotion = visitor.GetComponent<VisitorLocomotion>();
                animator = visitor.GetComponent<Animator>();
                if (seatId.Length == 0) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                bool portraitSeat = seatId.Length > 0 && body == "female";
                int width = portraitSeat ? 540 : 1080, height = portraitSeat ? 960 : 720;
                preview = RenderTexture.GetTemporary(width,height,24);
                app.OverrideViewport(width,height,new Rect(0,0,width,height));
                app.view.targetTexture = preview;
                experience = app.GetComponent<TempleExperience>();
                string targetSeat = seatId.Length > 0 ? seatId : body == "female" || garment ? "west-rest" : "east-rest";
                seat = experience.spots.Single(spot => spot.id == targetSeat);
                var actor = app.actor;
                origin = seat.approach;
                seatEntry = seatId.Length > 0 ? origin + seat.anchor.right * .54f : origin;
                actor.enabled = false;
                actor.transform.SetPositionAndRotation(seatEntry,seat.anchor.rotation);
                actor.enabled = true;
                Physics.SyncTransforms();
                if (seatId.Length == 0) app.SetActivityGate(true);
                app.Follow.Yaw = seat.anchor.eulerAngles.y + (body == "female" || garment ? 130 : 191);
                app.Follow.Pitch = 6;
                app.Follow.ActivityDistance = 2.9f;
                app.Follow.ActivityOffset = seat.anchor.position-origin-Vector3.up*.59f;
                until = Time.unscaledTime + .8f;
                phase++;
            }
            else if (phase == 3)
            {
                initialHip = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                if (seatId.Length > 0)
                {
                    Press(experience.Primary.name);
                    Expect(experience.Current == TempleExperience.Activity.ApproachingSeat &&
                        experience.ActiveSpotId == seatId && Vector3.Distance(app.actor.transform.position, seatEntry) < .025f,
                        "seat opens without snapping the capsule to the mark");
                    app.TryBack();
                    Expect(!app.ActivityOpen && Vector3.Distance(app.actor.transform.position, seatEntry) < .025f,
                        "cancel before the first step stays at the approach position");
                    Press(experience.Primary.name);
                    phase = 25;
                    return;
                }
                else locomotion.SetSeat(seat.anchor, seat.seat);
                until = Time.unscaledTime + .36f;
                phase++;
            }
            else if (phase == 25)
            {
                if (!app.ActivityOpen) throw new InvalidOperationException("Seat approach ended before sitting.");
                if (experience.Current != TempleExperience.Activity.Seated) return;
                origin = app.actor.transform.position;
                Expect(Vector3.Distance(origin, seat.approach) < .035f &&
                    Vector3.Distance(origin, seatEntry) > .48f, "capsule walks to the seat mark before sitting");
                until = Time.unscaledTime + .36f;
                phase = 4;
            }
            else if (phase == 4)
            {
                var hip = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                var spine = animator.GetBoneTransform(HumanBodyBones.Spine).position;
                var head = animator.GetBoneTransform(HumanBodyBones.Head).position;
                float lean = Vector3.Angle(head-spine,Vector3.up);
                Expect(hip.y < initialHip.y-.03f && lean > 6, "sit blends with a visible weight shift");
                until = Time.unscaledTime + (seatId.Length > 0 ? 1.45f : .60f);
                phase++;
            }
            else if (phase == 5)
            {
                var hip = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                Expect(hip.y > seat.anchor.position.y && hip.y < seat.anchor.position.y + .19f &&
                    Vector3.Distance(new Vector3(hip.x,0,hip.z),new Vector3(seat.anchor.position.x,0,seat.anchor.position.z)) < .13f,
                    "hips land on the built seat");
                foreach (var slot in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                {
                    var foot = animator.GetBoneTransform(slot).position;
                    Expect(Vector3.Dot(foot-seat.anchor.position,seat.anchor.forward) > .16f &&
                        foot.y >= origin.y && foot.y < origin.y + .20f, "seated foot stays above the floor and in front of seat");
                }
                if (seatId.Length > 0)
                {
                    CheckSeatFraming();
                    Bounds bench = seat.seat.bounds;
                    Vector3 forward = seat.anchor.forward;
                    float front = Vector3.Dot(bench.center, forward) +
                        Mathf.Abs(forward.x) * bench.extents.x + Mathf.Abs(forward.z) * bench.extents.z;
                    foreach (var slot in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
                    {
                        float clearance = Vector3.Dot(animator.GetBoneTransform(slot).position, forward) - front;
                        Expect(clearance >= .065f,
                            $"seat {seatId} {body} {slot}: knee past bench front {clearance:F3} m");
                    }
                }
                Capture(preview,body,"seated");
                if (seatId.Length > 0)
                {
                    Press(experience.Secondary.name);
                    until = Time.unscaledTime + .7f;
                    phase = 12;
                    return;
                }
                else locomotion.SetSeat(null, null);
                until = Time.unscaledTime + .91f;
                phase++;
            }
            else if (phase == 12)
            {
                Expect(experience.Current == TempleExperience.Activity.Quiet && app.Follow.AvatarHidden,
                    "quiet mode hides the seated visitor");
                Press(experience.Secondary.name);
                until = Time.unscaledTime + 1.45f;
                phase = 13;
            }
            else if (phase == 13)
            {
                Expect(experience.Current == TempleExperience.Activity.Seated, "returned from quiet to the seat");
                CheckSeatFraming();
                Press(experience.Primary.name);
                Expect(experience.Current == TempleExperience.Activity.Rising && app.ActivityOpen &&
                    !experience.Primary.gameObject.activeSelf && !experience.Secondary.gameObject.activeSelf,
                    "stand keeps movement locked and hides activity buttons during the rise");
                app.TryBack();
                Expect(app.ActivityOpen, "Back during the rise cannot release movement early");
                app.Router.Value = Vector2.up;
                until = Time.unscaledTime + .27f;
                phase = 23;
            }
            else if (phase == 23)
            {
                Expect(app.ActivityOpen && Vector3.Distance(app.actor.transform.position, origin) < .01f,
                    "movement intent cannot move the capsule while the avatar is rising");
                Capture(preview, body, "rising");
                until = Time.unscaledTime + .64f;
                phase = 6;
            }
            else if (phase == 6)
            {
                if (seatId.Length > 0)
                    Expect(experience.Current == TempleExperience.Activity.None && !app.ActivityOpen,
                        "walking resumes after the rise completes");
                Expect(Vector3.Distance(app.actor.transform.position,origin) < .01f &&
                    Mathf.Abs(animator.GetBoneTransform(HumanBodyBones.Hips).position.y-initialHip.y) < .07f,
                    "stand restores posture without moving the player collider");
                app.SetActivityGate(false);
                if (seatId.Length > 0)
                {
                    Expect(app.Router.Value == Vector2.zero, "a fresh movement input is required after the rise");
                    app.Router.Value = Vector2.up * .6f;
                    until = Time.unscaledTime + .23f;
                    phase = 24;
                    return;
                }
                if (!garment) { Finish(); return; }
                var proxy = app.actor.GetComponent<R32Stairs>().proxy;
                Expect(proxy && proxy.enabled, "main stair proxy is active");
                stair = proxy.bounds;
                Place(new Vector3(0,stair.min.y+.05f,stair.min.z-1.3f));
                app.Follow.ActivityDistance = 3.4f;
                app.Follow.ActivityOffset = Vector3.zero;
                app.Follow.Yaw = -33;
                app.Follow.Pitch = 10;
                app.Prefs.movementSpeed = 3.2f;
                phase = 7;
            }
            else if (phase == 24)
            {
                Expect(Vector3.Distance(app.actor.transform.position, origin) > .03f,
                    "the visitor can walk immediately after the rise");
                app.Router.Value = Vector2.zero;
                Finish();
            }
            else if (phase == 7 || phase == 8)
            {
                bool ascending = phase == 7;
                var axis = Quaternion.Euler(0,-app.Follow.ViewYaw,0) * (ascending ? Vector3.forward : Vector3.back);
                app.Router.Value = new Vector2(axis.x,axis.z);
                var foot = app.actor.transform.position;
                string action = ascending ? "Stair Ascend" : "Stair Descend";
                if (!capturedStair && foot.y > stair.min.y+.8f && foot.y < stair.max.y-.8f &&
                    animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Animator.StringToHash(action))
                {
                    Capture(preview,body,ascending ? "ascent" : "descent");
                    capturedStair = true;
                }
                if (ascending ? foot.z < stair.max.z+.6f : foot.z > stair.min.z-1) return;
                Expect(capturedStair, action + " captured on the main stair");
                capturedStair = false;
                phase++;
                if (ascending) return;
                app.Router.Value = Vector2.zero;
                app.Motor.HardStop();
                Place(new Vector3(0,3.641f,42.55f));
                app.SetActivityGate(true);
                app.Follow.ActivityDistance = 3.2f;
                app.Follow.Yaw = -47;
                app.Follow.Pitch = 7;
                until = Time.unscaledTime+.7f;
            }
            else if (phase == 9)
            {
                Expect(locomotion.TryPlayCeremony(VisitorLocomotion.Ceremony.Bow), "bow begins in long tunic");
                phase = 11;
            }
            else if (phase == 11 && locomotion.CeremonyProgress >= .52f)
            {
                Capture(preview,body,"bow");
                locomotion.CancelCeremony();
                app.SetActivityGate(false);
                Finish();
            }
        }
        catch (Exception e)
        {
            SessionState.EraseString(Key);
            Debug.LogException(e);
            EditorApplication.Exit(8);
        }
    }

    private static void CheckSeatFraming()
    {
        Debug.Log($"Seat camera: yaw {app.Follow.Yaw:F1}, pitch {app.Follow.Pitch:F1}, pivot {app.Follow.Pivot}, pose {app.view.transform.position}, boom {app.Follow.ActualDistance:F2}, pavilion {string.Join(", ", app.view.GetComponents<RestPavilionCamera>().Select(c => c.Length.ToString("F2")))}");
        var head = animator.GetBoneTransform(HumanBodyBones.Head).position;
        Vector3 top = app.view.WorldToViewportPoint(head + Vector3.up * .36f);
        foreach (var slot in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
        {
            var shoe = animator.GetBoneTransform(slot).position;
            Vector3 bottom = app.view.WorldToViewportPoint(shoe - Vector3.up * .10f);
            Expect(!app.Follow.AvatarHidden && top.z > 2.1f && top.y < .96f &&
                top.x > .12f && top.x < .88f && bottom.z > 2.1f && bottom.y > .14f &&
                bottom.x > .12f && bottom.x < .88f &&
                !app.view.GetComponents<RestPavilionCamera>().Any(camera => camera.Cutaway),
                $"seated visitor above the buttons: head {top}, {slot} {bottom}");
        }
    }

    private static void Place(Vector3 position)
    {
        app.actor.enabled = false;
        app.actor.transform.SetPositionAndRotation(position, Quaternion.identity);
        app.actor.enabled = true;
        Physics.SyncTransforms();
    }

    private static void Finish()
    {
        app.view.targetTexture = null;
        RenderTexture.ReleaseTemporary(preview);
        SessionState.EraseString(Key);
        Debug.Log("R04 PROFILE AND SEAT COMPLETE");
        EditorApplication.Exit(0);
    }

    private static byte[] initialPortrait;

    private static void CheckProfile(string body, string hair, string outfit)
    {
        var store = new CharacterProfileStore(Profile);
        Expect(store.Load(out var profile) == CharacterProfileStatus.Ready && profile.DisplayName == "Nguyễn An" &&
            profile.BodyId == body && profile.HairId == hair && profile.OutfitId == outfit,
            "profile kept body, name and original option IDs");
    }

    private static void Press(string name)
    {
        var button = GameObject.Find(name)?.GetComponent<Button>();
        if (!button || !button.interactable) throw new InvalidOperationException("Unavailable creation control " + name);
        button.onClick.Invoke();
    }

    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        Debug.Log("R04 review: " + message);
    }

    private static void Capture(RenderTexture source, string body, string stage)
    {
        string series = Environment.GetEnvironmentVariable("VT_MP1_VISITOR_EVIDENCE") ?? "r04-runtime";
        File.WriteAllBytes("D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/Views/" + series + "-" +
            body + "-" + stage + ".png", ReadPortrait(source));
    }

    private static byte[] ReadPortrait(RenderTexture source)
    {
        var previous = RenderTexture.active;
        var image = new Texture2D(source.width,source.height,TextureFormat.RGB24,false);
        try
        {
            RenderTexture.active = source;
            image.ReadPixels(new Rect(0,0,source.width,source.height),0,0);
            image.Apply();
            return image.EncodeToPNG();
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.Destroy(image);
        }
    }
}
