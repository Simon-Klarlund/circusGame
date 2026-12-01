using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// A light wind for the big top (GFX-11): the flags on top of the tent poles swing and flutter a little, each a bit
    /// out of step with the others, so the yard never looks frozen. Only the flags' rotation changes; it is local
    /// decoration on every machine.
    /// </summary>
    public sealed class FlagWind : MonoBehaviour
    {
        const float k_SwingDegrees = 22f;
        const float k_FlutterDegrees = 5f;

        readonly List<(Transform Flag, Quaternion RestRotation, float Phase)> m_Flags = new List<(Transform, Quaternion, float)>();

        public void Initialize()
        {
            var arena = GameObject.Find("Show Arena");
            if (arena == null)
            {
                enabled = false;
                return;
            }

            var index = 0;
            foreach (Transform child in arena.transform)
            {
                if (child.name.StartsWith("Tent flag"))
                {
                    m_Flags.Add((child, child.localRotation, index++ * 1.37f));
                }
            }

            enabled = m_Flags.Count > 0;
        }

        void Update()
        {
            var time = Time.time;
            // A slow gust that comes and goes, shared by all flags, so they lean together now and then.
            var gust = 0.6f + 0.4f * Mathf.PerlinNoise(time * 0.15f, 0.7f);
            foreach (var (flag, rest, phase) in m_Flags)
            {
                if (flag == null)
                {
                    continue;
                }

                var swing = Mathf.Sin(time * 0.9f + phase) * k_SwingDegrees * gust;
                var flutter = (Mathf.PerlinNoise(time * 3f, phase) - 0.5f) * 2f * k_FlutterDegrees;
                flag.localRotation = rest * Quaternion.Euler(flutter, swing, 0f);
            }
        }
    }
}
