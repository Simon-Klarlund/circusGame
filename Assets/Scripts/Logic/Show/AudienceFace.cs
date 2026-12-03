using System;

namespace CircusGame.Show
{
    /// <summary>One seated audience face: how high the brows sit, how they tilt (positive = angry, inner ends down) and how far the lids are closed.</summary>
    public readonly struct AudienceFaceState
    {
        /// <summary>Brow height over its rest place, in metres (can be negative).</summary>
        public readonly float BrowRaise;

        /// <summary>Tilt in degrees: positive angry (inner ends down), negative worried.</summary>
        public readonly float BrowTilt;

        /// <summary>0 = eyes wide open, 1 = shut.</summary>
        public readonly float LidClose;

        public AudienceFaceState(float browRaise, float browTilt, float lidClose)
        {
            BrowRaise = browRaise;
            BrowTilt = browTilt;
            LidClose = lidClose;
        }
    }

    /// <summary>
    /// Cheap expressions for the seated audience (#468), engine-free: brows and lids from the crowd mood and the current reaction, plus
    /// an occasional blink on each figure's own clock. A pure function, so the crowd allocates nothing per frame.
    /// </summary>
    public static class AudienceFace
    {
        public const float BlinkEvery = 4f;
        public const float BlinkSeconds = 0.14f;

        /// <summary>The face for a mood and reaction (null = none); <paramref name="t"/> is the figure's own phase in seconds.</summary>
        public static AudienceFaceState For(CrowdMood mood, CrowdReaction? reaction, float t)
        {
            float raise, tilt, lid;
            switch (reaction)
            {
                case CrowdReaction.Gasp:
                case CrowdReaction.Ooh:
                case CrowdReaction.Faint:
                    raise = 0.016f; tilt = -6f; lid = 0f; break;
                case CrowdReaction.Laugh:
                case CrowdReaction.Cheer:
                case CrowdReaction.Chant:
                case CrowdReaction.Encore:
                    raise = 0.008f; tilt = -4f; lid = 0.6f; break;
                case CrowdReaction.Boo:
                    raise = -0.006f; tilt = 18f; lid = 0.35f; break;
                case CrowdReaction.Whistle:
                    raise = 0.01f; tilt = -2f; lid = 0.2f; break;
                default:
                    switch (mood)
                    {
                        case CrowdMood.Hostile: raise = -0.006f; tilt = 14f; lid = 0.3f; break;
                        case CrowdMood.Murmur: raise = 0f; tilt = 0f; lid = 0.15f; break;
                        case CrowdMood.Applause: raise = 0.004f; tilt = -2f; lid = 0.05f; break;
                        case CrowdMood.Cheer: raise = 0.008f; tilt = -4f; lid = 0.3f; break;
                        default: raise = 0.01f; tilt = -5f; lid = 0.4f; break; // ovation
                    }

                    break;
            }

            return new AudienceFaceState(raise, tilt, Math.Max(lid, Blink(t)));
        }

        /// <summary>1 during a blink, else 0, with a different rhythm per figure through its phase.</summary>
        public static float Blink(float t)
        {
            var phase = t % BlinkEvery;
            if (phase < 0f)
            {
                phase += BlinkEvery;
            }

            return phase < BlinkSeconds ? 1f : 0f;
        }
    }
}
