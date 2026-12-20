using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VanTu.MP1;

[InitializeOnLoad]
public static class MP1CharacterCreationValidation
{
    private const string Session = "MP1CharacterCreationValidation.Active";
    private const string CompatibilitySession = Session + ".Compatibility";
    private const string SaveRetrySession = Session + ".SaveRetry";
    private const string EditSession = Session + ".Edit";
    private static IEnumerator validation;
    private static double timeout;
    private static int frame;
    private static string TestPath => Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");

    static MP1CharacterCreationValidation()
    {
        EditorApplication.update += Tick;
    }

    public static void Run()
    {
        if (string.IsNullOrEmpty(TestPath) || File.Exists(TestPath) || File.Exists(TestPath + ".tmp"))
            throw new InvalidOperationException("A fresh isolated profile path is required.");
        SessionState.EraseBool(CompatibilitySession);
        SessionState.EraseBool(SaveRetrySession);
        SessionState.EraseBool(EditSession);
        EditorSceneManager.OpenScene(MP1VisitorAssets.Visit);
        SessionState.SetBool(Session, true);
        EditorApplication.EnterPlaymode();
    }

    public static void RunCompatibility()
    {
        Run();
        SessionState.SetBool(CompatibilitySession, true);
    }

    public static void RunSaveRetry()
    {
        Run();
        SessionState.SetBool(SaveRetrySession, true);
    }

