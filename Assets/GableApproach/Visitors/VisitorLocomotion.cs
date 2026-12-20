using UnityEngine;
using VanTu.UX00R02B;

namespace VanTu.MP1
{
    public sealed class VisitorLocomotion : MonoBehaviour
    {
        private static readonly int MoveX = Animator.StringToHash("MoveX");
        private static readonly int MoveY = Animator.StringToHash("MoveY");
        private readonly int locomotion = Animator.StringToHash("Locomotion");
        private readonly int stairsUp = Animator.StringToHash("Stair Ascend");
        private readonly int stairsDown = Animator.StringToHash("Stair Descend");
        private readonly int start = Animator.StringToHash("Start");
        private readonly int stop = Animator.StringToHash("Stop");
        private readonly int turnLeft = Animator.StringToHash("Turn Left");
        private readonly int turnRight = Animator.StringToHash("Turn Right");
        private Animator animator;
        private UXApp app;
        private Collider stairProxy, stairTreads;
        private float stairHold, verticalSpeed;
        private int stairState;
        private readonly FootPlant left = new(AvatarIKGoal.LeftFoot, HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
        private readonly FootPlant right = new(AvatarIKGoal.RightFoot, HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
        private Vector3 lastIkPosition;
        private float gaitPhase, grounding;
        private int lastIkFrame = -1;
        private const float SettleStepSeconds = .15f;
        private const float ResumeBlendSeconds = .12f;
        private float settleElapsed = -1, resumeBlend;
        private bool settleLeftFirst;
        private float firstSettleSeconds, secondSettleSeconds;
        private Vector3 lastPosition;
        private float lastYaw, transitionTime;
        private bool wasMoving;
        private int state;
        private Transform seat;
        private Vector3 seatedPelvis;
        private bool seated;
        private AnimatorCullingMode walkingCullingMode;
        private bool seatAnimationKeptActive;
        private float seatBlend;
        private float seatBreathTime;
        public bool SeatTransitionActive => seatBlend > 0;
        private const float SitSeconds = .74f;
        private const float RiseSeconds = .67f;
        private float standingHipHeight;
        private Transform leftWrist, rightWrist, leftShoulder, rightShoulder;
        private Quaternion leftPalmFrame, rightPalmFrame;
        private bool saluting;
        private int leftHandSide;
        private float saluteBlend;

        public void SetSalute(bool active) => saluting = active;

        public enum Ceremony { Salute, Bow, Flower }

        public const float FlowerReleaseProgress = .62f;
        public const float SaluteHoldProgress = .57f;
        public float CeremonyProgress { get; private set; } = 1;
        public Transform CeremonyHand => ceremonyGrip;

        private Ceremony ceremony;
        private Transform ceremonyGrip;
        private Vector3? flowerTarget;
        private Vector3 flowerDirection;
        private bool ceremonyActive;
        private bool holdSalute;
        private float ceremonyFade;
        private float shoulderWidth;
        private Transform spine, neck, head;

        public static float CeremonyDuration(Ceremony gesture) => gesture switch
        {
            Ceremony.Bow => 2.45f,
            Ceremony.Flower => 2.55f,
            _ => 1.85f
        };

        public bool TryPlayCeremony(Ceremony gesture, Vector3? flowerTarget = null, bool hold = false,
            Vector3? flowerDirection = null)
        {
            if (!leftWrist || !rightWrist || !leftShoulder || !rightShoulder || seated || ceremonyActive ||
                gesture == Ceremony.Flower && (!ceremonyGrip || !flowerTarget.HasValue))
                return false;

            saluting = false;
            ceremony = gesture;
            holdSalute = hold && gesture == Ceremony.Salute;
            this.flowerTarget = flowerTarget;
            this.flowerDirection = flowerDirection ?? app.actor.transform.forward;
            CeremonyProgress = 0;
            ceremonyFade = 1;
            ceremonyActive = true;
            return true;
        }

        public void CancelCeremony()
        {
            ceremonyActive = false;
            holdSalute = false;
            // Keep the last sampled pose while the body returns to locomotion.
            // The interaction owns any carried object and clears it on the same frame.
        }

        public void ReleaseSalute() => holdSalute = false;


        public void SetSeat(Transform point, BoxCollider bench)
        {
            seated = point;
            if (seated)
            {
                if (!seatAnimationKeptActive)
                {
                    walkingCullingMode = animator.cullingMode;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    seatAnimationKeptActive = true;
                }
                seatBreathTime = 0;
                seat = point;
                float leg = (left.Reach + right.Reach) * .5f;
                Vector3 forward = point.forward;
                Bounds bounds = bench.bounds;
                float front = Vector3.Dot(bounds.center - point.position, forward) +
                    Mathf.Abs(forward.x) * bounds.extents.x + Mathf.Abs(forward.z) * bounds.extents.z;
                // Keep the hips supported near the front of the bench so the knees clear its rail.
                float shift = Mathf.Max(0, front - .20f * leg);
                seatedPelvis = point.position + forward * shift +
                    Vector3.up * Mathf.Clamp(.163f * leg, .088f, .14f);
            }
            else
            {
                left.Release();
                right.Release();
                grounding = 0;
                settleElapsed = -1;
                resumeBlend = 0;
            }
        }

        public void Bind(UXApp owner)
        {
            app = owner;
            animator = GetComponent<Animator>();
            var stairs = app.actor.GetComponent<R32Stairs>();
            stairProxy = stairs ? stairs.proxy : null;
            stairTreads = stairs ? stairs.raw : null;
            left.Bind(animator, app.actor.transform);
            right.Bind(animator, app.actor.transform);
            lastIkPosition = app.actor.transform.position;
            lastPosition = app.actor.transform.position;
            lastYaw = app.actor.transform.eulerAngles.y;
            state = locomotion;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            standingHipHeight = hips ? hips.position.y - lastPosition.y : .86f;
            leftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftWrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightWrist = animator.GetBoneTransform(HumanBodyBones.RightHand);
            leftHandSide = leftWrist && owner.actor.transform.InverseTransformPoint(leftWrist.position).x < 0 ? -1 : 1;
            leftPalmFrame = WristFrame(leftWrist, HumanBodyBones.LeftLowerArm);
            rightPalmFrame = WristFrame(rightWrist, HumanBodyBones.RightLowerArm);
            shoulderWidth = leftShoulder && rightShoulder ?
                Vector3.Distance(leftShoulder.position, rightShoulder.position) : .36f;
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (rightWrist)
            {
                ceremonyGrip = new GameObject("Offering grip").transform;
                ceremonyGrip.SetParent(transform, false);
                TrackOfferingGrip();
            }
        }

        private Quaternion WristFrame(Transform wrist, HumanBodyBones forearm)
        {
            var elbow = animator.GetBoneTransform(forearm);
            if (!wrist || !elbow) return Quaternion.identity;
            // The v62 hand mesh extends in the direction of the forearm in its bind pose.
            var fingerDirection = (wrist.position - elbow.position).normalized;
            return Quaternion.Inverse(wrist.rotation) *
                Quaternion.LookRotation(fingerDirection, app.actor.transform.forward);
        }

        private void LateUpdate()
        {
            if (!app || !app.Ready || Time.unscaledDeltaTime <= 0)
                return;

            if (seatAnimationKeptActive && !seated && seatBlend == 0)
            {
                animator.cullingMode = walkingCullingMode;
                seatAnimationKeptActive = false;
            }

            if (ceremonyActive)
            {
                float end = holdSalute ? SaluteHoldProgress : 1;
                CeremonyProgress = Mathf.Min(end, CeremonyProgress +
                    Mathf.Min(Time.unscaledDeltaTime, .05f) / CeremonyDuration(ceremony));
                if (CeremonyProgress >= 1)
                    ceremonyActive = false;
            }
            else
                ceremonyFade = Mathf.MoveTowards(ceremonyFade, 0, Mathf.Min(Time.unscaledDeltaTime, .05f) * 5);
            TrackOfferingGrip();

            var actor = app.actor.transform;
            Vector3 position = actor.position;
            Vector3 delta = position - lastPosition;
            lastPosition = position;
            Vector3 planar = new Vector3(delta.x, 0, delta.z);
            float dt = Time.unscaledDeltaTime;
            float yaw = actor.eulerAngles.y;
            float turn = Mathf.DeltaAngle(lastYaw, yaw);
            lastYaw = yaw;
            bool reset = planar.magnitude > 1 || Mathf.Abs(delta.y) > .45f;
            Vector3 local = reset ? Vector3.zero : actor.InverseTransformDirection(planar / dt);
            animator.SetFloat(MoveX, Mathf.Clamp(local.x / 3.2f, -1, 1), .08f, dt);
            animator.SetFloat(MoveY, Mathf.Clamp(local.z / (local.z < 0 ? 3.2f : 6.4f), -1, 1), .08f, dt);
            bool moving = local.sqrMagnitude > (wasMoving ? .04f : .16f);

            int next = locomotion;
            transitionTime = Mathf.Max(0, transitionTime - dt);
            verticalSpeed = reset ? 0 : Mathf.Lerp(verticalSpeed, delta.y / dt, 1 - Mathf.Exp(-13 * dt));
            stairHold = Mathf.Max(0, stairHold - dt);
            bool onProxy = !reset && moving && stairProxy && stairProxy.enabled &&
                stairProxy.Raycast(new Ray(position + Vector3.up * .8f, Vector3.down), out _, 1.4f);
            if (onProxy && Mathf.Abs(verticalSpeed) > .28f)
            {
                stairState = verticalSpeed > 0 ? stairsUp : stairsDown;
                stairHold = .19f;
            }
            if (moving && !reset && stairHold > 0)
            {
                next = stairState;
                transitionTime = 0;
            }
            else if (reset)
            {
                transitionTime = 0;
                stairHold = 0;
            }
            else if (moving != wasMoving)
            {
                next = moving ? start : stop;
                transitionTime = .28f;
            }
            else if (transitionTime > 0)
            {
                next = state;
            }
            else if (moving && Mathf.Abs(turn) > Mathf.Max(2, 150 * dt))
            {
                next = turn < 0 ? turnLeft : turnRight;
                transitionTime = .22f;
            }
            wasMoving = moving;
            if (next != state)
            {
                state = next;
                animator.CrossFadeInFixedTime(state, .14f);
            }
        }

        // Legs follow measured horizontal distance and sampled support. The original
        // clips still provide hips, upper body, foot rotation and transitions.
        private void OnAnimatorIK(int layer)
        {
            if (layer != 0 || !app || !left.Ready || !right.Ready)
                return;

            var actor = app.actor.transform;
            Vector3 p = actor.position;
            Vector3 delta = p - lastIkPosition;
            lastIkPosition = p;
            float dt = Mathf.Max(Time.unscaledDeltaTime, .001f);
            float distance = new Vector2(delta.x, delta.z).magnitude;
            bool discontinuity = lastIkFrame < Time.frameCount - 2 || distance > .65f || Mathf.Abs(delta.y) > .42f;
            lastIkFrame = Time.frameCount;
            saluteBlend = Mathf.MoveTowards(saluteBlend, saluting ? 1 : 0, dt * 3.4f);
            if (ceremonyFade > 0 && leftShoulder && rightShoulder && leftWrist && rightWrist)
                ApplyCeremony(actor, VisitorCeremony.Sample(ceremony, CeremonyProgress), ceremonyFade);
            else if (saluteBlend > 0 && leftShoulder && rightShoulder && leftWrist && rightWrist)
                SaluteHands(actor, Mathf.SmoothStep(0, 1, saluteBlend));
            seatBlend = Mathf.MoveTowards(seatBlend, seated ? 1 : 0,
                Mathf.Min(dt, .05f) / (seated ? SitSeconds : RiseSeconds));
            if (seat && seatBlend > 0)
            {
                ApplySeat(actor);
                return;
            }
            if (!seated) seat = null;
            if (discontinuity)
            {
                left.Release();
                right.Release();
                grounding = 0;
                gaitPhase = 0;
                settleElapsed = -1;
                resumeBlend = 0;
                return;
            }

            float speed = distance / dt;
            float run = Mathf.InverseLerp(2.8f, 6.4f, speed);
            float stepLength = Mathf.Lerp(.46f, .81f, Mathf.InverseLerp(.6f, 6.4f, speed));
            float stride = 2 * stepLength;
            float stance = Mathf.Lerp(.56f, .48f, run);
            float weight = Mathf.InverseLerp(.18f, .62f, speed);
            bool supported = app.actor.isGrounded || stairHold > 0;
            if (supported && speed < .34f &&
                (settleElapsed >= 0 || grounding >= .7f && left.HasAnchor && right.HasAnchor))
            {
                SettleFeet(actor, dt);
                return;
            }
            if (settleElapsed >= 0)
            {
                settleElapsed = -1;
                if (supported)
                {
                    resumeBlend = ResumeBlendSeconds;
                    left.BeginResume();
                    right.BeginResume();
                }
                else
                {
                    left.Release();
                    right.Release();
                }
            }

            resumeBlend = Mathf.Max(0, resumeBlend - dt);
            grounding = Mathf.MoveTowards(grounding, supported ? weight : 0, dt * 8);
            if (grounding < .015f)
            {
                left.Release();
                right.Release();
                return;
            }

            gaitPhase = Mathf.Repeat(gaitPhase + distance / stride, 1);
            animator.bodyPosition += Vector3.down * (Mathf.Lerp(.032f, .074f, run) * grounding);
            float lift = stairHold > 0 ? .165f : Mathf.Lerp(.075f, .13f, run);
            PoseFoot(left, gaitPhase, actor, stride, stance, lift);
            PoseFoot(right, Mathf.Repeat(gaitPhase + .5f, 1), actor, stride, stance, lift);
        }

        private void TrackOfferingGrip()
        {
            if (!ceremonyGrip || !rightWrist) return;
            var actor = app.actor.transform;
            var hand = rightWrist.rotation * rightPalmFrame;
            float scale = Mathf.Max(.24f, shoulderWidth);
            var center = rightWrist.position + hand * Vector3.forward * (scale * .13f);
            // A flower points up while held. At release the authored wrist tilt lays it down
            // toward the tray without inheriting FBX bone scale or a rig-specific bind rotation.
            var direction = hand * Vector3.forward;
            var up = Vector3.Cross(direction, actor.right);
            var orientation = Quaternion.LookRotation(direction, up);
            ceremonyGrip.SetPositionAndRotation(center, orientation);
        }

        private void ApplyCeremony(Transform actor, VisitorCeremony.Pose pose, float fade)
        {
            bool offering = ceremony == Ceremony.Flower;
            float size = Mathf.Max(.24f, shoulderWidth);
            float blend = pose.Contact * fade;
            if (offering)
                animator.bodyPosition += actor.forward * (.075f * pose.Place * fade);
            Tilt(spine, HumanBodyBones.Spine, actor.right, pose.Torso * fade);
            Tilt(neck, HumanBodyBones.Neck, actor.right, pose.Head * fade * .55f);
            Tilt(head, HumanBodyBones.Head, actor.right, pose.Head * fade * .45f);

            var center = (leftShoulder.position + rightShoulder.position) * .5f +
                Vector3.up * (pose.Lift * size) + actor.forward * (pose.Reach * size + .065f);
            var direction = offering
                ? Vector3.Slerp(Vector3.up, flowerDirection, pose.Place * .96f).normalized
                : Vector3.Slerp(Vector3.up, actor.forward, Mathf.Clamp01(pose.Torso / 65f)).normalized;
            var frame = Quaternion.LookRotation(direction, -actor.forward);
            // The bind frame's up axis follows the palm face. Turn each palm
            // toward the other as the hands meet, keeping the fingers upright.
            float palmsTogether = offering ? 0 : Mathf.InverseLerp(.46f, .19f, pose.Spread);
            var leftFrame = Quaternion.Slerp(frame,
                Quaternion.LookRotation(direction, -actor.right * leftHandSide), palmsTogether);
            var rightFrame = Quaternion.Slerp(frame,
                Quaternion.LookRotation(direction, actor.right * leftHandSide), palmsTogether);
            var leftTarget = center + actor.right * (leftHandSide * size * pose.Spread * .5f);
            var rightTarget = center - actor.right * (leftHandSide * size * pose.Spread * .5f);
            if (offering && flowerTarget.HasValue)
            {
                var place = flowerTarget.Value - direction * (size * .13f);
                rightTarget = Vector3.Lerp(rightTarget, place, pose.Place);
                // The other hand supports the stem from beneath without occupying the same wrist space.
                var support = place + actor.right * (leftHandSide * size * .25f) -
                    Vector3.up * (size * .17f) - actor.forward * (size * .11f);
                leftTarget = Vector3.Lerp(leftTarget, support, pose.Place);
            }
            CeremonyHandIK(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, leftWrist, leftPalmFrame,
                leftTarget, leftFrame, leftHandSide, size, blend, actor);
            CeremonyHandIK(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, rightWrist, rightPalmFrame,
                rightTarget, rightFrame, -leftHandSide, size, blend, actor);
        }

        private void Tilt(Transform bone, HumanBodyBones slot, Vector3 axis, float degrees)
        {
            if (!bone || Mathf.Abs(degrees) < .001f) return;
            var tilt = Quaternion.AngleAxis(degrees, axis);
            animator.SetBoneLocalRotation(slot, Quaternion.Inverse(bone.parent.rotation) * tilt * bone.rotation);
        }

        private void CeremonyHandIK(AvatarIKGoal goal, AvatarIKHint hint, Transform wrist,
            Quaternion bindFrame, Vector3 target, Quaternion frame, int side, float size, float blend, Transform actor)
        {
            var goalFromWrist = Quaternion.Inverse(wrist.rotation) * animator.GetIKRotation(goal);
            animator.SetIKPositionWeight(goal, blend);
            animator.SetIKRotationWeight(goal, blend);
            animator.SetIKPosition(goal, target);
            animator.SetIKRotation(goal, frame * Quaternion.Inverse(bindFrame) * goalFromWrist);
            animator.SetIKHintPositionWeight(hint, blend);
            animator.SetIKHintPosition(hint, target + actor.right * (side * size * .48f) -
                Vector3.up * (size * .61f) - actor.forward * (size * .30f));
        }

        private void SaluteHands(Transform actor, float blend)
        {
            var center = (leftShoulder.position + rightShoulder.position) * .5f -
                Vector3.up * .19f + actor.forward * .22f;
            var handFrame = Quaternion.LookRotation(Vector3.up, -actor.forward);
            PlaceHand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, leftWrist, leftPalmFrame, leftHandSide);
            PlaceHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, rightWrist, rightPalmFrame, -leftHandSide);

            void PlaceHand(AvatarIKGoal goal, AvatarIKHint hint, Transform wrist, Quaternion bindFrame, int side)
            {
                var goalFromWrist = Quaternion.Inverse(wrist.rotation) * animator.GetIKRotation(goal);
                animator.SetIKPositionWeight(goal, blend);
                animator.SetIKRotationWeight(goal, blend);
                animator.SetIKPosition(goal, center + actor.right * (side * .030f));
                animator.SetIKRotation(goal, handFrame * Quaternion.Inverse(bindFrame) * goalFromWrist);
                animator.SetIKHintPositionWeight(hint, blend);
                animator.SetIKHintPosition(hint, center + actor.right * (side * .21f) -
                    Vector3.up * .26f - actor.forward * .10f);
            }
        }

