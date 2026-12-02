using UnityEngine;
using Random = System.Random;

namespace CircusGame.Audio
{
    /// <summary>
    /// The lot setup's sounds, made in code and cached: a mallet on a tent peg (POL-30) and the short brass fanfare when
    /// the big top stands (POL-31).
    /// </summary>
    public static class LotSounds
    {
        static AudioClip s_PegHit;
        static AudioClip s_Fanfare;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_PegHit = s_Fanfare = null;
        }

        public static AudioClip PegHit => s_PegHit != null ? s_PegHit : s_PegHit = MakePegHit();

        public static AudioClip Fanfare => s_Fanfare != null ? s_Fanfare : s_Fanfare = MakeFanfare();

        static AudioClip MakePegHit()
        {
            // A wooden mallet on a peg: a dull knock with a short woody ring and a bit of ground thud.
            var random = new Random(601);
            var data = SoundSynth.Buffer(0.35f);
            SoundSynth.Burst(data, random, 0f, 0.05f, 0.8f);
            SoundSynth.LowPass(data, 0.5f);
            SoundSynth.Ping(data, 0f, 0.18f, 420f, 300f, 0.5f, 9f);
            SoundSynth.Ping(data, 0f, 0.3f, 90f, 55f, 0.6f, 6f);
            return SoundSynth.Make("Tent peg hit", data);
        }

        static AudioClip MakeFanfare()
        {
            // Ta-da: three quick rising brass notes and a held top note (C, E, G, C).
            var data = SoundSynth.Buffer(1.6f);
            float[] notes = { 262f, 330f, 392f, 523f };
            for (var i = 0; i < notes.Length; i++)
            {
                var start = i * 0.13f;
                var length = i == notes.Length - 1 ? 1.1f : 0.14f;
                SoundSynth.Harmonic(data, start, length, notes[i], 0.22f, 7);
                SoundSynth.Harmonic(data, start, length, notes[i] * 1.5f, 0.07f, 5);
            }

            SoundSynth.LowPass(data, 0.25f);
            return SoundSynth.Make("Tent fanfare", data);
        }
    }
}
