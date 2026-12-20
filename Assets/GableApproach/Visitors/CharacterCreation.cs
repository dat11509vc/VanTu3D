using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VanTu.UX00R02B;

namespace VanTu.MP1
{
    [DefaultExecutionOrder(-150)]
    public sealed class CharacterCreation : MonoBehaviour
    {
        public UXApp app;
        public VisitorAppearance male;
        public VisitorAppearance female;

        private readonly VisitorAppearance[] previews = new VisitorAppearance[2];
        private Renderer[] capsuleRenderers;
        private CharacterProfileStore store;
        private CharacterCreationView ui;
        private GameObject stage;
        private RenderTexture portrait;
        private Camera portraitCamera;
        private int body, hair, outfit;
        private CharacterProfileStatus status;
        private CharacterProfile startupProfile;
        private CharacterProfile pendingSave;
        private CharacterProfile activeProfile;
        private VisitorAppearance activeVisitor;
        private bool editing;
        private Vector3Int initialEditSelection;
        private float previewYaw = 165;

        private VisitorAppearance Selected => body == 0 ? male : female;

        private void Awake()
        {
            store = new CharacterProfileStore();
#if UNITY_EDITOR
            string isolated = System.Environment.GetEnvironmentVariable("VT_MP1_CREATION_TEST_PATH");
            if (!string.IsNullOrEmpty(isolated))
                store = new CharacterProfileStore(isolated);
            if (!string.IsNullOrEmpty(isolated) &&
                System.Environment.GetEnvironmentVariable("VT_MP1_HAIRSAMPLE_PREVIEW") == "1")
            {
                const string folder = "Assets/GableApproach/Visitors/HairSampleReview/";
                male = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(folder + "male.prefab").GetComponent<VisitorAppearance>();
                female = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(folder + "female.prefab").GetComponent<VisitorAppearance>();
            }
#endif
            status = store.Load(out startupProfile);
            capsuleRenderers = app.actor.GetComponentsInChildren<Renderer>(true);
        }

        private static int BodyIndex(CharacterProfile profile) => profile.BodyId == CharacterProfile.Female ? 1 : 0;

        private VisitorAppearance InstantiateVisitor(int index, Transform parent) =>
            Instantiate(index == 0 ? male : female, parent, false);

        private void Start()
        {
            ApplyProfileStatus(startupProfile);
            startupProfile = null;
        }

        private void ReadProfile()
        {
            status = store.Load(out var profile);
            ApplyProfileStatus(profile);
        }

        private void ApplyProfileStatus(CharacterProfile profile)
        {
            if (status == CharacterProfileStatus.Ready)
            {
                Enter(profile);
                return;
            }

            if (ui == null)
            {
                app.SetEntryGate(true);
                app.view.enabled = false;
                CreatePreview();
                ui = new CharacterCreationView(app, portrait, Select, RotatePreview, Confirm);
            }
            UpdateSelection();
        }

        public bool CanEdit => activeProfile != null;

        public void OpenEditor()
        {
            if (!CanEdit || ui != null || !app.SettingsOpen || app.ActivityOpen || app.ExplorationOpen)
                return;
            editing = true;
            status = CharacterProfileStatus.Ready;
            body = BodyIndex(activeProfile);
            hair = OptionIndex(Selected.hairstyles, activeProfile.HairId);
            outfit = OptionIndex(Selected.outfits, activeProfile.OutfitId);
            initialEditSelection = new Vector3Int(body, hair, outfit);
            app.SetEntryGate(true);
            app.CloseSettings();
            app.view.enabled = false;
            CreatePreview();
            ui = new CharacterCreationView(app, portrait, Select, RotatePreview, Confirm, CancelEdit);
            ui.SetName(activeProfile.DisplayName);
            UpdateSelection();
        }

        private static int OptionIndex(VisitorAppearance.Option[] options, string id) =>
            Mathf.Max(0, System.Array.FindIndex(options, option => option.id == id));

        private void CancelEdit()
        {
            editing = false;
            ClosePreview();
        }

        public bool TryBack()
        {
            if (ui == null) return false;
            if (ui.DismissNameInput()) return true;
            if (!editing) return false;
            if (ui.DisplayName != activeProfile.DisplayName ||
                new Vector3Int(body, hair, outfit) != initialEditSelection)
            {
                ui.ShowUnsavedBack();
                return true;
            }
            CancelEdit();
            return true;
        }

        private void ClosePreview()
        {
            DisposePreview();
            app.view.enabled = true;
            app.SetEntryGate(false);
        }

        private void Update()
        {
            ui?.Layout(app.Safe, app.Width, app.Height);
            if (portraitCamera && !portrait.IsCreated()) portraitCamera.enabled = true;
        }

        private void Select(int field, int index)
        {
            switch (field)
            {
                case 0: body = index; break;
                case 1: hair = index; break;
                case 2: outfit = index; break;
            }
            UpdateSelection();
        }

        private void UpdateSelection()
        {
            if (!previews[body])
            {
                var model = previews[body] = InstantiateVisitor(body, stage.transform);
                foreach (var item in model.GetComponentsInChildren<Transform>(true))
                    item.gameObject.layer = PortraitLayer;
            }
            for (int i = 0; i < previews.Length; i++)
                if (previews[i]) previews[i].gameObject.SetActive(i == body);
            previews[body].Apply(Selected.hairstyles[hair].id, Selected.outfits[outfit].id);
            previews[body].transform.localRotation = Quaternion.Euler(0, previewYaw, 0);
            portraitCamera.enabled = true;
            ui.Refresh(body, hair, outfit, status);
        }

