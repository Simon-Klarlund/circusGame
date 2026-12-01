using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>The wizard-dust paranoia sound (#41, TS-5), made in code like the other sounds: a faint, far-off two-tone siren.</summary>
    public static class WizardSounds
    {
        static AudioClip s_Siren;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Siren = null;

        public static AudioClip Siren => s_Siren != null ? s_Siren : s_Siren = MakeSiren();

        static AudioClip MakeSiren()
        {
            var data = SoundSynth.Buffer(2.4f);
            for (var round = 0; round < 3; round++)
            {
                var start = round * 0.8f;
                SoundSynth.Ping(data, start, 0.4f, 620f, 640f, 0.35f, 1.2f);
                SoundSynth.Ping(data, start + 0.4f, 0.4f, 820f, 800f, 0.35f, 1.2f);
            }

            SoundSynth.LowPass(data, 0.5f);
            return SoundSynth.Make("Wizard paranoia siren", data);
        }
    }
}
