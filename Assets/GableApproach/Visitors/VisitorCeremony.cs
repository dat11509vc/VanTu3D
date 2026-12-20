using UnityEngine;

namespace VanTu.MP1
{
    // Original in-place poses. Each key gives normalized time, hand lift and forward reach
    // in torso lengths, wrist separation, torso and head pitch, and the strength of contact IK.
    // The first and last keys are unweighted so ordinary standing can blend in and out.
    internal static class VisitorCeremony
    {
        internal readonly struct Pose
        {
            public readonly float Lift, Reach, Spread, Torso, Head, Contact, Place;

            public Pose(float lift, float reach, float spread, float torso, float head, float contact, float place)
            {
                Lift = lift;
                Reach = reach;
                Spread = spread;
                Torso = torso;
                Head = head;
                Contact = contact;
                Place = place;
            }

            public static Pose Blend(Pose a, Pose b, float t) => new(
                Mathf.Lerp(a.Lift, b.Lift, t), Mathf.Lerp(a.Reach, b.Reach, t),
                Mathf.Lerp(a.Spread, b.Spread, t), Mathf.Lerp(a.Torso, b.Torso, t),
                Mathf.Lerp(a.Head, b.Head, t), Mathf.Lerp(a.Contact, b.Contact, t),
                Mathf.Lerp(a.Place, b.Place, t));
        }

        private readonly struct Key
        {
            public readonly float Time;
            public readonly Pose Value;

            public Key(float time, float lift, float reach, float spread, float torso, float head, float contact, float place = 0)
            {
                Time = time;
                Value = new Pose(lift, reach, spread, torso, head, contact, place);
            }
        }

        private static readonly Key[] Salute =
        {
            new(0, -.30f, .13f, .65f, 0, 0, 0),
            new(.13f, -.18f, .23f, .50f, -1, -2, .62f),
            new(.34f, -.03f, .38f, .19f, 2, 4, 1),
            new(.57f, -.045f, .36f, .19f, 3, 6, 1),
            new(.70f, -.06f, .35f, .19f, 1, 2, 1),
            new(.87f, -.20f, .25f, .40f, 0, 0, .74f),
            new(1, -.30f, .13f, .65f, 0, 0, 0)
        };

        private static readonly Key[] Bow =
        {
            new(0, -.30f, .13f, .65f, 0, 0, 0),
            new(.14f, -.14f, .27f, .42f, 0, -2, .8f),
            new(.29f, -.03f, .37f, .19f, 2, 3, 1),
            new(.47f, -.13f, .45f, .19f, 19, 13, 1),
            new(.56f, -.14f, .46f, .19f, 21, 14, 1),
            new(.76f, -.045f, .36f, .19f, 2, 4, 1),
            new(.88f, -.15f, .26f, .39f, 0, 0, .8f),
            new(1, -.30f, .13f, .65f, 0, 0, 0)
        };

        private static readonly Key[] Flower =
        {
            new(0, -.30f, .14f, .52f, 0, 0, 0),
            new(.13f, -.22f, .24f, .46f, 0, 0, .65f),
            new(.31f, -.09f, .41f, .40f, 2, 5, 1, .12f),
            new(.48f, -.16f, .53f, .35f, 9, 12, 1, .64f),
            new(.62f, -.23f, .55f, .36f, 13, 16, 1, 1),
            new(.69f, -.23f, .54f, .38f, 12, 15, 1, .94f),
            new(.83f, -.22f, .29f, .45f, 2, 4, .84f, .13f),
            new(1, -.30f, .14f, .52f, 0, 0, 0)
        };

        internal static Pose Sample(VisitorLocomotion.Ceremony ceremony, float progress)
        {
            var keys = ceremony switch
            {
                VisitorLocomotion.Ceremony.Bow => Bow,
                VisitorLocomotion.Ceremony.Flower => Flower,
                _ => Salute
            };
            for (int i = 1; i < keys.Length; i++)
            {
                var next = keys[i];
                if (progress > next.Time) continue;
                var previous = keys[i - 1];
                float t = Mathf.InverseLerp(previous.Time, next.Time, progress);
                return Pose.Blend(previous.Value, next.Value, Mathf.SmoothStep(0, 1, t));
            }
            return keys[keys.Length - 1].Value;
        }
    }
}
