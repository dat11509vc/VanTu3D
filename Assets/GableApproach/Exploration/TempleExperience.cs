using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VanTu.UX00R02B;

namespace VanTu.MP1
{
    public sealed class TempleExperience : MonoBehaviour
    {
        public UXApp app;
        public enum Activity { None, Seated, Quiet, Viewing, Salute, Bow, Flower, Departure, Rising, ApproachingSeat }

        [Serializable]
        public sealed class Spot
        {
            public string id;
            public Transform anchor;
            public BoxCollider seat;
            public Vector3 approach;
            public float radius, height, pitch;
            public float viewDistance, viewLift;
            public string[] label;
            public bool faceView;
            public bool standSalute, clearView;
            public bool holdSalute;
            public Transform flowerRest;
            public Transform flowerGrip;
        }

        public GameObject offeringFlower;
        public bool HasProductionSanctuary => offeringFlower;
        public Spot[] spots = Array.Empty<Spot>();
        public string ActiveSpotId => activeSpot?.id;
        public Activity Current { get; private set; }
        public Button Primary { get; private set; }
        public Button Secondary { get; private set; }

        private Canvas canvas;
        private RectTransform panel;
        private GameObject lookSurface;
        private Text lookHint;
        private int? lookPointer;
        private bool lookedAround;
        private Vector2 viewOffset;
        private float viewYaw, viewPitch;
        private Text primaryLabel, secondaryLabel;
        private VisitorLocomotion visitor;
        private bool ceremonyStarted;
        private float approachDeadline;
        private bool saluteEnding;
        private Transform carriedFlower, placedFlower;
        private Vector3 flowerReleasePosition;
        private Quaternion flowerReleaseRotation;
        private float flowerReleasedAt = -1;
        private float previousYaw, previousPitch;
        private Spot activeSpot, lastOffer;
        private Activity lastActivity;
        private int lastLayout = -1, cameraLayout = -1;
        private string lastLocale;
        internal static readonly Vector3 VisitEntrance = new(0, .025f, 4 - 148);
        internal static bool AtVisitEntrance(Vector3 foot) =>
            (foot - VisitEntrance).sqrMagnitude < 2.5f * 2.5f;
        private bool visitedCourtyard, lastDeparture;

        private bool IsCeremony => Current == Activity.Salute || Current == Activity.Bow || Current == Activity.Flower;
        private bool CanLook => Current == Activity.Quiet || Current == Activity.Viewing;

        private bool Available => app && app.Ready && !app.EntryGate && !app.SettingsOpen && !app.ExplorationOpen;
        private bool CanDepart => Available && app.Prefs.hud && !app.Observe && visitedCourtyard &&
            AtVisitEntrance(app.actor.transform.position);

        private Spot Nearby(bool fromInformation = false)
        {
            if (!app || !app.Ready || app.EntryGate || app.SettingsOpen || Current != Activity.None ||
                app.ExplorationOpen != fromInformation || !app.Prefs.hud || app.Observe) return null;
            Vector3 foot = app.actor.transform.position;
            Spot nearest = null;
            float best = float.PositiveInfinity;
            foreach (var spot in spots)
            {
                if (!spot.anchor || spot.seat && (!spot.seat.enabled || !spot.seat.gameObject.activeInHierarchy)) continue;
                Vector3 delta = foot - spot.approach;
                float distance = delta.x * delta.x + delta.z * delta.z;
                if (distance >= best || distance >= spot.radius * spot.radius || Mathf.Abs(delta.y) >= spot.height)
                    continue;
                if (spot.seat && Vector3.Dot(foot - spot.anchor.position, spot.anchor.forward) < .28f)
                    continue;
                if (spot.faceView && Vector3.Dot(delta, spot.anchor.forward) > (spot.flowerRest ? .14f : .45f))
                    continue;
                if (spot.flowerRest && (!offeringFlower || !spot.flowerGrip)) continue;
                if (!ApproachClear(spot)) continue;
                nearest = spot;
                best = distance;
            }
            return nearest;
        }

