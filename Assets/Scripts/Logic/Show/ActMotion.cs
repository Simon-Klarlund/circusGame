using System;
using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>
    /// The body animation of every card (SP-7): <see cref="Evaluate"/> gives a freak's pose at <paramref name="progress"/> (0..1 through the
    /// card) and <paramref name="seconds"/> (for loops like wobbles). Every motion starts and ends at rest, so a freak never pops from one
    /// card to the next; tests keep it so, and keep every motion visibly moving. Every machine runs it from the synced plan and act clock,
    /// so the show needs no extra messages.
    /// </summary>
    public static class ActMotion
    {
        /// <summary>The radius of the laps the bear, the horse and the mice run, small enough to stay inside the ring.</summary>
        public const float LapRadius = 1.4f;

        /// <summary>How high the cannonball man flies.</summary>
        public const float CannonHeight = 4f;

        /// <summary>The motion a freak acts a card out with: shared cards look the same on everyone, a signature is the freak's own.</summary>
        public static MoveMotion For(CrewId freak, string moveId)
        {
            switch (moveId)
            {
                case "bow": return MoveMotion.Bow;
                case "pose": return MoveMotion.Pose;
                case "smoke": return MoveMotion.Smoke;
                case "comb": return MoveMotion.Comb;
                case "braid": return MoveMotion.Twirl;
                case "ladder": return MoveMotion.Climb;
                case "tug": return MoveMotion.Tug;
            }

            switch (freak)
            {
                case CrewId.Mouse: return MoveMotion.Parade;
                case CrewId.BlindMan: return MoveMotion.Juggle;
                case CrewId.SnakeMan: return MoveMotion.Dive;
                case CrewId.Bear: return MoveMotion.Cycle;
                case CrewId.Tiger: return MoveMotion.Leap;
                case CrewId.Dwarf: return MoveMotion.Stilts;
                case CrewId.FatMan: return MoveMotion.Drum;
                case CrewId.KnifeThrower: return MoveMotion.Throw;
                case CrewId.TwoHeadedMan: return MoveMotion.Duet;
                case CrewId.CannonballMan: return MoveMotion.Cannon;
                case CrewId.FireEater: return MoveMotion.FireBreath;
                case CrewId.Fakir: return MoveMotion.NailBed;
                case CrewId.CigaretteWoman: return MoveMotion.Smoke;
                case CrewId.GlassStrongman: return MoveMotion.Lift;
                case CrewId.FortuneTeller: return MoveMotion.Hypnotise;
                case CrewId.Hypnotist: return MoveMotion.Hypnotise;
                case CrewId.SmallestHorse: return MoveMotion.Lap;
                case CrewId.TattooedGrandmother: return MoveMotion.Flex;
                case CrewId.Mime: return MoveMotion.Mime;
                case CrewId.Clown: return MoveMotion.Glare;
                default: return MoveMotion.Pose;
            }
        }

        public static MotionPose Evaluate(MoveMotion motion, float progress, float seconds)
        {
            var p = Clamp01(progress);
            var t = seconds;
            var w = Envelope(p);
            var bump = (float)Math.Sin(Math.PI * p);
            switch (motion)
            {
                case MoveMotion.Bow:
                    return Pose(pitch: 55f * bump, armLeft: 10f - 40f * bump, armRight: 10f - 40f * bump);
                case MoveMotion.Pose:
                    return Pose(up: 0.4f * Bump(p, 0.35f, 0.65f), yaw: 360f * Smooth(Window(p, 0.1f, 0.6f)),
                        armLeft: 10f + 160f * w, armRight: 10f + 160f * w);
                case MoveMotion.Smoke:
                {
                    var drag = Pulse(t * 0.9f);
                    return Pose(pitch: -10f * drag * w, armLeft: 10f, armRight: 10f + 115f * w * (0.6f + 0.4f * drag), prop: p);
                }
                case MoveMotion.Comb:
                    return Pose(roll: 8f * w * Sin(t * 3f), armLeft: 10f + w * (70f + 25f * Sin(t * 5f)), armRight: 10f + 50f * w, prop: p);
                case MoveMotion.Twirl:
                    return Pose(up: 0.15f * w * Math.Abs(Sin(t * 6f)), yaw: 720f * Smooth(p), armLeft: 10f + 80f * w, armRight: 10f + 80f * w);
                case MoveMotion.Climb:
                {
                    var height = Smooth(Window(p, 0f, 0.4f)) - Smooth(Window(p, 0.82f, 1f));
                    var climbing = height > 0f && height < 1f ? 1f : 0f;
                    return Pose(up: 2.3f * height, armLeft: 10f + w * (140f + 25f * climbing * Sin(t * 7f)),
                        armRight: 10f + w * (140f - 25f * climbing * Sin(t * 7f)), prop: 1f);
                }
                case MoveMotion.Tug:
                    return Pose(forward: -0.5f * w + 0.15f * w * Sin(t * 2.3f), pitch: w * (-22f + 7f * Sin(t * 9f)),
                        armLeft: 10f + 70f * w, armRight: 10f + 70f * w, prop: p);
                case MoveMotion.Dive:
                {
                    // Back up, run and dive through the hoop in a somersault, then walk back to the spot.
                    var run = Smooth(Window(p, 0.25f, 0.75f));
                    var forward = p < 0.25f ? -1.6f * Smooth(p / 0.25f) : p < 0.75f ? -1.6f + 3.2f * run : 1.6f * (1f - Smooth(Window(p, 0.75f, 1f)));
                    return Pose(forward: forward, up: 1.3f * Bump(p, 0.25f, 0.75f), pitch: 360f * run, armLeft: 10f + 160f * w,
                        armRight: 10f + 160f * w, prop: p);
                }
                case MoveMotion.Cycle:
                    return Orbit(p, 2f, LapRadius, 0.3f * w, roll: 7f * w * Sin(t * 10f), arms: 10f + 65f * w, prop: p);
                case MoveMotion.Leap:
                {
                    var leap = Smooth(Window(p, 0.3f, 0.7f));
                    var forward = p < 0.3f ? -2f * Smooth(p / 0.3f) : p < 0.7f ? -2f + 4f * leap : 2f * (1f - Smooth(Window(p, 0.7f, 1f)));
                    return Pose(forward: forward, up: 1.9f * Bump(p, 0.3f, 0.7f), pitch: 25f * Bump(p, 0.3f, 0.7f), prop: p);
                }
                case MoveMotion.Stilts:
                    return Pose(forward: 0.6f * w * Sin(t * 1.5f), up: 1.1f * w, roll: 10f * w * Sin(t * 4f),
                        armLeft: 10f + 80f * w, armRight: 10f + 80f * w, prop: p);
                case MoveMotion.Drum:
                    return Pose(up: 0.18f * w * Math.Abs(Sin(t * 8f)), stretch: 1f - 0.08f * w * Sin(t * 16f),
                        armLeft: 10f + w * (60f + 40f * Sin(t * 8f)), armRight: 10f + w * (60f - 40f * Sin(t * 8f)));
                case MoveMotion.Juggle:
                    return Pose(up: 0.05f * w * Sin(t * 14f), armLeft: 10f + w * (70f + 25f * Sin(t * 7f)), armRight: 10f + w * (70f + 25f * Sin(t * 7f + 3.1f)), prop: p);
                case MoveMotion.Throw:
                {
                    var swing = Pulse(t * 2f);
                    return Pose(yaw: 70f * w, pitch: 12f * w * swing, armLeft: 10f + 30f * w, armRight: 10f + w * (40f + 130f * (1f - swing)), prop: p);
                }
                case MoveMotion.Cannon:
                {
                    // Into the cannon at the back, fired across the ring with two somersaults, a squashed landing, back to the spot.
                    var flight = Window(p, 0.2f, 0.7f);
                    var forward = p < 0.2f ? -3f * Smooth(p / 0.2f) : p < 0.7f ? -3f + 6f * flight : 3f * (1f - Smooth(Window(p, 0.75f, 1f)));
                    var landing = Bump(p, 0.7f, 0.78f);
                    return Pose(forward: forward, up: CannonHeight * Bump(p, 0.2f, 0.7f), pitch: 720f * Smooth(flight), stretch: 1f - 0.35f * landing,
                        armLeft: 10f + 160f * Bump(p, 0.2f, 0.7f), armRight: 10f + 160f * Bump(p, 0.2f, 0.7f), prop: p);
                }
                case MoveMotion.FireBreath:
                {
                    var blast = Window(p, 0.3f, 0.9f);
                    return Pose(pitch: w * (-25f * (1f - blast) + 20f * blast), armLeft: 10f + 40f * w, armRight: 10f + 40f * w, prop: blast);
                }
                case MoveMotion.NailBed:
                    return Pose(up: 0.35f * w, pitch: -90f * w, armLeft: 10f, armRight: 10f, prop: p);
                case MoveMotion.Lift:
                {
                    var tremble = Sin(t * 30f);
                    return Pose(roll: 2f * w * tremble, stretch: 1f - 0.04f * w, armLeft: 10f + 165f * Smooth(w) + 4f * w * tremble,
                        armRight: 10f + 165f * Smooth(w) - 4f * w * tremble, prop: w);
                }
                case MoveMotion.Mime:
                    return Pose(up: 0.9f * (Smooth(Window(p, 0f, 0.8f)) - Smooth(Window(p, 0.85f, 1f))),
                        armLeft: 10f + w * (140f + 30f * Sin(t * 6f)), armRight: 10f + w * (140f - 30f * Sin(t * 6f)));
                case MoveMotion.Glare:
                    return Pose(yaw: 55f * w * Sin(t * 1.4f), pitch: 12f * w, armLeft: 10f, armRight: 10f + 80f * w);
                case MoveMotion.Hypnotise:
                    return Pose(roll: 3f * w * Sin(t * 2f), armLeft: 10f, armRight: 10f + 85f * w, prop: p);
                case MoveMotion.Lap:
                    return Orbit(p, 1f, LapRadius, 0.12f * w * Math.Abs(Sin(t * 10f)), roll: 0f, arms: 10f, prop: p);
                case MoveMotion.Parade:
                    return Orbit(p, 2f, 0.8f, 0.1f * w * Math.Abs(Sin(t * 12f)), roll: 0f, arms: 10f + 40f * w, prop: p);
                case MoveMotion.Duet:
                    return Pose(yaw: 25f * w * Sin(t * 1.5f), roll: 12f * w * Sin(t * 3f), armLeft: 10f + w * (110f + 40f * Sin(t * 3f)),
                        armRight: 10f + w * (110f - 40f * Sin(t * 3f)));
                case MoveMotion.Flex:
                    return Pose(roll: 5f * w * Sin(t * 2f), armLeft: 10f, armRight: 10f + w * (100f + 20f * Sin(t * 4f)));
                default:
                    return MotionPose.Rest;
            }
        }

        static MotionPose Pose(float forward = 0f, float right = 0f, float up = 0f, float yaw = 0f, float pitch = 0f, float roll = 0f,
            float stretch = 1f, float armLeft = 10f, float armRight = 10f, float prop = 0f) =>
            new MotionPose(forward, right, up, yaw, pitch, roll, stretch, armLeft, armRight, prop);

        /// <summary>Laps on a circle that starts and ends on the spot and turns to its right, facing the way they run.</summary>
        static MotionPose Orbit(float p, float laps, float radius, float up, float roll, float arms, float prop)
        {
            var angle = 2.0 * Math.PI * laps * Smooth(p);
            return Pose(forward: radius * (float)Math.Sin(angle), right: radius * (1f - (float)Math.Cos(angle)), up: up,
                yaw: (float)(angle * 180.0 / Math.PI), roll: roll, armLeft: arms, armRight: arms, prop: prop);
        }

        /// <summary>0 at both ends of a card, 1 in the middle, with a quick ease in and out.</summary>
        static float Envelope(float p) => Smooth(Clamp01(Math.Min(p, 1f - p) * 6f));

        static float Window(float p, float from, float to) => Clamp01((p - from) / (to - from));

        static float Bump(float p, float from, float to) => p <= from || p >= to ? 0f : (float)Math.Sin(Math.PI * (p - from) / (to - from));

        /// <summary>0..1..0 once per unit, for repeated strokes (a drag, a throw).</summary>
        static float Pulse(float x) => 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * x);

        static float Smooth(float x) => x * x * (3f - 2f * x);

        static float Sin(float x) => (float)Math.Sin(x);

        static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
    }
}