        private void ApplySeat(Transform actor)
        {
            float t = Mathf.SmoothStep(0, 1, seatBlend);
            // Start by hinging forward, then lower toward the seat. The torso opens again
            // once the hips reach the bench. The reverse arc transfers weight onto the feet.
            float lean = Mathf.Sin(t * Mathf.PI);
            seatBreathTime += Mathf.Min(Time.unscaledDeltaTime, .05f);
            float breath = Mathf.Sin(seatBreathTime * 1.55f) * Mathf.InverseLerp(.8f, 1, seatBlend);
            Vector3 forward = seat.forward;
            float leg = (left.Reach + right.Reach) * .5f;
            Vector3 pelvis = seatedPelvis;
            animator.bodyPosition += (pelvis - (actor.position + Vector3.up * standingHipHeight)) * t +
                forward * (.085f * lean);
            animator.bodyRotation = Quaternion.Slerp(animator.bodyRotation, seat.rotation, t);
            Tilt(spine, HumanBodyBones.Spine, seat.right, 18 * lean + 2 * t + breath * .65f);
            float step = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.04f, .45f, seatBlend));
            SeatFoot(left, pelvis, forward, leg, step);
            SeatFoot(right, pelvis, forward, leg, step);

            // Rest both hands near the outer thighs. The arm positions scale with the rig
            // and the secondary lean still gives the transition a distinct anticipation pose.
            if (!leftWrist || !rightWrist) return;
            var frame = Quaternion.LookRotation(forward, Vector3.up);
            float size = Mathf.Max(.24f, shoulderWidth);
            float armBlend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .80f, seatBlend));
            var center = pelvis + forward * (leg * .25f) + Vector3.up * .035f;
            CeremonyHandIK(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, leftWrist, leftPalmFrame,
                center + seat.right * (leftHandSide * size * .47f), frame, leftHandSide, size, armBlend, seat);
            CeremonyHandIK(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, rightWrist, rightPalmFrame,
                center - seat.right * (leftHandSide * size * .47f), frame, -leftHandSide, size, armBlend, seat);
        }

        private void SeatFoot(FootPlant foot, Vector3 pelvis, Vector3 forward, float leg, float blend)
        {
            // Use the shorter R04 leg lengths when positioning the heels and knee hints.
            Vector3 target = pelvis + seat.right * (foot.Side * 1.15f) + forward * (leg * .53f);
            target = Support(target, app.actor.transform.position.y, foot.Height);
            animator.SetIKPositionWeight(foot.Goal, blend);
            animator.SetIKRotationWeight(foot.Goal, blend);
            animator.SetIKPosition(foot.Goal, target);
            animator.SetIKRotation(foot.Goal, seat.rotation);
            Vector3 knee = pelvis + seat.right * (foot.Side * 1.25f) + forward * (leg * .49f) - Vector3.up * (leg * .07f);
            var hint = foot.Goal == AvatarIKGoal.LeftFoot ? AvatarIKHint.LeftKnee : AvatarIKHint.RightKnee;
            animator.SetIKHintPositionWeight(hint, blend);
            animator.SetIKHintPosition(hint, knee);
        }

        private void SettleFeet(Transform actor, float dt)
        {
            if (settleElapsed < 0)
            {
                settleElapsed = 0;
                BeginSettle(left, actor);
                BeginSettle(right, actor);
                // Land the swinging foot before bringing the other foot back under the body.
                settleLeftFirst = left.Planted != right.Planted
                    ? !left.Planted
                    : (left.Target - left.Rest).sqrMagnitude >= (right.Target - right.Rest).sqrMagnitude;
                firstSettleSeconds = SettleDuration(settleLeftFirst ? left : right);
                secondSettleSeconds = SettleDuration(settleLeftFirst ? right : left);
            }

            // Match the motor's timestep bound so a single hitch cannot finish the step.
            dt = Mathf.Min(dt, .05f);
            settleElapsed += dt;
            bool stepping = settleElapsed < firstSettleSeconds + secondSettleSeconds;
            grounding = Mathf.MoveTowards(grounding, stepping ? 1 : 0, dt * (stepping ? 8 : 4.5f));
            animator.bodyPosition += Vector3.down * (.032f * grounding);
            SettleFoot(left, settleLeftFirst);
            SettleFoot(right, !settleLeftFirst);
            if (grounding < .015f)
            {
                settleElapsed = -1;
                left.Release();
                right.Release();
            }
        }

        private void BeginSettle(FootPlant foot, Transform actor)
        {
            foot.TransitionStart = foot.Target;
            var rest = actor.TransformPoint(new Vector3(foot.Side, 0, foot.Fore));
            foot.Rest = Support(rest, actor.position.y, foot.Height);
        }

        private void SettleFoot(FootPlant foot, bool first)
        {
            float t = first ? Mathf.Clamp01(settleElapsed / firstSettleSeconds) :
                Mathf.Clamp01((settleElapsed - firstSettleSeconds) / secondSettleSeconds);
            Vector3 target = Vector3.Lerp(foot.TransitionStart, foot.Rest, Mathf.SmoothStep(0, 1, t));
            var travel = foot.Rest - foot.TransitionStart;
            float lift = Mathf.Min(.045f, .24f * new Vector2(travel.x, travel.z).magnitude);
            target.y += lift * Mathf.Sin(t * Mathf.PI);
            ApplyFoot(foot, target);
        }

        private static float SettleDuration(FootPlant foot)
        {
            Vector3 delta = foot.Rest - foot.TransitionStart;
            float distance = new Vector2(delta.x, delta.z).magnitude;
            return Mathf.Clamp(distance * .8f, SettleStepSeconds, .26f);
        }

        private void PoseFoot(FootPlant foot, float phase, Transform actor, float stride,
            float stance, float lift)
        {
            bool planted = phase < stance;
            float lead = stance * stride * .5f;
            Vector3 next = actor.position + actor.right * foot.Side;
            Vector3 target;
            if (planted)
            {
                if (!foot.HasAnchor || !foot.Planted)
                    foot.Anchor = Support(next + actor.forward * (lead - phase * stride), actor.position.y, foot.Height);
                target = foot.Anchor;
            }
            else
            {
                if (!foot.HasAnchor)
                    foot.Anchor = Support(next - actor.forward * lead, actor.position.y, foot.Height);
                float swing = Mathf.InverseLerp(stance, 1, phase);
                var landing = Support(next + actor.forward * (lead + (1 - phase) * stride),
                    actor.position.y, foot.Height);
                target = Vector3.Lerp(foot.Anchor, landing, Mathf.SmoothStep(0, 1, swing));
                target.y += lift * Mathf.Sin(swing * Mathf.PI);
            }
            foot.HasAnchor = true;
            foot.Planted = planted;
            if (resumeBlend > 0)
                target = Vector3.Lerp(foot.TransitionStart, target,
                    Mathf.SmoothStep(0, 1, 1 - resumeBlend / ResumeBlendSeconds));
            ApplyFoot(foot, target);
        }

        private void ApplyFoot(FootPlant foot, Vector3 target)
        {
            // Keep targets within the anatomical reach instead of stretching the skin.
            Vector3 hip = foot.Upper.position;
            foot.Target = hip + Vector3.ClampMagnitude(target - hip, foot.Reach);
            animator.SetIKPositionWeight(foot.Goal, grounding);
            animator.SetIKPosition(foot.Goal, foot.Target);
        }

        private Vector3 Support(Vector3 target, float footLevel, float ankle)
        {
            var ray = new Ray(new Vector3(target.x, footLevel + .52f, target.z), Vector3.down);
            bool stair = stairTreads && stairTreads.enabled && stairProxy && stairProxy.enabled;
            RaycastHit hit = default;
            // The controller rides the approved ramp proxy. Shoes use the visible treads.
            bool found = stair && stairTreads.Raycast(ray, out hit, 1.08f) &&
                hit.normal.y > .6f;
            if (!found)
                found = Physics.Raycast(ray, out hit, 1.08f, 1 << 10, QueryTriggerInteraction.Ignore) &&
                    hit.normal.y > .6f;
            target.y = (found ? hit.point.y + .009f : footLevel) + ankle;
            return target;
        }

        private sealed class FootPlant
        {
            public AvatarIKGoal Goal { get; }
            private readonly HumanBodyBones upperBone, lowerBone, footBone;
            public Transform Upper { get; private set; }
            public float Reach { get; private set; }
            public float Side { get; private set; }
            public float Fore { get; private set; }
            public float Height { get; private set; }
            public Vector3 Anchor, Target, TransitionStart, Rest;
            public bool Planted, HasAnchor;
            public bool Ready => Upper && Reach > .2f;

            public FootPlant(AvatarIKGoal goal, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones foot)
            {
                Goal = goal;
                upperBone = upper;
                lowerBone = lower;
                footBone = foot;
            }

            public void Bind(Animator animator, Transform actor)
            {
                Upper = animator.GetBoneTransform(upperBone);
                var lower = animator.GetBoneTransform(lowerBone);
                var foot = animator.GetBoneTransform(footBone);
                if (!Upper || !lower || !foot)
                    return;
                Reach = .997f * (Vector3.Distance(Upper.position, lower.position) +
                    Vector3.Distance(lower.position, foot.position));
                var offset = actor.InverseTransformPoint(foot.position);
                Side = offset.x;
                Fore = offset.z;
                Height = offset.y;
            }

            public void BeginResume() => Anchor = TransitionStart = Target;
            public void Release() => HasAnchor = Planted = false;
        }
    }
}