        internal Spot InformationActivity(string place)
        {
            var spot = Nearby(fromInformation: true);
            return place switch
            {
                "lotus" when spot?.id == "lotus-view" => spot,
                "sanctuary-practice" when spot?.id is "sanctuary-salute" or "sanctuary-view" or "sanctuary-flower" => spot,
                _ => null
            };
        }

        internal void BeginFromInformation(Spot spot)
        {
            if (spot != null && Nearby() == spot) Begin(spot);
        }

        private bool ApproachClear(Spot spot)
        {
            var start = app.actor.transform.position + Vector3.up * .75f;
            var end = spot.approach + Vector3.up * .75f;
            if (Physics.Linecast(start, end, 1 << 10, QueryTriggerInteraction.Ignore)) return false;
            return !spot.seat || !Physics.Linecast(end, spot.anchor.position + Vector3.up * .34f,
                1 << 10, QueryTriggerInteraction.Ignore);
        }

        private void Start()
        {
            var root = new GameObject("Temple activity controls", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = app.view;
            canvas.planeDistance = .25f;
            canvas.sortingOrder = 70;
            panel = root.GetComponent<RectTransform>();
            lookSurface = new GameObject("Observation drag surface", typeof(RectTransform), typeof(Image), typeof(EventTrigger));
            var lookRect = (RectTransform)lookSurface.transform;
            lookRect.SetParent(panel, false);
            lookRect.anchorMin = Vector2.zero;
            lookRect.anchorMax = Vector2.one;
            lookRect.offsetMin = lookRect.offsetMax = Vector2.zero;
            lookSurface.GetComponent<Image>().color = Color.clear;
            var triggers = lookSurface.GetComponent<EventTrigger>().triggers;
            void Listen(EventTriggerType type, Action<PointerEventData> callback)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(data => callback((PointerEventData)data));
                triggers.Add(entry);
            }
            Listen(EventTriggerType.PointerDown, data =>
            {
                if (CanLook && data.button == PointerEventData.InputButton.Left)
                    lookPointer ??= data.pointerId;
            });
            Listen(EventTriggerType.Drag, data =>
            {
                if (lookPointer == data.pointerId)
                    LookAround(data.delta);
            });
            Listen(EventTriggerType.PointerUp, data =>
            {
                if (lookPointer == data.pointerId)
                    lookPointer = null;
            });
            var hint = new GameObject("Observation hint", typeof(RectTransform), typeof(Text));
            hint.transform.SetParent(lookRect, false);
            lookHint = hint.GetComponent<Text>();
            lookHint.font = app.UIFont;
            lookHint.color = UITheme.Ink;
            lookHint.alignment = TextAnchor.MiddleCenter;
            lookHint.raycastTarget = false;
            hint.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .8f);
            lookSurface.SetActive(false);
            Primary = MakeButton("Activity action", PrimaryAction, out primaryLabel);
            Secondary = MakeButton("Activity secondary", SecondaryAction, out secondaryLabel);
            Refresh();
        }

        private Button MakeButton(string label, UnityEngine.Events.UnityAction action, out Text caption)
        {
            var node = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            node.transform.SetParent(panel, false);
            var image = node.GetComponent<Image>();
            image.color = UITheme.Glass;
            image.sprite = UITheme.RoundSprite();
            image.type = Image.Type.Sliced;
            var button = node.GetComponent<Button>();
            button.onClick.AddListener(action);
            var textNode = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textNode.transform.SetParent(node.transform, false);
            caption = textNode.GetComponent<Text>();
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = Vector2.zero;
            caption.rectTransform.offsetMax = Vector2.zero;
            caption.font = app.UIFont;
            caption.color = UITheme.Ink;
            caption.alignment = TextAnchor.MiddleCenter;
            caption.raycastTarget = false;
            return button;
        }

        private string T(string vi, string en, string zh) =>
            app.Prefs.locale == "en" ? en : app.Prefs.locale == "zh-Hans" ? zh : vi;

