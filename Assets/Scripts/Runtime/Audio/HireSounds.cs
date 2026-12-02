using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>The sound of Stefan being hired (POL-27), made in code: a rising "boing" and a little ta-da.</summary>
    public static class HireSounds
    {
        static AudioClip s_Cheer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Cheer = null;

        public static AudioClip Cheer => s_Cheer != null ? s_Cheer : s_Cheer = Make();

        static AudioClip Make()
        {
            var data = SoundSynth.Buffer(1.0f);
            SoundSynth.Ping(data, 0f, 0.25f, 220f, 520f, 0.5f, 3f);
            SoundSynth.Ping(data, 0.35f, 0.25f, 220f, 520f, 0.5f, 3f);
            SoundSynth.Ping(data, 0.65f, 0.3f, 660f, 660f, 0.35f, 4f);
            SoundSynth.Ping(data, 0.8f, 0.2f, 880f, 880f, 0.35f, 4f);
            return SoundSynth.Make("Stefan hired", data);
        }
    }
}
