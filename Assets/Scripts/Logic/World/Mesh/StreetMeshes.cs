using System;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>
    /// Fences and garden walls of the town (#437), lying along X and centred on the origin. The collider stays the old thin box;
    /// these are only what you see. About 17 triangles per metre of fence.
    /// </summary>
    public static class StreetMeshes
    {
        /// <summary>Wooden fence: capped posts about every 2.5 m, two rails and pickets (alternating shade) on both faces.</summary>
        public static MeshData Fence(float length, float height, float thickness)
        {
            var m = new MeshData();
            var spans = Math.Max(1, (int)Math.Round(length / 2.5f));
            var step = length / spans;
            const float post = 0.18f;
            for (var i = 0; i <= spans; i++)
            {
                var x = -length * 0.5f + i * step;
                SolidShapes.Block(m, x, 0f, 0f, post, height + 0.1f, post, 0.8f, false);
                SolidShapes.Pyramid(m, x, height + 0.1f, 0f, post + 0.06f, post + 0.06f, 0.1f, 0.95f);
            }

            var half = thickness * 0.5f;
            foreach (var f in new[] { WallFrame.FrontWall(thickness * 0.9f), WallFrame.BackWall(thickness * 0.9f) })
            {
                SolidShapes.Stripes(m, f, -length * 0.5f + 0.1f, length * 0.5f - 0.1f, 0.08f, height * 0.94f, 0f, 0.6f, 0.92f, 0.68f);
            }

            foreach (var level in new[] { 0.28f, 0.72f })
            {
                SolidShapes.Block(m, 0f, height * level, 0f, length, 0.07f, half * 3f, 0.78f);
            }

            m.RecalculateNormals();
            return m;
        }

        /// <summary>Plastered garden wall with a chamfered cap and a pilaster about every 4 m.</summary>
        public static MeshData GardenWall(float length, float height, float thickness)
        {
            var m = new MeshData();
            SolidShapes.ChamferBox(m, 0f, 0f, 0f, length, height - 0.12f, thickness, 0.04f, 0.88f);
            SolidShapes.ChamferBox(m, 0f, height - 0.14f, 0f, length + 0.06f, 0.14f, thickness + 0.12f, 0.04f, 0.98f);
            var spans = Math.Max(1, (int)Math.Round(length / 4f));
            var step = length / spans;
            for (var i = 0; i <= spans; i++)
            {
                SolidShapes.Block(m, -length * 0.5f + i * step, 0f, 0f, 0.34f, height + 0.04f, thickness + 0.16f, 0.92f, false);
            }

            // Dirt splashes climb from the ground.
            m.ScaleShade((x, y, z) => 0.72f + 0.28f * Math.Min(1f, y / 0.6f));
            m.RecalculateNormals();
            return m;
        }
    }
}