        private void Refresh()
        {
            if (!canvas || !app.Ready) return;
            var offer = Current == Activity.None ? Nearby() : null;
            bool departure = Current == Activity.Departure ||
                Current == Activity.None && offer == null && CanDepart;
            if (lastOffer == offer && lastActivity == Current && lastLayout == app.LayoutGeneration &&
                lastLocale == app.Prefs.locale && lastDeparture == departure) return;
            lastOffer = offer;
            lastActivity = Current;
            lastLayout = app.LayoutGeneration;
            lastLocale = app.Prefs.locale;
            lastDeparture = departure;
            bool resting = Current == Activity.Seated || Current == Activity.Quiet;
            bool canBow = offer != null && offer.standSalute;
            lookSurface.SetActive(CanLook);
            if (!CanLook) lookPointer = null;
            bool twoButtons = resting || canBow || Current == Activity.Departure;
            Primary.gameObject.SetActive(!saluteEnding && Current != Activity.Rising &&
                (offer != null || departure || Current != Activity.None));
            Secondary.gameObject.SetActive(twoButtons);
            primaryLabel.text = Current == Activity.Departure ? T("Thoát trò chơi", "Exit game", "退出游戏") :
                departure ? T("Rời chùa", "Leave the temple", "离开寺院") :
                Current == Activity.ApproachingSeat ? T("Hủy", "Cancel", "取消") :
                Current == Activity.Salute && activeSpot.holdSalute ?
                T("Hạ tay và đi tiếp", "Lower hands", "放下双手") :
                IsCeremony ? T("Kết thúc", "End", "结束") :
                Current == Activity.Viewing ? T("Đi tiếp", "Continue", "继续参观") :
                resting ? T("Đứng dậy", "Stand up", "起身") :
                offer != null && !offer.seat ? T(offer.label[0], offer.label[1], offer.label[2]) : T("Ngồi nghỉ", "Sit and rest", "坐下休息");
            secondaryLabel.text = Current == Activity.Departure ? T("Đi tiếp", "Keep exploring", "继续游览") :
                canBow ? T("Xá lễ", "Bow", "礼敬") :
                Current == Activity.Quiet ? T("Hiện nhân vật", "Show visitor", "显示角色") :
                T("Tĩnh lặng", "Quiet view", "静观");
            var safe = app.Usable;
            float scale = Mathf.Min(UITheme.ScaleFor(app), safe.width / 350);
            float width = 152 * scale, height = 46 * scale;
            float y = Current == Activity.None ? safe.yMax - 155 * scale : safe.yMin + 12 * scale;
            float x = Current == Activity.None ? safe.xMin : safe.center.x - (twoButtons ? width + 4 * scale : width / 2);
            if (Current == Activity.Flower && !app.IsPortrait) x = safe.xMax - width;
            AdaptiveHud.Place((RectTransform)Primary.transform, new Rect(x, y, width, height));
            AdaptiveHud.Place((RectTransform)Secondary.transform, new Rect(x + width + 8 * scale, y, width, height));
            primaryLabel.fontSize = secondaryLabel.fontSize = Mathf.Max(1, Mathf.RoundToInt(14 * scale));
            lookHint.text = T("Kéo để nhìn quanh", "Drag to look around", "拖动环顾");
            lookHint.fontSize = Mathf.Max(1, Mathf.RoundToInt(13 * scale));
            lookHint.gameObject.SetActive(!lookedAround);
            AdaptiveHud.Place(lookHint.rectTransform, new Rect(safe.xMin, y + height + 4 * scale, safe.width, 25 * scale));
        }

        private void PrimaryAction()
        {
            if (Current == Activity.Rising) return;
            if (Current == Activity.Seated || Current == Activity.Quiet)
            {
                Current = Activity.Rising;
                visitor.SetSeat(null, null);
                ApplyView();
                Refresh();
                return;
            }
            if (Current == Activity.Departure)
            {
                Exit();
                if (!app.TestMode) Application.Quit();
                return;
            }
            if (Current == Activity.Salute && activeSpot.holdSalute && ceremonyStarted && visitor)
            {
                if (saluteEnding) return;
                saluteEnding = true;
                visitor.ReleaseSalute();
                Primary.gameObject.SetActive(false);
                return;
            }
            if (Current != Activity.None) { Exit(); return; }
            var offer = Nearby();
            if (offer == null)
            {
                if (CanDepart) Begin(null, Activity.Departure);
                return;
            }
            Begin(offer);
        }

