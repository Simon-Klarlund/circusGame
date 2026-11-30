using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// Plays a one-shot clip as a 3D sound at a point in the world, with its own pitch and fall-off, so every player
    /// hears it from the right direction and distance. The master volume from the settings (UI-5) is applied by Unity
    /// to every source through <c>AudioListener.volume</c>, so nothing here needs to read it.
    /// </summary>
    public static class SpatialSound
    {
        public static void PlayAt(AudioClip clip, Vector3 position, float volume, float minDistance, float maxDistance, float pitch = 1f)
        {
            if (clip == null)
            {
                return;
            }

            var go = new GameObject($"Sound {clip.name}");
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            Configure(source, minDistance, maxDistance);
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume);
            source.pitch = Mathf.Max(0.1f, pitch);
            source.Play();
            Object.Destroy(go, clip.length / source.pitch + 0.2f);
        }

        /// <summary>Sets a source up as a fully 3D sound with a linear fall-off.</summary>
        public static void Configure(AudioSource source, float minDistance, float maxDistance)
        {
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
        }
    }
}
