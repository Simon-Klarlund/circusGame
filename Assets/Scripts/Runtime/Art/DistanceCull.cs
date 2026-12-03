using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Hides far scenery (#442): a one-level LODGroup that drops its renderers once the camera is farther than a distance. The 2 km island
    /// has hundreds of buildings and props; past the fog's end they cost draw calls and show nothing. Call before static batching.
    /// </summary>
    static class DistanceCull
    {
        /// <summary>Camera field of view the LOD threshold is measured for (the formula uses tan(30 degrees) = 0.58, like the groves in CountrysideLevel).</summary>
        const float k_HalfFovTan = 0.58f;

        public static void Apply(GameObject go, Renderer[] renderers, float distance)
        {
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.01f, renderers) });
            group.RecalculateBounds();
            var threshold = Mathf.Clamp(group.size / (2f * distance * k_HalfFovTan), 0.002f, 0.5f);
            group.SetLODs(new[] { new LOD(threshold, renderers) });
        }

        /// <summary>
        /// Two levels (#449): <paramref name="near"/> (the detailed meshes) up to <paramref name="nearDistance"/>, then <paramref name="far"/> (the
        /// simple ones) up to <paramref name="cullDistance"/>, then nothing. A renderer may be in both lists (the plain walls are). Call before static batching.
        /// </summary>
        public static void ApplyLod(GameObject go, Renderer[] near, Renderer[] far, float nearDistance, float cullDistance)
        {
            if (near == null || near.Length == 0 || far == null || far.Length == 0)
            {
                Apply(go, near != null && near.Length > 0 ? near : far, cullDistance);
                return;
            }

            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.5f, near), new LOD(0.01f, far) });
            group.RecalculateBounds();
            var nearThreshold = Mathf.Clamp(group.size / (2f * nearDistance * k_HalfFovTan), 0.004f, 0.6f);
            var farThreshold = Mathf.Min(Mathf.Max(group.size / (2f * cullDistance * k_HalfFovTan), 0.001f), nearThreshold * 0.5f);
            group.SetLODs(new[] { new LOD(nearThreshold, near), new LOD(farThreshold, far) });
        }
    }
}