        private void Begin(Spot offer)
        {
            var activity = offer.seat ? Activity.ApproachingSeat : offer.standSalute ? Activity.Salute :
                offer.flowerRest ? Activity.Flower : Activity.Viewing;
            Begin(offer, activity);
        }

        private void Begin(Spot offer, Activity activity)
        {
            visitor = app.actor.GetComponentInChildren<VisitorLocomotion>();
            if (activity != Activity.Viewing && activity != Activity.Departure && !visitor) return;
            previousYaw = app.Follow.Yaw;
            previousPitch = app.Follow.Pitch;
            activeSpot = offer;
            Current = activity;
            viewOffset = Vector2.zero;
            lookedAround = false;
            ceremonyStarted = false;
            if (activity == Activity.Flower || activity == Activity.ApproachingSeat)
                approachDeadline = Time.unscaledTime + 2.2f;
            saluteEnding = false;
            app.SetActivityGate(true);
            if (activity != Activity.ApproachingSeat) ApplyView();
            Refresh();
        }

        private void ApplyView()
        {
            bool seated = Current == Activity.Seated || Current == Activity.Rising;
            bool quiet = Current == Activity.Quiet;
            bool scenic = Current == Activity.Viewing && (!activeSpot.faceView || activeSpot.clearView);
            bool ceremony = IsCeremony;
            bool offering = Current == Activity.Flower;
            var follow = app.Follow;
            cameraLayout = app.LayoutGeneration;
            if (Current == Activity.Departure)
            {
                follow.Yaw += Mathf.DeltaAngle(follow.Yaw, 0);
                follow.Pitch = -5;
                follow.ActivityHideAvatar = true;
                follow.ActivityDistance = 1.4f;
                follow.ActivityOffset = Vector3.zero;
                return;
            }
            var anchor = activeSpot.anchor;
            float yawOffset = seated ? 145 : offering ? (app.IsPortrait ? 41 : 50) :
                ceremony ? (app.IsPortrait ? -21 : -41) : 0;
            float yaw = anchor.eulerAngles.y + yawOffset;
            viewOffset.x = Mathf.Clamp(viewOffset.x, -LookRange, LookRange);
            viewYaw = follow.Yaw + Mathf.DeltaAngle(follow.Yaw, yaw);
            viewPitch = seated ? 9 : offering ? (app.IsPortrait ? 13 : 17) : activeSpot.pitch;
            follow.Yaw = viewYaw + viewOffset.x;
            follow.Pitch = viewPitch + viewOffset.y;
            follow.ActivityHideAvatar = quiet || scenic;
            if (activeSpot.seat)
            {
                follow.ActivityDistance = seated ? 3.4f : .65f;
                follow.ActivityOffset = anchor.position - app.actor.transform.position +
                    (seated ? anchor.forward * .16f - Vector3.up : Vector3.down * .92f);
            }
            else if (ceremony)
            {
                follow.ActivityDistance = offering ? (app.IsPortrait ? 4.15f : 3.75f) :
                    app.IsPortrait ? 5f : 4.35f;
                follow.ActivityOffset = offering
                    ? FlowerCameraOffset()
                    : anchor.forward * .55f + anchor.right * (app.IsPortrait ? .48f : .80f);
            }
            else
            {
                follow.ActivityDistance = activeSpot.viewDistance > 0 ? activeSpot.viewDistance :
                    activeSpot.clearView ? 2.20f : scenic ? .65f : 2.8f;
                follow.ActivityOffset = Vector3.up * activeSpot.viewLift;
            }
        }

        private Vector3 FlowerCameraOffset()
        {
            var anchor = activeSpot.anchor;
            return anchor.position - app.actor.transform.position + anchor.forward * .49f +
                anchor.right * .37f - Vector3.up * .12f;
        }

