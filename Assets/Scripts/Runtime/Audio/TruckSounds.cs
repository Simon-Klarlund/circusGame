using UnityEngine;
using Random = System.Random;

namespace CircusGame.Audio
{
    /// <summary>
    /// The truck's sounds, made in code and cached: an engine loop (played faster for higher revs), start and stop,
    /// horn, tyre squeal, and the cab door and bed seat sounds. Clips are made on first use.
    /// </summary>
    public static class TruckSounds
    {
        /// <summary>Firing frequency of the engine loop at pitch 1. The loop holds a whole number of cycles, so it never clicks.</summary>
        const float k_EngineHz = 38f;

        static AudioClip s_Engine;
        static AudioClip s_Start;
        static AudioClip s_Stop;
        static AudioClip s_Horn;
        static AudioClip s_CircusHorn;
        static AudioClip s_Skid;
        static AudioClip s_DoorOpen;
        static AudioClip s_DoorClose;
        static AudioClip s_SeatThump;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Engine = s_Start = s_Stop = s_Horn = s_CircusHorn = s_Skid = s_DoorOpen = s_DoorClose = s_SeatThump = null;
        }

        public static AudioClip EngineLoop => s_Engine != null ? s_Engine : s_Engine = MakeEngine();

        public static AudioClip Start => s_Start != null ? s_Start : s_Start = MakeStart();

        public static AudioClip Stop => s_Stop != null ? s_Stop : s_Stop = MakeStop();

        public static AudioClip Horn => s_Horn != null ? s_Horn : s_Horn = MakeHorn();

        /// <summary>The bought circus horn (#79, TR-4): a rising, slightly out-of-tune trumpet.</summary>
        public static AudioClip CircusHorn => s_CircusHorn != null ? s_CircusHorn : s_CircusHorn = MakeCircusHorn();

        public static AudioClip SkidLoop => s_Skid != null ? s_Skid : s_Skid = MakeSkid();

        public static AudioClip DoorOpen => s_DoorOpen != null ? s_DoorOpen : s_DoorOpen = MakeDoor(false);

        public static AudioClip DoorClose => s_DoorClose != null ? s_DoorClose : s_DoorClose = MakeDoor(true);

        public static AudioClip SeatThump => s_SeatThump != null ? s_SeatThump : s_SeatThump = MakeSeatThump();

        static AudioClip MakeEngine()
        {
            // One second, so k_EngineHz whole cycles: a lumpy diesel made of the firing tone and its first harmonics.
            var data = SoundSynth.Buffer(1f);
            for (var i = 0; i < data.Length; i++)
            {
                var t = (float)i / SoundSynth.Rate;
                var sample = 0f;
                for (var h = 1; h <= 6; h++)
                {
                    sample += Mathf.Sin(2f * Mathf.PI * k_EngineHz * h * t + h * 0.7f) / (h * 0.9f);
                }

                sample += 0.8f * Mathf.Sin(2f * Mathf.PI * (k_EngineHz * 0.5f) * t);
                var lump = 1f + 0.35f * Mathf.Sin(2f * Mathf.PI * 4f * t);
                data[i] = sample * lump * 0.22f;
            }

            return SoundSynth.Make("Truck engine", data);
        }

        static AudioClip MakeStart()
        {
            // Cranking: slow thumps that speed up and catch.
            var random = new Random(301);
            var data = SoundSynth.Buffer(1.7f);
            var time = 0f;
            while (time < 1.5f)
            {
                var progress = time / 1.5f;
                SoundSynth.Ping(data, time, 0.09f, 90f, 45f, 0.5f, 5f);
                SoundSynth.Burst(data, random, time, 0.05f, 0.25f);
                time += Mathf.Lerp(0.22f, 0.07f, progress * progress);
            }

            SoundSynth.LowPass(data, 0.3f);
            SoundSynth.Gain(data, 1.6f);
            return SoundSynth.Make("Truck start", data);
        }

