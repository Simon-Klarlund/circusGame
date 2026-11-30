using UnityEngine;
using Random = System.Random;

namespace CircusGame.Audio
{
    /// <summary>
    /// The night factory's sounds, made in code and cached: stirring the blending bowl, rolling paper rustle, the snap of
    /// a finished pack and the thud of something put down on the workbench.
    /// </summary>
    public static class FactorySounds
    {
        static AudioClip s_Stir;
        static AudioClip s_Rustle;
        static AudioClip s_PackSnap;
        static AudioClip s_Thud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Stir = s_Rustle = s_PackSnap = s_Thud = null;
        }

        public static AudioClip BowlStir => s_Stir != null ? s_Stir : s_Stir = MakeStir();

        public static AudioClip PaperRustle => s_Rustle != null ? s_Rustle : s_Rustle = MakeRustle();

        public static AudioClip PackSnap => s_PackSnap != null ? s_PackSnap : s_PackSnap = MakeSnap();

        public static AudioClip WorkbenchThud => s_Thud != null ? s_Thud : s_Thud = MakeThud();

        static AudioClip MakeStir()
        {
            // A wooden spoon going round a bowl of dry tobacco: swishing noise swells with small knocks on the rim.
            var random = new Random(501);
            var data = SoundSynth.Buffer(1.1f);
            for (var lap = 0; lap < 3; lap++)
            {
                var swish = SoundSynth.Buffer(1.1f);
                SoundSynth.Burst(swish, random, lap * 0.33f, 0.33f, 0.7f);
                SoundSynth.HighPass(swish, 0.4f);
                SoundSynth.LowPass(swish, 0.3f);
                SoundSynth.Swell(swish, lap * 0.33f, 0.33f);
                for (var i = 0; i < data.Length; i++)
                {
                    data[i] += swish[i];
                }

                SoundSynth.Ping(data, lap * 0.33f + 0.05f, 0.05f, 900f + lap * 60f, 700f, 0.18f, 6f);
            }

            return SoundSynth.Make("Blending bowl stir", data);
        }

        static AudioClip MakeRustle()
        {
            // Dry paper: lots of tiny high clicks that swell and fade.
            var random = new Random(502);
            var data = SoundSynth.Buffer(0.7f);
            for (var c = 0; c < 60; c++)
            {
                var start = (float)random.NextDouble() * 0.65f;
                var hump = Mathf.Sin(start / 0.65f * Mathf.PI);
                SoundSynth.Burst(data, random, start, 0.004f + (float)random.NextDouble() * 0.012f, 0.3f * hump + 0.05f);
            }

            SoundSynth.HighPass(data, 0.65f);
            SoundSynth.Gain(data, 1.4f);
            return SoundSynth.Make("Paper rustle", data);
        }

        static AudioClip MakeSnap()
        {
            // The little cardboard lid of a pack shutting: a sharp crack then a dull knock.
            var random = new Random(503);
            var data = SoundSynth.Buffer(0.4f);
            SoundSynth.Burst(data, random, 0f, 0.015f, 0.9f);
            SoundSynth.HighPass(data, 0.5f);
            SoundSynth.Ping(data, 0f, 0.02f, 2600f, 1800f, 0.35f, 4f);
            SoundSynth.Ping(data, 0.06f, 0.12f, 320f, 200f, 0.4f, 6f);
            return SoundSynth.Make("Pack snap", data);
        }

        static AudioClip MakeThud()
        {
            var random = new Random(504);
            var data = SoundSynth.Buffer(0.4f);
            SoundSynth.Ping(data, 0f, 0.25f, 120f, 65f, 0.8f, 6f);
            SoundSynth.Burst(data, random, 0f, 0.07f, 0.45f);
            SoundSynth.LowPass(data, 0.3f);
            SoundSynth.Gain(data, 1.4f);
            return SoundSynth.Make("Workbench thud", data);
        }
    }
}
