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
    }
}
