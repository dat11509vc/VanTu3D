using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.MP1;
using VanTu.UX00R02B;

[InitializeOnLoad]
public static class MP6VisitorCeremonyReview
{
    private const string Key = "MP6VisitorCeremonyReview";
    private static int phase;
    private static float deadline, until, observedRelease;
    private static Vector3 target, startPosition;
    private static Vector3 leftRest, rightRest;
    private static VisitorLocomotion visitor;
    private static Animator animator;
    private static RenderTexture preview;
    private static UXApp app;

    static MP6VisitorCeremonyReview() => EditorApplication.update += Review;

    public static void Begin()
    {
        var path = Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");
        var body = Environment.GetEnvironmentVariable("VT_MP3_BODY") == "male" ? CharacterProfile.Male : CharacterProfile.Female;
        if (string.IsNullOrEmpty(path) || File.Exists(path) ||
            !CharacterProfile.TryCreate("Visitor", body, "short", "linen", out var profile))
            throw new InvalidOperationException("Expected an isolated ceremony fixture.");
        File.WriteAllText(path, JsonUtility.ToJson(profile));
        Environment.SetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH", path + ".journey");
        EditorSceneManager.OpenScene(MP1VisitorAssets.Visit);
        SessionState.SetString(Key, body);
        EditorApplication.EnterPlaymode();
    }

    private static void Review()
    {
        var body = SessionState.GetString(Key, "");
        if (!Application.isPlaying || body.Length == 0) return;
        try
        {
            if (phase == 0)
            {
                app = UnityEngine.Object.FindAnyObjectByType<UXApp>();
                if (!app || !app.Ready) return;
                visitor = app.actor.GetComponentInChildren<VisitorLocomotion>();
                if (!visitor) return;
                animator = visitor.GetComponent<Animator>();
                app.TestMode = true;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                preview = RenderTexture.GetTemporary(1080,720,24);
                app.view.targetTexture = preview;
                app.OverrideViewport(1080, 720, new Rect(0,0,1080,720));
                app.actor.enabled = false;
                startPosition = new Vector3(0, 3.641f, 42.55f);
                app.actor.transform.SetPositionAndRotation(startPosition, Quaternion.identity);
                app.actor.enabled = true;
                Physics.SyncTransforms();
                app.SetActivityGate(true);
                app.Follow.Yaw = -48;
                app.Follow.Pitch = 9;
                app.Follow.ActivityDistance = 3.0f;
                app.Follow.ActivityOffset = new Vector3(.18f,-.29f,0);
                deadline = Time.unscaledTime + 27f;
                until = Time.unscaledTime + .85f;
                phase = 1;
            }
            if (Time.unscaledTime > deadline) throw new InvalidOperationException("Ceremony review timed out.");
            if (Time.unscaledTime < until) return;
            Vector3 l = animator.GetBoneTransform(HumanBodyBones.LeftHand).position;
            Vector3 r = animator.GetBoneTransform(HumanBodyBones.RightHand).position;
            if (phase == 1)
            {
                leftRest = l;
                rightRest = r;
                Expect(visitor.TryPlayCeremony(VisitorLocomotion.Ceremony.Salute), "salute starts");
                phase++;
            }
            else if (phase == 2 && visitor.CeremonyProgress >= .49f)
            {
                float gap = Vector3.Distance(l, r);
                Debug.Log($"CEREMONY {body} salute gap={gap:F3} baseline={Vector3.Distance(leftRest,rightRest):F3}");
                Expect(gap < .13f && l.y > startPosition.y + .74f, "palms meet in front of chest");
                Frame(body, "salute");
                phase++;
            }
            else if (phase == 3 && visitor.CeremonyProgress >= 1)
            {
                Expect(visitor.TryPlayCeremony(VisitorLocomotion.Ceremony.Bow), "bow starts after salute");
                phase++;
            }
            else if (phase == 4 && visitor.CeremonyProgress >= .52f)
            {
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                var bodyTilt = Vector3.Angle(Vector3.up, head.position-spine.position);
                Debug.Log($"CEREMONY {body} bow tilt={bodyTilt:F2}");
                Expect(bodyTilt > 12, "upper body bows");
                Frame(body, "bow");
                phase++;
            }
            else if (phase == 5 && visitor.CeremonyProgress >= 1)
            {
                target = startPosition + new Vector3(0, 1.009f, .46f);
                Expect(visitor.TryPlayCeremony(VisitorLocomotion.Ceremony.Flower, target), "flower starts");
                phase++;
            }
            else if (phase == 6 && visitor.CeremonyProgress >= VisitorLocomotion.FlowerReleaseProgress)
            {
                observedRelease = Vector3.Distance(visitor.CeremonyHand.position, target);
                Debug.Log($"CEREMONY {body} release error={observedRelease:F3} forward={visitor.CeremonyHand.forward:F3} up={visitor.CeremonyHand.up:F3}");
                Expect(observedRelease < .065f, "grip reaches tray");
                Expect(Vector3.Dot(visitor.CeremonyHand.up, Vector3.up) > .85f, "petals face up over tray");
                Frame(body, "flower");
                visitor.CancelCeremony();
                until = Time.unscaledTime + .5f;
                phase++;
            }
            else if (phase == 7)
            {
                Expect(Vector3.Distance(app.actor.transform.position, startPosition) < .035f, "ceremonies are in place");
                Expect(Vector3.Distance(r, rightRest) < .10f, "cancel returns right arm");
                app.SetActivityGate(false);
                app.view.targetTexture = null;
                RenderTexture.ReleaseTemporary(preview);
                SessionState.EraseString(Key);
                Debug.Log("CEREMONY REVIEW COMPLETE");
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            SessionState.EraseString(Key);
            Debug.LogException(e);
            EditorApplication.Exit(8);
        }
    }

    private static void Expect(bool condition, string note)
    {
        if (!condition) throw new InvalidOperationException(note);
        Debug.Log("Ceremony review: " + note);
    }

    private static void Frame(string body, string name)
    {
        const int width = 1080, height = 720;
        var previous = RenderTexture.active;
        var previousTarget = app.view.targetTexture;
        var target = RenderTexture.GetTemporary(width,height,24);
        var image = new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            app.view.targetTexture = target;
            app.view.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0,0,width,height),0,0);
            image.Apply();
            File.WriteAllBytes("D:/SOURCE/VanTu3D/Docs/Programme/MP1Production/Views/r04-ceremony-" +
                body + "-" + name + ".png", image.EncodeToPNG());
        }
        finally
        {
            app.view.targetTexture = previousTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(image);
        }
    }
}