        static AudioClip MakeStop()
        {
            // The engine coughs, sputters and dies.
            var random = new Random(302);
            var data = SoundSynth.Buffer(1.2f);
            var time = 0f;
            var gap = 0.08f;
            while (time < 1f)
            {
                SoundSynth.Ping(data, time, 0.1f, 80f, 50f, 0.5f, 5f);
                SoundSynth.Burst(data, random, time, 0.04f, 0.2f);
                time += gap;
                gap *= 1.35f;
            }

            SoundSynth.LowPass(data, 0.3f);
            SoundSynth.Gain(data, 1.6f);
            return SoundSynth.Make("Truck stop", data);
        }

        static AudioClip MakeHorn()
        {
            // Two reedy notes a third apart, like an old lorry horn.
            var data = SoundSynth.Buffer(0.7f);
            SoundSynth.Harmonic(data, 0f, 0.65f, 330f, 0.35f, 9);
            SoundSynth.Harmonic(data, 0f, 0.65f, 416f, 0.35f, 9);
            return SoundSynth.Make("Truck horn", data);
        }

        static AudioClip MakeCircusHorn()
        {
            // Three quick notes going up, the last one held, each a little flat or sharp.
            var data = SoundSynth.Buffer(0.9f);
            SoundSynth.Harmonic(data, 0f, 0.18f, 392f, 0.35f, 6);
            SoundSynth.Harmonic(data, 0.2f, 0.18f, 494f, 0.35f, 6);
            SoundSynth.Harmonic(data, 0.4f, 0.5f, 598f, 0.35f, 6);
            return SoundSynth.Make("Circus horn", data);
        }

        static AudioClip MakeSkid()
        {
            // A band of noise with a slow wobble, which sounds like rubber squealing on gravel.
            var random = new Random(303);
            var data = SoundSynth.Buffer(1.3f);
            for (var i = 0; i < data.Length; i++)
            {
                data[i] = SoundSynth.Noise(random);
            }

            SoundSynth.HighPass(data, 0.55f);
            SoundSynth.LowPass(data, 0.5f);
            for (var i = 0; i < data.Length; i++)
            {
                var t = (float)i / SoundSynth.Rate;
                data[i] *= 0.45f * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 7f * t)) + 0.2f * Mathf.Sin(2f * Mathf.PI * 1180f * t);
            }

            return SoundSynth.Make("Truck skid", SoundSynth.MakeLoopable(data, 0.15f));
        }

        static AudioClip MakeDoor(bool close)
        {
            var random = new Random(close ? 311 : 312);
            var data = SoundSynth.Buffer(0.6f);
            if (close)
            {
                // Heavy thud, then the latch.
                SoundSynth.Ping(data, 0f, 0.25f, 110f, 60f, 0.7f, 6f);
                SoundSynth.Burst(data, random, 0f, 0.12f, 0.5f);
                SoundSynth.LowPass(data, 0.35f);
                SoundSynth.Ping(data, 0.1f, 0.04f, 1900f, 1500f, 0.25f, 4f);
            }
            else
            {
                // Latch click, then a short rusty creak.
                SoundSynth.Ping(data, 0f, 0.03f, 2100f, 1700f, 0.3f, 4f);
                SoundSynth.Ping(data, 0.05f, 0.3f, 280f, 410f, 0.18f, 2f);
                SoundSynth.Swell(data, 0.05f, 0.3f);
                SoundSynth.Burst(data, random, 0.05f, 0.25f, 0.06f);
            }

            return SoundSynth.Make(close ? "Truck door close" : "Truck door open", data);
        }

        static AudioClip MakeSeatThump()
        {
            // Boots on planks plus a creak of the load bed.
            var random = new Random(313);
            var data = SoundSynth.Buffer(0.45f);
            SoundSynth.Ping(data, 0f, 0.2f, 140f, 80f, 0.6f, 7f);
            SoundSynth.Burst(data, random, 0f, 0.08f, 0.4f);
            SoundSynth.LowPass(data, 0.3f);
            SoundSynth.Ping(data, 0.08f, 0.25f, 210f, 170f, 0.08f, 3f);
            return SoundSynth.Make("Truck bed thump", data);
        }
    }
}