        private void LookAround(Vector2 delta)
        {
            if (!CanLook || delta.sqrMagnitude < .01f) return;
            lookedAround = true;
            lookHint.gameObject.SetActive(false);
            float scale = Mathf.Max(1, 420 * app.Scale);
            viewOffset.x = Mathf.Clamp(viewOffset.x + delta.x * 90 / scale, -LookRange, LookRange);
            viewOffset.y = Mathf.Clamp(viewOffset.y - delta.y * 65 / scale, -10, 10);
            app.Follow.Yaw = viewYaw + viewOffset.x;
            app.Follow.Pitch = viewPitch + viewOffset.y;
        }

        private float LookRange => activeSpot.clearView ? (app.IsPortrait ? 9 : 15) : 24;

        private void SecondaryAction()
        {
            if (Current == Activity.Departure) { Exit(); return; }
            if (Current == Activity.None)
            {
                var offer = Nearby();
                if (offer != null && offer.standSalute) Begin(offer, Activity.Bow);
                return;
            }
            if (Current != Activity.Seated && Current != Activity.Quiet) return;
            Current = Current == Activity.Seated ? Activity.Quiet : Activity.Seated;
            viewOffset = Vector2.zero;
            lookedAround = false;
            ApplyView();
            Refresh();
        }

        public void Exit()
        {
            if (Current == Activity.None) return;
            if (visitor && activeSpot != null && activeSpot.seat) visitor.SetSeat(null, null);
            if (visitor && IsCeremony) visitor.CancelCeremony();
            if (carriedFlower) Destroy(carriedFlower.gameObject);
            carriedFlower = null;
            if (placedFlower && Current == Activity.Flower && flowerReleasedAt >= 0) SetFlowerAtRest(1);
            flowerReleasedAt = -1;
            Current = Activity.None;
            saluteEnding = false;
            visitor = null;
            activeSpot = null;
            app.Follow.ActivityHideAvatar = false;
            app.Follow.ActivityDistance = null;
            app.Follow.ActivityOffset = Vector3.zero;
            app.Follow.Yaw = previousYaw;
            app.Follow.Pitch = previousPitch;
            app.SetActivityGate(false);
            Refresh();
        }

        public void Back()
        {
            if (Current == Activity.None) return;
            if (Current == Activity.Quiet) SecondaryAction();
            else if (Current == Activity.Departure) Exit();
            else PrimaryAction();
        }

        private void Update()
        {
            // Only show the optional departure after the player has walked into the grounds.
            if (Available && app.actor.transform.position.z > -126) visitedCourtyard = true;
            if (Current != Activity.None && !Available) Exit();
            if (Current == Activity.Rising && (!visitor || !visitor.SeatTransitionActive)) Exit();
            if (Current == Activity.ApproachingSeat)
            {
                AdvanceSeatApproach();
                Refresh();
                return;
            }
            if (Current != Activity.None && cameraLayout != app.LayoutGeneration)
            {
                lookPointer = null;
                ApplyView();
            }
            if ((Current == Activity.Viewing || IsCeremony) && activeSpot.faceView)
            {
                var actor = app.actor.transform;
                if (Current == Activity.Flower)
                    app.Follow.ActivityOffset = FlowerCameraOffset();
                if (Current == Activity.Flower && !ceremonyStarted && !ReachActivityMark())
                {
                    Refresh();
                    return;
                }
                actor.rotation = Quaternion.RotateTowards(actor.rotation, activeSpot.anchor.rotation, 360 * Time.unscaledDeltaTime);
                if (IsCeremony && Quaternion.Angle(actor.rotation, activeSpot.anchor.rotation) < 3)
                    AdvanceCeremony();
            }
            Refresh();
        }

        private void AdvanceSeatApproach()
        {
            if (!visitor || !activeSpot.seat || !activeSpot.seat.enabled ||
                !activeSpot.seat.gameObject.activeInHierarchy)
            {
                Exit();
                return;
            }
            if (!ReachActivityMark()) return;
            var actor = app.actor.transform;
            actor.rotation = Quaternion.RotateTowards(actor.rotation, activeSpot.anchor.rotation,
                540 * Mathf.Min(Time.unscaledDeltaTime, .05f));
            if (Quaternion.Angle(actor.rotation, activeSpot.anchor.rotation) >= 3) return;
            Current = Activity.Seated;
            visitor.SetSeat(activeSpot.anchor, activeSpot.seat);
            ApplyView();
        }

