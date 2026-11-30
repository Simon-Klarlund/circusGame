using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Where built parts can be used (SB-7, SB-8): standing on a trampoline, hanging on a ladder, rope or swing,
    /// reaching the top, and flying through a ring. Pure geometry on <see cref="StagePart"/>s in world space, so it
    /// is the same on every machine and the server can use it to check what a client reports. The zones are
    /// generous on purpose: this is slapstick, not a precision platformer. Numbers are guesses for playtest.
    /// </summary>
    public static class StagePlayZones
    {
        /// <summary>How far the feet may be above or below a trampoline's top and still count as on it.</summary>
        public const float TrampolineTolerance = 0.35f;

        /// <summary>A player is about this tall; the middle of the body is half of it above the feet.</summary>
        public const float BodyHeight = 1.8f;

        /// <summary>Extra margin around a ring's hole that still counts as through it.</summary>
        public const float RingMargin = 0.3f;

        /// <summary>The ring's post is this tall; the hole sits on top of it (matches StagePartVisuals).</summary>
        public const float RingPostHeight = 0.6f;

        /// <summary>A move must cross the ring's plane by at least this much (metres) to count as going through.</summary>
        const float MinPlaneCrossing = 1e-4f;

        /// <summary>How close (metres) a performer must be to a part for the server to believe a trick on it.</summary>
        public const float ServerTrickReach = 4f;

        /// <summary>The feet position in the part's own frame: x across, y up from its bottom, z through it.</summary>
        public static Vector3 ToPartFrame(StagePart part, Vector3 world)
        {
            return Quaternion.Inverse(part.WorldRotation) * (world - part.BottomCenterWorld);
        }

        /// <summary>Size of the part in metres.</summary>
        public static Vector3 SizeMeters(StagePart part) => (Vector3)part.SizeUnits * StageGrid.MetersPerUnit;

        public static bool IsOnTrampoline(StagePart part, Vector3 feet)
        {
            if (part.Kind != StagePartKind.Trampoline)
            {
                return false;
            }

            var box = part.Box;
            var local = StageGrid.ToLocal(feet);
            return box.ContainsXZ(local, 0.05f) && Mathf.Abs(local.y - box.TopMeters) <= TrampolineTolerance;
        }

        /// <summary>True when the feet are where a player can hang on a built ladder, rope or swing.</summary>
        public static bool IsInClimbZone(StagePart part, Vector3 feet)
        {
            var size = SizeMeters(part);
            var p = ToPartFrame(part, feet);
            switch (part.Kind)
            {
                case StagePartKind.Ladder:
                    // In front of or behind the ladder, from the floor to a little over the top so you can step off.
                    return Mathf.Abs(p.x) <= size.x * 0.5f + 0.1f && Mathf.Abs(p.z) <= 0.75f && p.y >= -0.3f && p.y <= size.y + 0.3f;

                case StagePartKind.Rope:
                    // Grab it from up to 1.4 m below its end; stop before the head hits what it hangs from.
                    return new Vector2(p.x, p.z).sqrMagnitude <= 0.55f * 0.55f && p.y >= -1.4f && p.y <= size.y - BodyHeight + 0.1f;

                case StagePartKind.Swing:
                    // Around the seat at the bottom of the swing.
                    return Mathf.Abs(p.x) <= size.x * 0.5f + 0.1f && Mathf.Abs(p.z) <= 0.8f && p.y >= -1.2f && p.y <= 0.8f;

                default:
                    return false;
            }
        }

        /// <summary>True when a climber on a built ladder or rope is at the top (the <c>RopeClimb</c> trick).</summary>
        public static bool IsAtClimbTop(StagePart part, Vector3 feet)
        {
            var size = SizeMeters(part);
            var p = ToPartFrame(part, feet);
            switch (part.Kind)
            {
                case StagePartKind.Ladder: return p.y >= size.y - 0.6f;
                case StagePartKind.Rope: return p.y >= size.y - BodyHeight - 0.5f;
                default: return false;
            }
        }

        /// <summary>Radius of a ring's hole in metres.</summary>
        public static float RingRadius(StagePart part) => Mathf.Max(0.2f, (SizeMeters(part).y - RingPostHeight) * 0.5f);

        /// <summary>World centre of a ring's hole.</summary>
        public static Vector3 RingCenter(StagePart part) => part.BottomCenterWorld + Vector3.up * (RingPostHeight + RingRadius(part));

        /// <summary>
        /// True when the middle of the body moved through the ring's hole between two frames. Feet positions in;
        /// the body centre is <see cref="BodyHeight"/>/2 above them.
        /// </summary>
        public static bool CrossedRing(StagePart part, Vector3 fromFeet, Vector3 toFeet)
        {
            if (part.Kind != StagePartKind.Ring)
            {
                return false;
            }

            var up = Vector3.up * (BodyHeight * 0.5f);
            var from = fromFeet + up;
            var to = toFeet + up;
            var center = RingCenter(part);
            var normal = part.WorldRotation * Vector3.forward;
            var d0 = Vector3.Dot(from - center, normal);
            var d1 = Vector3.Dot(to - center, normal);
            // Moving within the ring's plane (or barely across it) is not a pass. A plain equality check misses this
            // when the part is rotated, because the rotated normal carries float noise (about 1e-8) that flips the
            // sign of d0 and d1 and makes a sideways move look like a crossing at the centre.
            if (d0 * d1 > 0f || Mathf.Abs(d0 - d1) < MinPlaneCrossing)
            {
                return false;
            }

            var t = d0 / (d0 - d1);
            var hit = Vector3.Lerp(from, to, t);
            return (hit - center).sqrMagnitude <= Sq(RingRadius(part) + RingMargin);
        }

        /// <summary>Server check: is the performer near enough to the part to have done a trick on it?</summary>
        public static bool IsNear(StagePart part, Vector3 position)
        {
            var local = StageGrid.ToLocal(position);
            var box = part.Box;
            return box.ContainsXZ(local, ServerTrickReach) && local.y <= box.TopMeters + ServerTrickReach &&
                   local.y >= box.Min.y * GridBox.MetersPerHalfUnit - ServerTrickReach;
        }

        static float Sq(float value) => value * value;
    }
}