        private void RotatePreview(float horizontalDrag)
        {
            previewYaw += horizontalDrag * .4f;
            previews[body].transform.localRotation = Quaternion.Euler(0, previewYaw, 0);
            portraitCamera.enabled = true;
        }

        private void Confirm(string displayName)
        {
            if (editing)
            {
                if (!activeProfile.TryEdit(displayName, Selected.bodyId, Selected.hairstyles[hair].id,
                    Selected.outfits[outfit].id, out var edited))
                {
                    ui.ShowInvalidName();
                    return;
                }
                if (store.Update(activeProfile, edited, out var saved) != CharacterProfileStatus.Ready)
                {
                    ui.ShowEditSaveFailure();
                    return;
                }
                editing = false;
                Enter(saved);
                return;
            }
            if (status == CharacterProfileStatus.UnsupportedVersion)
            {
                Enter(null);
                return;
            }
            if (status == CharacterProfileStatus.Unavailable)
            {
                if (pendingSave == null)
                    ReadProfile();
                else
                    SaveProfile(pendingSave);
                return;
            }

            if (!CharacterProfile.TryCreate(displayName, Selected.bodyId, Selected.hairstyles[hair].id,
                Selected.outfits[outfit].id, out var pending))
            {
                ui.ShowInvalidName();
                return;
            }

            SaveProfile(pending);
        }

        private void SaveProfile(CharacterProfile pending)
        {
            status = store.LoadOrCreate(pending, out var saved);
            pendingSave = status == CharacterProfileStatus.Unavailable ? pending : null;
            if (status == CharacterProfileStatus.Ready)
                Enter(saved);
            else
                UpdateSelection();
        }

        private void Enter(CharacterProfile profile)
        {
            if (profile != null)
                body = BodyIndex(profile);
            bool sameBody = activeVisitor && activeVisitor.bodyId == Selected.bodyId;
            if (activeVisitor && !sameBody)
            {
                activeVisitor.gameObject.SetActive(false);
                activeVisitor.transform.SetParent(null, false);
                Destroy(activeVisitor.gameObject);
            }
            var actor = sameBody ? activeVisitor : InstantiateVisitor(body, app.actor.transform);
            if (profile == null)
                actor.Apply(actor.hairstyles[hair].id, actor.outfits[outfit].id);
            else
                actor.RestoreSavedOptions(profile.HairId, profile.OutfitId);
            foreach (var renderer in capsuleRenderers)
                renderer.enabled = false;
            actor.gameObject.SetActive(true);
            if (!sameBody)
                actor.gameObject.AddComponent<VisitorLocomotion>().Bind(app);
            activeVisitor = actor;
            activeProfile = profile;
            app.Follow.RefreshAvatarRenderers();
            if (app.view.TryGetComponent<SiteCameraClearance>(out var clearance))
                clearance.RefreshAvatarRenderers();

            if (ui != null)
                ClosePreview();
        }

        private const int PortraitLayer = 30;

        private void CreatePreview()
        {
            stage = new GameObject("Character portrait stage");
            stage.transform.position = new Vector3(0, -1024, 0);

            portrait = new RenderTexture(768, 768, 16, RenderTextureFormat.ARGB32)
            {
                name = "Character portrait",
                antiAliasing = 1,
                useMipMap = false
            };
            var cameraObject = new GameObject("Portrait camera", typeof(Camera));
            cameraObject.transform.SetParent(stage.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, .93f, -4);
            var camera = portraitCamera = cameraObject.GetComponent<Camera>();
            camera.cullingMask = 1 << PortraitLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.15f, .19f, .16f);
            camera.orthographic = true;
            camera.orthographicSize = .98f;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 8;
            camera.targetTexture = portrait;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.GetUniversalAdditionalCameraData().renderShadows = false;
            RenderPipelineManager.endCameraRendering += FinishPortrait;
            AddPortraitLight("Portrait key", new Vector3(-1.45f, 2.35f, -2.65f), new Color(1f, .96f, .92f), 3.1f);
            AddPortraitLight("Portrait fill", new Vector3(1.65f, 1.18f, -2.4f), new Color(.93f, .96f, 1f), 2.1f);
            AddPortraitLight("Portrait rim", new Vector3(.95f, 2.15f, .75f), new Color(.94f, .97f, 1f), 1.15f);
        }

        private void AddPortraitLight(string title, Vector3 position, Color color, float intensity)
        {
            var source = new GameObject(title, typeof(Light));
            source.transform.SetParent(stage.transform, false);
            source.transform.localPosition = position;
            var light = source.GetComponent<Light>();
            light.type = LightType.Point;
            light.range = 7;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << PortraitLayer;
        }

        private void FinishPortrait(ScriptableRenderContext context, Camera camera)
        {
            if (camera == portraitCamera) portraitCamera.enabled = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused && portraitCamera) portraitCamera.enabled = true;
        }

        private void DisposePreview()
        {
            RenderPipelineManager.endCameraRendering -= FinishPortrait;
            portraitCamera = null;
            ui?.Dispose();
            ui = null;
            if (stage)
            {
                stage.SetActive(false);
                Destroy(stage);
                stage = null;
            }
            System.Array.Clear(previews, 0, previews.Length);
            if (portrait)
            {
                portrait.Release();
                Destroy(portrait);
                portrait = null;
            }
        }

        private void OnDestroy()
        {
            if (ui != null)
                DisposePreview();
        }
    }
}