        private bool ReachActivityMark()
        {
            var controller = app.actor;
            var delta = Vector3.ProjectOnPlane(activeSpot.approach - controller.transform.position, Vector3.up);
            if (Mathf.Abs(controller.transform.position.y - activeSpot.approach.y) >= activeSpot.height ||
                Current == Activity.ApproachingSeat && Time.unscaledTime >= approachDeadline)
            {
                Exit();
                return false;
            }
            if (delta.sqrMagnitude <= .018f * .018f) return true;
            if (Time.unscaledTime >= approachDeadline || !ApproachClear(activeSpot))
            {
                Exit();
                return false;
            }

            // Move with the existing capsule before playing the in-place reach.
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            var facing = Quaternion.LookRotation(delta);
            controller.transform.rotation = Quaternion.RotateTowards(controller.transform.rotation, facing, 540 * dt);
            float alignment = Mathf.InverseLerp(75, 18, Quaternion.Angle(controller.transform.rotation, facing));
            float speed = Mathf.Clamp(delta.magnitude * 4, .24f, 1.12f) * alignment;
            controller.Move(Vector3.ClampMagnitude(delta, speed * dt) + Vector3.down * (2 * dt));
            return false;
        }

        private void AdvanceCeremony()
        {
            if (!visitor) { Exit(); return; }
            if (!ceremonyStarted)
            {
                var gesture = Current == Activity.Flower ? VisitorLocomotion.Ceremony.Flower :
                    Current == Activity.Bow ? VisitorLocomotion.Ceremony.Bow : VisitorLocomotion.Ceremony.Salute;
                Vector3? grip = Current == Activity.Flower ? activeSpot.flowerGrip.position : null;
                Vector3? flowerDirection = Current == Activity.Flower ? activeSpot.flowerRest.forward : null;
                if (!visitor.TryPlayCeremony(gesture, grip, activeSpot.holdSalute, flowerDirection)) { Exit(); return; }
                ceremonyStarted = true;
                flowerReleasedAt = -1;
                if (Current == Activity.Flower)
                {
                    if (!visitor.CeremonyHand) { Exit(); return; }
                    carriedFlower = Instantiate(offeringFlower, visitor.CeremonyHand, false).transform;
                    carriedFlower.localPosition = Vector3.zero;
                    carriedFlower.localRotation = Quaternion.identity;
                }
                return;
            }

            float progress = visitor.CeremonyProgress;
            if (carriedFlower && progress >= VisitorLocomotion.FlowerReleaseProgress)
            {
                if (placedFlower) Destroy(placedFlower.gameObject);
                placedFlower = carriedFlower;
                carriedFlower = null;
                placedFlower.SetParent(activeSpot.flowerRest, true);
                flowerReleasePosition = placedFlower.position;
                flowerReleaseRotation = placedFlower.rotation;
                flowerReleasedAt = Time.unscaledTime;
            }
            if (flowerReleasedAt >= 0) SetFlowerAtRest(Mathf.Clamp01((Time.unscaledTime - flowerReleasedAt) / .22f));
            if (progress >= 1) Exit();
        }

        private void SetFlowerAtRest(float blend)
        {
            var rest = activeSpot.flowerRest;
            float eased = Mathf.SmoothStep(0, 1, blend);
            placedFlower.SetPositionAndRotation(Vector3.Lerp(flowerReleasePosition, rest.position, eased),
                Quaternion.Slerp(flowerReleaseRotation, rest.rotation, eased));
        }

        private void OnApplicationPause(bool paused) { if (paused) Exit(); }
        private void OnApplicationFocus(bool focused) { if (!focused) Exit(); }
        private void OnDisable() { if (app && app.Ready) Exit(); }
    }
}
