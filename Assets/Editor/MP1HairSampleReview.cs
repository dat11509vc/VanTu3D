using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VanTu.MP1;
using VanTu.UX00R02B;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class MP1HairSampleReview
{
    internal const string Folder = "Assets/GableApproach/Visitors/HairSampleReview/";
    private const string Baseline = "Assets/GableApproach/Visitors/R04Production/R04Visitor_";
    private const string Scratch = ".utmp/mp1-production/visitor-finish/";
    private const string Key = "MP1HairSampleReview";
    private static IEnumerator review;
    private static int frame = -1;
    private static double deadline;
    private static UXApp app;
    private static Animator animator;
    private static RenderTexture target;
    private static bool initialized;

    [Serializable]
    private class MaterialSet { public MaterialSpec[] items; }

    [Serializable]
    private class MaterialSpec
    {
        public string id, name;
        public float[] color;
        public bool texture, cutout;
        public float roughness;
    }

    static MP1HairSampleReview()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    public static void Build()
    {
        AssetDatabase.Refresh();
        var materials = JsonUtility.FromJson<MaterialSet>("{\"items\":" + File.ReadAllText(Folder + "materials.json") + "}").items;
        var projectMaterials = materials.ToDictionary(spec => spec.id, BuildMaterial);
        foreach (string body in new[] { CharacterProfile.Male, CharacterProfile.Female })
        {
            var modelPath = Folder + body + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.optimizeGameObjects = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            var desc = importer.humanDescription;
            var legacy = (ModelImporter)AssetImporter.GetAtPath(Baseline + body + ".fbx");
            desc.human = legacy.humanDescription.human;
            desc.hasTranslationDoF = false;
            importer.humanDescription = desc;
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().Single();
            if (!avatar.isHuman || !avatar.isValid) throw new InvalidOperationException(body + " Humanoid mapping failed.");
            var actor = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                actor.name = "HairSample visitor " + body;
                var animator = actor.GetComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Baseline + body + ".overrideController");
                if (!animator.runtimeAnimatorController || animator.runtimeAnimatorController.animationClips.Length < 12)
                    throw new InvalidOperationException("Missing MP1 motion library.");
                animator.applyRootMotion = false;
                var skins = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
                if (skins.Length != 3 || skins.Any(s => s.bones.Length == 0 || !s.rootBone || !s.sharedMesh))
                    throw new InvalidOperationException("Unbound HairSample mesh.");
                foreach (var skin in skins)
                {
                    skin.sharedMaterials = skin.sharedMaterials.Select(slot => projectMaterials[slot.name]).ToArray();
                    if (skin.sharedMesh.boneWeights.Any(weight => Mathf.Abs(weight.weight0 + weight.weight1 + weight.weight2 + weight.weight3 - 1) > .001f))
                        throw new InvalidOperationException("Unweighted HairSample vertex.");
                }
                var appearance = actor.AddComponent<VisitorAppearance>();
                appearance.bodyId = body;
                // There is one approved look per body for this Editor review.
                appearance.hairstyles = Options(skins.Single(x => x.name.StartsWith("Hair_", StringComparison.Ordinal)), "short", "shoulder", "tied");
                appearance.outfits = Options(skins.Single(x => x.name.StartsWith("Body_", StringComparison.Ordinal)), "lay-blue", "linen", "long-tunic");
                var prefabPath = Folder + body + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(actor, prefabPath, out bool success);
                if (!success) throw new InvalidOperationException("Cannot save " + prefabPath);
                Debug.Log($"HAIRSAMPLE {body} Humanoid {skins.Sum(s=>s.sharedMesh.vertexCount)} vertices, {skins.Sum(s=>s.sharedMesh.triangles.Length/3)} triangles.");
            }
            finally { Object.DestroyImmediate(actor); }
        }
        AssetDatabase.SaveAssets();
    }

    private static VisitorAppearance.Option[] Options(Renderer renderer, params string[] ids) =>
        ids.Select(id => new VisitorAppearance.Option { id = id, renderer = renderer }).ToArray();

    private static Material BuildMaterial(MaterialSpec spec)
    {
        string path = Folder + spec.id + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        // The export metadata holds Blender's linear reflectance.
        var c = new Color(spec.color[0], spec.color[1], spec.color[2], 1);
        m.SetColor("_BaseColor", c.gamma);
        m.SetFloat("_Smoothness", 1 - spec.roughness);
        m.SetFloat("_SpecularHighlights", spec.texture ? 0 : 1);
        if (!spec.texture) m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        if (spec.texture)
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + spec.id + ".png"));
        if (spec.cutout)
        {
            m.SetFloat("_Cull", 0);
            m.SetFloat("_AlphaClip", 1);
            m.SetFloat("_Cutoff", .34f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    [MenuItem("Vân Tự/Editor Preview/HairSample Nam")]
    private static void PlayMale() => Begin(CharacterProfile.Male, false);

    [MenuItem("Vân Tự/Editor Preview/HairSample Nữ")]
    private static void PlayFemale() => Begin(CharacterProfile.Female, false);

    public static void CaptureMale() => Begin(CharacterProfile.Male, true);
    public static void CaptureFemale() => Begin(CharacterProfile.Female, true);

    private static void Begin(string body, bool capture)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string profile = Path.GetFullPath(Scratch + "hairsample-unity-" + body + "-profile.json");
        if (!CharacterProfile.TryCreate(body == CharacterProfile.Male ? "Khách Nam" : "Khách Nữ", body,
                body == CharacterProfile.Male ? "short" : "tied", "lay-blue", out var p))
            throw new InvalidOperationException("Cannot create an isolated reviewer profile.");
        File.WriteAllText(profile, JsonUtility.ToJson(p));
        Environment.SetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH",profile);
        Environment.SetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH",profile+".journey");
        Environment.SetEnvironmentVariable("VT_MP1_HAIRSAMPLE_PREVIEW","1");
        SessionState.SetString(Key, body);
        SessionState.SetBool(Key + ".capture", capture);
        EditorSceneManager.OpenScene(MP1VisitorAssets.Visit);
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode || SessionState.GetString(Key,"").Length == 0) return;
        ClearReview();
    }

    private static void ClearReview()
    {
        SessionState.EraseString(Key);
        SessionState.EraseBool(Key + ".capture");
        Environment.SetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH", null);
        Environment.SetEnvironmentVariable("VT_MP1_JOURNEY_TEST_PATH", null);
        Environment.SetEnvironmentVariable("VT_MP1_HAIRSAMPLE_PREVIEW", null);
        review = null;
        initialized = false;
    }

    private static void Tick()
    {
        string body = SessionState.GetString(Key,"");
        if (!Application.isPlaying || body.Length==0 || frame==Time.frameCount) return;
        frame=Time.frameCount;
        try
        {
            if (!initialized)
            {
                app = Object.FindAnyObjectByType<UXApp>();
                if (!app || !app.Ready || app.EntryGate) return;
                var visitor = app.actor.GetComponentInChildren<VisitorLocomotion>();
                if (!visitor) return;
                animator = visitor.GetComponent<Animator>();
                string avatarPath = animator ? AssetDatabase.GetAssetPath(animator.avatar) : "";
                if (!animator || !animator.isHuman || avatarPath != Folder + body + ".fbx")
                    throw new InvalidOperationException($"Actual MP1 player did not load HairSample {body}: {avatarPath}.");
                // Keep preferences and audio changes in the owned Editor fixture.
                string profile = Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");
                app.Store = new SettingsStore(profile+".settings");
                initialized = true;
                if (!SessionState.GetBool(Key + ".capture", false)) return;
                deadline = EditorApplication.timeSinceStartup + 65;
                review = Review(body);
            }
            if (review == null) return;
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("HairSample review timed out.");
            if (!review.MoveNext()) Finish(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Finish(8);
        }
    }

    private static void Finish(int exitCode)
    {
        if (app) app.view.targetTexture = null;
        if (target) RenderTexture.ReleaseTemporary(target);
        if (Application.isBatchMode)
        {
            ClearReview();
            EditorApplication.Exit(exitCode);
        }
        else EditorApplication.ExitPlaymode();
    }

    private static IEnumerator Review(string body)
    {
        const int width=1280, height=720;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        app.TestMode=true;
        var prefs=app.Prefs;
        app.Prefs=new Preferences { locale="vi", movementSpeed=3.2f, hud=prefs.hud };
        app.OverrideViewport(width,height,new Rect(0,0,width,height));
        target=RenderTexture.GetTemporary(width,height,24);
        app.view.targetTexture=target;
        // Start on the open processional approach, with enough lateral room to turn.
        app.actor.enabled=false;
        app.actor.transform.SetPositionAndRotation(new Vector3(0,.08f,-102),Quaternion.Euler(0,180,0));
        app.actor.enabled=true;
        Physics.SyncTransforms();
        app.Follow.ActivityDistance=2.74f;
        app.Follow.ActivityOffset=new Vector3(0,-.25f,0);
        app.Follow.Pitch=8;
        app.Follow.Yaw=28;

        IEnumerator wait=Wait(.85f);
        while(wait.MoveNext()) yield return null;
        var entry = app.actor.transform.position;

        var center = new Vector2(app.MoveRegion.xMin + app.MoveRegion.width*.45f, app.Usable.yMin+app.Usable.height*.26f);
        const int finger=135;
        app.Router.Begin(finger,center);
        if(app.Router.Role(finger)!=PointerRole.Move) throw new InvalidOperationException("Gameplay joystick not engaged.");

        // Translate through the same joystick router and LocalMotor as MP1 play.
        IEnumerator move=DriveFrames(body,"walk",Vector3.back,center,finger,1.25f,0);
        while(move.MoveNext()) yield return null;
        if(Vector3.Distance(entry,app.actor.transform.position)<2.2f || app.Motor.Velocity.magnitude<2.4f)
            throw new InvalidOperationException("Walking did not move the player.");
        app.Prefs.movementSpeed=6.4f;
        app.Follow.Yaw=-32;
        move=DriveFrames(body,"run",Vector3.back,center,finger,1.25f,10);
        while(move.MoveNext()) yield return null;
        if(app.Motor.Velocity.magnitude<5.7f)
            throw new InvalidOperationException("Running did not reach the run speed.");
        float before=app.actor.transform.eulerAngles.y;
        app.Follow.Yaw=42;
        move=DriveFrames(body,"turn",Vector3.right,center,finger,1.18f,20);
        while(move.MoveNext()) yield return null;
        if(Mathf.Abs(Mathf.DeltaAngle(before,app.actor.transform.eulerAngles.y))<75)
            throw new InvalidOperationException("Actor did not change heading.");
        app.Router.End(finger,center,true);
        wait=Wait(.35f);
        while(wait.MoveNext()) yield return null;
        Debug.Log($"HAIRSAMPLE MOTION OK {body} distance from start {Vector3.Distance(entry,app.actor.transform.position):F2} m and heading {app.actor.transform.eulerAngles.y:F1}.");
    }

    private static IEnumerator Wait(float duration)
    {
        float end=Time.unscaledTime+duration;
        while(Time.unscaledTime<end) yield return null;
    }

    private static IEnumerator DriveFrames(string body,string tag,Vector3 direction,Vector2 center,int finger,float duration,int index)
    {
        float start=Time.unscaledTime, next=start+.1f;
        var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try
        {
            while(Time.unscaledTime<start+duration)
            {
                Vector3 local=Quaternion.Euler(0,-app.Follow.ViewYaw,0)*direction;
                app.Router.Drag(finger,center+new Vector2(local.x,local.z)*app.Router.Radius);
                app.Router.Flush();
                yield return null;
                if(Time.unscaledTime<next) continue;
                next=Time.unscaledTime+.13f;
                var old=RenderTexture.active;
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                RenderTexture.active=old;
                image.Apply(false);
                File.WriteAllBytes(Scratch+$"hairsample-unity-{body}-{index++:00}-{tag}.jpg",image.EncodeToJPG(89));
            }
            Debug.Log($"HAIRSAMPLE {body} {tag} speed={app.Motor.Velocity.magnitude:F2}, heading={app.actor.transform.eulerAngles.y:F1}, camera={app.Follow.ActualDistance:F2}.");
        }
        finally { Object.Destroy(image); }
    }
}
