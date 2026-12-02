using System;

namespace CircusGame.Character
{
    /// <summary>
    /// Pure animation curves for picking things up and for townsfolk reacting to a chat (GFX-27). Each curve takes the
    /// time since the event started and returns 0 or the rest value once it is over, so views can run them without state.
    /// </summary>
    public static class InteractionMotion
    {
        /// <summary>Seconds a picked-up item takes to settle in the hand.</summary>
        public const float PickupSeconds = 0.3f;

        /// <summary>Seconds a townsperson's nod and hop last.</summary>
        public const float NodSeconds = 0.7f;

        /// <summary>Metres an item rises from below the hand while it settles.</summary>
        public const float PickupLift = 0.25f;

        /// <summary>Scale of a picked-up item: pops past 1 and settles back (overshoot), 1 when done.</summary>
        public static float PickupScale(float seconds)
        {
            var t = Clamp01(seconds / PickupSeconds);
            if (t >= 1f)
            {
                return 1f;
            }

            // Back-ease-out: overshoots to about 1.1 around two thirds in.
            const float c = 1.9f;
            var u = t - 1f;
            return Math.Max(0.01f, 1f + (c + 1f) * u * u * u + c * u * u);
        }

        /// <summary>Metres the item still has to rise to reach the hand: <see cref="PickupLift"/> at the start, 0 when done.</summary>
        public static float PickupOffset(float seconds)
        {
            var t = Clamp01(seconds / PickupSeconds);
            var u = 1f - t;
            return PickupLift * u * u;
        }

        /// <summary>Head pitch in degrees (positive = looking down): two quick nods that fade out.</summary>
        public static float NodPitch(float seconds)
        {
            var t = Clamp01(seconds / NodSeconds);
            if (t >= 1f)
            {
                return 0f;
            }

            return 14f * (float)Math.Sin(t * Math.PI * 4f) * (1f - t);
        }

        /// <summary>Metres of a small hop that goes with the first nod, 0 when done.</summary>
        public static float NodHop(float seconds)
        {
            var t = Clamp01(seconds / (NodSeconds * 0.5f));
            return t >= 1f ? 0f : 0.06f * (float)Math.Sin(t * Math.PI);
        }

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
