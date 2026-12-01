using System;

namespace CircusGame.Show
{
    /// <summary>
    /// Where a smoke ring is after some seconds and how wide it is. Mirrors the grey-box <c>SmokeRingEffect</c> (starts
    /// at 2.2 m/s, slows to a stop over 3 s, drifts up 0.15 m/s, radius 0.12 to 0.7 m), so the server can tell whether a
    /// second ring went through the first one. Keep the two in step if one is retuned.
    /// </summary>
    public static class SmokeRingFlight
    {
        public const float Lifetime = 3f;
        public const float StartSpeed = 2.2f;
        public const float RiseSpeed = 0.15f;
        public const float StartRadius = 0.12f;
        public const float EndRadius = 0.7f;

        /// <summary>Metres travelled forward after <paramref name="age"/> seconds (the integral of the slowing speed).</summary>
        public static float DistanceAt(float age)
        {
            age = Math.Max(0f, Math.Min(Lifetime, age));
            return StartSpeed * (age - age * age / (2f * Lifetime));
        }

        public static float RadiusAt(float age)
        {
            var t = Math.Max(0f, Math.Min(1f, age / Lifetime));
            return StartRadius + (EndRadius - StartRadius) * (float)Math.Sqrt(t);
        }

        /// <summary>The ring as a hoop at its age, or null when it has faded away.</summary>
        public static SmokeHoop? HoopAt(in SmokeRingShot shot, float age)
        {
            if (age < 0f || age >= Lifetime)
            {
                return null;
            }

            var distance = DistanceAt(age);
            return new SmokeHoop(shot.OriginX + shot.DirX * distance, shot.OriginY + shot.DirY * distance + RiseSpeed * age,
                shot.OriginZ + shot.DirZ * distance, shot.DirX, shot.DirY, shot.DirZ, RadiusAt(age));
        }
    }
}