    public static void RunEdit()
    {
        if (string.IsNullOrEmpty(TestPath) || File.Exists(TestPath) || File.Exists(TestPath + ".tmp"))
            throw new InvalidOperationException("A fresh isolated profile path is required.");
        CharacterProfile.TryCreate("Nguyễn An", CharacterProfile.Female, "tied", "linen", out var saved);
        File.WriteAllText(TestPath, JsonUtility.ToJson(saved));
        Environment.SetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH", TestPath + ".journey");
        SessionState.SetBool(CompatibilitySession, false);
        SessionState.SetBool(SaveRetrySession, false);
        SessionState.SetBool(EditSession, true);
        SessionState.SetBool(Session, true);
        EditorSceneManager.OpenScene(MP1VisitorAssets.Visit);
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Session, false) || !Application.isPlaying || frame == Time.frameCount)
            return;
        frame = Time.frameCount;
        try
        {
            if (validation == null)
            {
                validation = SessionState.GetBool(EditSession, false) ? ValidateEdit() :
                    SessionState.GetBool(SaveRetrySession, false) ? ValidateSaveRetry() :
                    SessionState.GetBool(CompatibilitySession, false) ? ValidateCompatibility() : Validate();
                timeout = EditorApplication.timeSinceStartup + 75;
            }
            if (EditorApplication.timeSinceStartup > timeout)
                throw new TimeoutException("MP1 character creation smoke test.");
            if (!validation.MoveNext())
                Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Exit(1);
        }
    }

    private static IEnumerator ValidateEdit()
    {
        for (int i = 0; i < 12; i++) yield return null;
        var creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
        var app = creation.app;
        app.ReloadSettingsFrom(TestPath + ".settings");
        app.OverrideViewport(540, 960, new Rect(16, 22, 508, 916));
        app.TestMode = true;
        var actor = app.actor;
        actor.enabled = false;
        actor.transform.position = new Vector3(0, 3.641f, 34);
        actor.enabled = true;
        var foot = actor.transform.position;
        var initial = actor.GetComponentInChildren<VisitorAppearance>();
        var originalBytes = File.ReadAllText(TestPath);
        void Tap(Button button)
        {
            Require(button.IsActive() && button.IsInteractable(), "edit control available");
            ExecuteEvents.Execute(button.gameObject,
                new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                ExecuteEvents.pointerClickHandler);
        }
        InputField Name() => GameObject.Find("Character name").GetComponent<InputField>();
        void Open()
        {
            app.OpenSettings();
            Canvas.ForceUpdateCanvases();
            app.Hud.SettingsScroll.verticalNormalizedPosition = 0;
            Tap(app.Hud.Buttons["edit_visitor"]);
            Require(app.EntryGate && !app.view.enabled && !app.SettingsOpen, "profile editor gates the active visit");
            var save = (RectTransform)FindButton("Enter temple").transform;
            var cancel = (RectTransform)FindButton("Cancel visitor edit").transform;
            Require(save.anchoredPosition.x >= cancel.anchoredPosition.x + cancel.rect.width &&
                app.Safe.Contains(cancel.anchoredPosition) &&
                app.Safe.Contains(save.anchoredPosition + save.rect.size), "save and cancel fit the safe area");
        }

        Open();
        Require(Name().text == "Nguyễn An", "profile name prefilled");
        Name().ActivateInputField();
        yield return null;
        Require(Name().isFocused && app.TryBack() && !Name().isFocused && app.EntryGate,
            "Back first dismisses name input without closing the editor");
        Name().ActivateInputField();
        yield return null;
        Require(Name().isFocused, "name input can reopen");
        Name().text = "Mai Anh";
        Name().ProcessEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
        Name().DeactivateInputField();
        Require(Name().wasCanceled && Name().text == "Mai Anh", "UGUI cancel preserves the latest name draft");
        Require(app.TryBack() && app.EntryGate && Name().text == "Mai Anh",
            "Back arriving after a canceled text session keeps the form and draft");
        Require(app.TryBack() && app.EntryGate && Name().text == "Mai Anh",
            "repeated Back never implicitly discards a dirty form");
        Name().ActivateInputField();
        yield return null;
        Name().text = "Nguyễn An";
        Name().DeactivateInputField();
        Tap(FindButton("Appearance 0 0"));
        Require(app.TryBack() && app.EntryGate, "an appearance-only draft also needs explicit discard");
        Tap(FindButton("Cancel visitor edit"));
        Require(!app.EntryGate && app.view.enabled && actor.transform.position == foot &&
            actor.GetComponentInChildren<VisitorAppearance>() == initial &&
            File.ReadAllText(TestPath) == originalBytes, "cancel preserves avatar, position and file");

        Open();
        Require(app.TryBack() && !app.EntryGate, "Back closes an unchanged edit");
        Open();
        Tap(FindButton("Appearance 1 0"));
        Name().text = "123";
        Tap(FindButton("Enter temple"));
        Require(app.EntryGate && File.ReadAllText(TestPath) == originalBytes, "invalid name preserves saved file");
        Name().ActivateInputField();
        yield return null;
        Name().text = "Mai Anh";
        Name().ProcessEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
        Name().DeactivateInputField();
        Require(app.TryBack() && Name().text == "Mai Anh", "the preserved name can still be saved");
        using (var locked = new FileStream(TestPath + ".tmp", FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            locked.WriteByte(73);
            Tap(FindButton("Enter temple"));
            Require(app.EntryGate && File.ReadAllText(TestPath) == originalBytes &&
                actor.GetComponentInChildren<VisitorAppearance>() == initial && Name().text == "Mai Anh",
                "failed write keeps the edit and original appearance");
        }
        Tap(FindButton("Enter temple"));
        Require(!app.EntryGate && actor.GetComponentInChildren<VisitorAppearance>() == initial &&
            initial.hairstyles.Single(item => item.renderer.gameObject.activeSelf).id == "short",
            "retry saves and reuses the rig for the same body");

        app.OverrideViewport(960, 540, new Rect(18, 14, 924, 512));
        Open();
        Tap(FindButton("Appearance 0 0"));
        Tap(FindButton("Appearance 2 2"));
        Tap(FindButton("Enter temple"));
        Require(!app.EntryGate && app.view.enabled && actor.transform.position == foot &&
            actor.GetComponentsInChildren<VisitorAppearance>(true).Length == 1 &&
            actor.GetComponentInChildren<VisitorAppearance>().bodyId == CharacterProfile.Male,
            "body switch replaces the avatar once in place");
        var store = new CharacterProfileStore(TestPath);
        Require(store.Load(out var edited) == CharacterProfileStatus.Ready &&
            edited.DisplayName == "Mai Anh" && edited.BodyId == CharacterProfile.Male &&
            edited.HairId == "short" && edited.OutfitId == "long-tunic", "updated profile persists exact IDs");
        var editedBytes = File.ReadAllText(TestPath);
        var stale = JsonUtility.FromJson<CharacterProfile>(originalBytes);
        Require(store.Update(stale, stale, out _) == CharacterProfileStatus.Unavailable &&
            File.ReadAllText(TestPath) == editedBytes, "stale edit preserves the newer profile");
        Require(System.Text.RegularExpressions.Regex.Match(originalBytes, "\"createdUtc\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value ==
            System.Text.RegularExpressions.Regex.Match(File.ReadAllText(TestPath), "\"createdUtc\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value,
            "creation timestamp preserved");
        var reload = SceneManager.LoadSceneAsync(0);
        while (!reload.isDone) yield return null;
        yield return null;
        creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
        var restored = creation.app.actor.GetComponentsInChildren<VisitorAppearance>(true).Single();
        Require(restored.bodyId == CharacterProfile.Male &&
            restored.outfits.Single(item => item.renderer.gameObject.activeSelf).id == "long-tunic",
            "edited visitor is restored after scene reload");
        Debug.Log("Visitor edit: cancel, invalid name, locked write, retry, body swap, in-place return, and reload verified.");
    }

    private static IEnumerator ValidateSaveRetry()
    {
        for (int i = 0; i < 12; i++)
            yield return null;
        var creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
        Require(creation && creation.app.EntryGate, "entry waits for a new profile");
        FindButton("Appearance 0 1").onClick.Invoke();
        FindButton("Appearance 1 2").onClick.Invoke();
        FindButton("Appearance 2 1").onClick.Invoke();
        var input = GameObject.Find("Character name").GetComponent<InputField>();
        input.text = "Nguyễn An";
        var submit = FindButton("Enter temple");
        string pending = TestPath + ".tmp";
        using (var locked = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            locked.WriteByte(73);
            submit.onClick.Invoke();
            Require(creation.app.EntryGate && !File.Exists(TestPath) && !input.interactable,
                "failed save keeps entry closed and shows retry");
            if (Environment.GetEnvironmentVariable("VT_PROFILE_EXPECT_RETRY_FIX") == "1")
            {
                Require(!FindButton("Appearance 0 0").interactable &&
                    !FindButton("Appearance 1 0").interactable &&
                    !FindButton("Appearance 2 0").interactable, "retry form preserves the displayed selection");
                submit.onClick.Invoke();
                Require(creation.app.EntryGate && !File.Exists(TestPath) && File.Exists(pending) &&
                    !input.interactable, "retry while still locked preserves the file and keeps Retry active");
            }
        }
        Require(File.ReadAllBytes(pending).SequenceEqual(new byte[] { 73 }), "failed writes leave the locked file intact");
        File.Delete(pending);
        submit.onClick.Invoke();
        if (Environment.GetEnvironmentVariable("VT_PROFILE_EXPECT_RETRY_FIX") != "1")
        {
            Require(creation.app.EntryGate && !File.Exists(TestPath) && input.interactable,
                "baseline Retry only reopens the form");
            Debug.Log("MP4 reproduced: retry did not save the pending character.");
            yield break;
        }
        Require(!creation.app.EntryGate && creation.app.view.enabled && !File.Exists(pending),
            "one Retry saves the character and enters the temple");
        Require(new CharacterProfileStore(TestPath).Load(out var saved) == CharacterProfileStatus.Ready &&
            saved.DisplayName == "Nguyễn An" && saved.BodyId == CharacterProfile.Female &&
            saved.HairId == "tied" && saved.OutfitId == "linen", "retry preserves the submitted character");
        CheckAvatar(creation);
        yield return SceneManager.LoadSceneAsync(0);
        for (int i = 0; i < 14; i++)
            yield return null;
        creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
        Require(creation && !creation.app.EntryGate && creation.app.view.enabled, "saved retry profile reloads");
        CheckAvatar(creation);
        Debug.Log("MP4 retry passed: locked file preserved, one Retry saved the chosen profile, scene reload restored it.");
    }

    private static IEnumerator ValidateCompatibility()
    {
        bool expectFixed = Environment.GetEnvironmentVariable("VT_MP4_PROFILE_FIXED") == "1";
        foreach (var (body, hair, outfit, expectedHair, expectedOutfit, baselineHair, baselineOutfit) in new[]
        {
            (CharacterProfile.Female, "tied", "retired-outfit", "tied", "lay-blue", "short", "lay-blue"),
            (CharacterProfile.Male, "retired-hair", "linen", "short", "linen", "short", "lay-blue"),
            (CharacterProfile.Female, "shoulder", "long-tunic", "shoulder", "long-tunic", "shoulder", "long-tunic")
        })
        {
            Require(CharacterProfile.TryCreate("Nguyễn An", body, hair, outfit, out var profile),
                "synthetic saved options");
            string original = JsonUtility.ToJson(profile, true);
            File.WriteAllText(TestPath, original);
            yield return SceneManager.LoadSceneAsync(0);
            for (int i = 0; i < 12; i++)
                yield return null;

            var creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
            Require(creation && creation.app.view.enabled && !GameObject.Find("MP1 character creation"),
                "saved profile enters MP1Visit");
            var actor = creation.app.actor.GetComponentsInChildren<VisitorAppearance>().Single();
            Require(creation.app.actor.GetComponentsInChildren<VisitorAppearance>(true).Length == 1,
                "saved launch instantiates only the selected visitor");
            string actualHair = actor.hairstyles.Single(item => item.renderer.gameObject.activeSelf).id;
            string actualOutfit = actor.outfits.Single(item => item.renderer.gameObject.activeSelf).id;
            Require(actor.bodyId == body &&
                actualHair == (expectFixed ? expectedHair : baselineHair) &&
                actualOutfit == (expectFixed ? expectedOutfit : baselineOutfit), "resolved saved options");
            Require(File.ReadAllText(TestPath) == original, "stored profile bytes preserved");
            Debug.Log($"MP4 profile {body} {hair}/{outfit} -> {actualHair}/{actualOutfit}; profile unchanged.");
        }
    }

    private static IEnumerator Validate()
    {
        for (int i = 0; i < 12; i++)
            yield return null;
        var creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
        Require(creation && creation.app.Ready, "scene entry component");
        var app = creation.app;
        var origin = app.actor.transform.position;
        bool residencyOnly = Environment.GetEnvironmentVariable("VT_MP1_CREATION_RESIDENCY") is "male" or "female";
        string body = Environment.GetEnvironmentVariable("VT_MP1_CREATION_RESIDENCY") == "male"
            ? CharacterProfile.Male : CharacterProfile.Female;
        Require(!app.view.enabled && !app.Hud.Root.gameObject.activeSelf && !File.Exists(TestPath),
            "fresh install gate");
        Require(app.actor.GetComponentsInChildren<VisitorAppearance>(true).Length == 0,
            "no gameplay avatar during fresh creation");
        var stage = GameObject.Find("Character portrait stage");
        Require(stage && stage.GetComponentsInChildren<VisitorAppearance>(true).Length == 1,
            "new profile instantiates just the visible preview");
        FindButton("Appearance 0 1").onClick.Invoke();
        Require(stage.GetComponentsInChildren<VisitorAppearance>(true).Length == 2 &&
            stage.GetComponentsInChildren<VisitorAppearance>().Single().bodyId == CharacterProfile.Female,
            "other preview is created when selected");
        if (body == CharacterProfile.Male)
            FindButton("Appearance 0 0").onClick.Invoke();
        FindButton("Appearance 1 2").onClick.Invoke();
        FindButton("Appearance 2 1").onClick.Invoke();
        string capture = Environment.GetEnvironmentVariable("VT_MP1_CREATION_CAPTURE");
        if (!string.IsNullOrEmpty(capture) &&
            SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            for (int i = 0; i < 4; i++)
                yield return null;
            CapturePortrait(capture);
        }
        FindButton("Enter temple").onClick.Invoke();
        Require(!File.Exists(TestPath) && !app.view.enabled, "empty name blocked");
        Require(app.actor.GetComponentsInChildren<VisitorAppearance>(true).Length == 0,
            "invalid submission does not create a gameplay avatar");
        Require((app.actor.transform.position - origin).sqrMagnitude < .00001f, "movement held during creation");

        var name = GameObject.Find("Character name").GetComponent<InputField>();
        name.text = "Nguyễn An";
        FindButton("Enter temple").onClick.Invoke();
        Require(app.view.enabled && app.Hud.Root.gameObject.activeSelf &&
            !GameObject.Find("MP1 character creation"), "enter scene");
        Require(new CharacterProfileStore(TestPath).Load(out var profile) == CharacterProfileStatus.Ready &&
            profile.DisplayName == "Nguyễn An" && profile.BodyId == body &&
            profile.HairId == "tied" && profile.OutfitId == "linen", "persist selected profile");
        Require(app.actor.GetComponentsInChildren<VisitorAppearance>(true).Length == 1 &&
            !GameObject.Find("Character portrait stage"), "only the confirmed gameplay avatar remains active in scene");
        CheckAvatar(creation, body);
        Require(app.Hud.Texts.All(text => text.text != profile.DisplayName), "profile name stays out of the HUD");
        if (residencyOnly)
        {
            var firstView = ValidateMovementAndView(creation, false);
            while (firstView.MoveNext()) yield return firstView.Current;
        }

        yield return SceneManager.LoadSceneAsync(0);
        for (int i = 0; i < 14; i++)
            yield return null;
        creation = UnityEngine.Object.FindAnyObjectByType<CharacterCreation>();
        Require(creation && creation.app.view.enabled && !GameObject.Find("MP1 character creation"),
            "reopen skips creation");
        Require(creation.app.actor.GetComponentsInChildren<VisitorAppearance>(true).Length == 1,
            "reopen loads a single visitor");
        CheckAvatar(creation, body);
        var movement = ValidateMovementAndView(creation, !residencyOnly);
        while (movement.MoveNext())
            yield return movement.Current;
        Debug.Log("MP1 entry validation passed: preview on selection, create, enter, scene reload with one visitor, restore.");
    }

    private static void CapturePortrait(string path)
    {
        var target = GameObject.Find("Portrait camera").GetComponent<Camera>().targetTexture;
        Require(target && target.IsCreated(), "portrait render target");
        var previous = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            var pixels = image.GetPixels32();
            Color32 corner = pixels[0];
            Require(pixels.Count(pixel => Mathf.Abs(pixel.r - corner.r) + Mathf.Abs(pixel.g - corner.g) +
                Mathf.Abs(pixel.b - corner.b) > 22) > 500, "rendered visitor in portrait");
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.Destroy(image);
        }
    }

    private static IEnumerator ValidateMovementAndView(CharacterCreation creation, bool walkStairs = true)
    {
        var app = creation.app;
        app.TestMode = true;
        var actor = app.actor;
        var appearance = actor.GetComponentsInChildren<VisitorAppearance>().Single();
        var activeSkin = appearance.GetComponentsInChildren<SkinnedMeshRenderer>();
        Require(activeSkin.Length == 3 && activeSkin.All(mesh =>
            mesh.sharedMaterials.All(material => material && material.shader)), "visible avatar materials");

        int screen = Mathf.Min(app.Width, app.Height);
        app.Follow.Pinch(screen * 4, screen);
        double deadline = Time.realtimeSinceStartupAsDouble + 4;
        while (!app.Follow.AvatarHidden && Time.realtimeSinceStartupAsDouble < deadline)
            yield return null;
        Require(app.Follow.AvatarHidden && activeSkin.All(mesh => mesh.forceRenderingOff), "near camera hides avatar");
        app.Follow.Pinch(-screen * 4, screen);
        deadline = Time.realtimeSinceStartupAsDouble + 4;
        while (app.Follow.AvatarHidden && Time.realtimeSinceStartupAsDouble < deadline)
            yield return null;
        Require(!app.Follow.AvatarHidden && activeSkin.All(mesh => !mesh.forceRenderingOff),
            "zoom out restores avatar");
        if (!walkStairs)
        {
            Debug.Log("MP1 avatar residency: camera hides and restores the single runtime avatar.");
            yield break;
        }

        var stairs = actor.GetComponent<R32Stairs>();
        Require(stairs && stairs.method == R32Stairs.Method.Proxy && stairs.proxy.enabled, "approved stair proxy");
        var stair = stairs.proxy.bounds;
        actor.enabled = false;
        actor.transform.position = new Vector3(0, stair.min.y + .05f, stair.min.z - 1.3f);
        actor.enabled = true;
        stairs.Select(stairs.method);
        Physics.SyncTransforms();
        var animator = appearance.GetComponent<Animator>();
        int up = Animator.StringToHash("Stair Ascend");
        int down = Animator.StringToHash("Stair Descend");
        bool ascending = false, descending = false;
        deadline = Time.realtimeSinceStartupAsDouble + 18;
        app.Router.Value = Vector2.up;
        while (actor.transform.position.z < stair.max.z + .6f && Time.realtimeSinceStartupAsDouble < deadline)
        {
            ascending |= InState(animator, up);
            yield return null;
        }
        Require(actor.transform.position.y > stair.max.y - .3f && ascending, "ascent with stair animation");
        deadline = Time.realtimeSinceStartupAsDouble + 18;
        app.Router.Value = Vector2.down;
        while (actor.transform.position.z > stair.min.z - 1f && Time.realtimeSinceStartupAsDouble < deadline)
        {
            descending |= InState(animator, down);
            yield return null;
        }
        app.Router.Value = Vector2.zero;
        Require(actor.transform.position.y < stair.min.y + .3f && descending, "descent with stair animation");
        Debug.Log("MP1 movement validation passed: avatar hides and returns on zoom, original stair proxy and stair states.");
    }

    private static bool InState(Animator animator, int hash)
    {
        return animator.GetCurrentAnimatorStateInfo(0).shortNameHash == hash ||
            (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == hash);
    }

    private static void CheckAvatar(CharacterCreation creation, string body = CharacterProfile.Female)
    {
        var appearance = creation.app.actor.GetComponentsInChildren<VisitorAppearance>().Single();
        Require(appearance.bodyId == body &&
            appearance.hairstyles.Single(item => item.renderer.gameObject.activeSelf).id == "tied" &&
            appearance.outfits.Single(item => item.renderer.gameObject.activeSelf).id == "linen" &&
            appearance.GetComponent<VisitorLocomotion>(), "runtime avatar matches profile");
        Require(!creation.app.actor.transform.Find("Original capsule visual") ||
            creation.app.actor.transform.Find("Original capsule visual")
                .GetComponentsInChildren<Renderer>(true).All(renderer => !renderer.enabled), "capsule hidden");
    }

    private static Button FindButton(string label)
    {
        return GameObject.Find(label).GetComponent<Button>();
    }

    private static void Require(bool condition, string label)
    {
        if (!condition)
            throw new InvalidOperationException("MP1 entry validation failed: " + label);
    }

    private static void Exit(int code)
    {
        SessionState.EraseBool(Session);
        SessionState.EraseBool(CompatibilitySession);
        SessionState.EraseBool(SaveRetrySession);
        SessionState.EraseBool(EditSession);
        File.Delete(TestPath);
        EditorApplication.Exit(code);
    }
}
