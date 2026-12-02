using CircusGame.Audio;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>The thunk of a mallet on a tent peg (#260), made in code and cached. A miss is a duller, shorter sound.</summary>
    public static class HammerSound
    {
        static AudioClip s_Good;
        static AudioClip s_Miss;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Good = s_Miss = null;
        }

        public static void Play(Vector3 position, bool good)
        {
            if (s_Good == null)
            {
                s_Good = Make("Peg hit", 150f, 0.9f);
                s_Miss = Make("Peg miss", 90f, 0.45f);
            }

            AudioSource.PlayClipAtPoint(good ? s_Good : s_Miss, position, good ? 0.7f : 0.4f);
        }

        static AudioClip Make(string name, float frequency, float volume)
        {
            var data = SoundSynth.Buffer(0.22f);
            SoundSynth.Ping(data, 0f, 0.2f, frequency * 1.6f, frequency * 0.5f, volume, 12f);
            SoundSynth.Ping(data, 0f, 0.05f, frequency * 6f, frequency * 3f, volume * 0.35f, 30f);
            return SoundSynth.Make(name, data);
        }
    }
}
