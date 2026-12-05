using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>Tiny shared meshes for the far backdrop (#407): a dome, a poplar and a gable roof, all unit sized with their base at y = 0.</summary>
    static class FarBackdropMeshes
    {
        static Mesh s_Dome;
        static Mesh s_Poplar;
        static Mesh s_Roof;
        static Mesh s_Pine;
        static Mesh s_Round;
        static Mesh s_Mound;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Dome = null;
            s_Poplar = null;
            s_Roof = null;
            s_Pine = null;
            s_Round = null;
            s_Mound = null;
        }

        /// <summary>Radius 1, height 1: a two-tier pine on a thin trunk, 7 sides.</summary>
        public static Mesh Pine => s_Pine != null ? s_Pine : s_Pine = Revolve(new[] { 0.08f, 0.08f, 1f, 0.6f, 0.8f, 0.3f, 0f }, new[] { 0f, 0.2f, 0.22f, 0.55f, 0.55f, 0.85f, 1f }, 7, "Pine");

        /// <summary>Radius 1, height 1: a round leafy tree on a thin trunk, 7 sides.</summary>
        public static Mesh Round => s_Round != null ? s_Round : s_Round = Revolve(new[] { 0.07f, 0.07f, 0.75f, 1f, 0.85f, 0.45f, 0f }, new[] { 0f, 0.3f, 0.4f, 0.62f, 0.82f, 0.96f, 1f }, 7, "Round tree");

        /// <summary>Radius 1, height 1: a soft hill.</summary>
        public static Mesh Dome => s_Dome != null ? s_Dome : s_Dome = Revolve(new[] { 1f, 0.92f, 0.7f, 0.38f, 0f }, new[] { 0f, 0.38f, 0.7f, 0.92f, 1f }, 12, "Far hill");

        /// <summary>Radius 1, height 1: a low rounded mound with a soft foot, for the town's park hills (walkable once flattened by its scale).</summary>
        public static Mesh Mound => s_Mound != null ? s_Mound : s_Mound = Revolve(new[] { 1f, 0.8f, 0.55f, 0.3f, 0f }, new[] { 0f, 0.22f, 0.62f, 0.9f, 1f }, 16, "Park hill");

        /// <summary>Radius 1, height 1: a narrow two-tier cone, six sides.</summary>
        public static Mesh Poplar => s_Poplar != null ? s_Poplar : s_Poplar = Revolve(new[] { 0.6f, 1f, 0.55f, 0f }, new[] { 0f, 0.3f, 0.75f, 1f }, 6, "Far poplar");

        /// <summary>A gable roof, width and depth 1, ridge along z, ridge height 1.</summary>
        public static Mesh Roof
        {
            get
            {
                if (s_Roof != null)
                {
                    return s_Roof;
                }

                Vector3 p0 = new Vector3(-0.5f, 0f, -0.5f), p1 = new Vector3(-0.5f, 0f, 0.5f);
                Vector3 p2 = new Vector3(0f, 1f, 0.5f), p3 = new Vector3(0f, 1f, -0.5f);
                Vector3 q0 = new Vector3(0.5f, 0f, -0.5f), q1 = new Vector3(0.5f, 0f, 0.5f);
                // Separate vertices per face, so the slopes and gables shade flat.
                var tris = new List<Vector3>
                {
                    p1, p2, p3, p1, p3, p0, // left slope
                    p3, p2, q1, q0, p3, q1, // right slope
                    p0, p3, q0, // front gable
                    q1, p2, p1, // back gable
                };
                s_Roof = new Mesh { name = "Far roof" };
                var indices = new int[tris.Count];
                for (var i = 0; i < indices.Length; i++)
                {
                    indices[i] = i;
                }

                s_Roof.SetVertices(tris);
                s_Roof.SetTriangles(indices, 0);
                s_Roof.RecalculateNormals();
                s_Roof.RecalculateBounds();
                return s_Roof;
            }
        }

        // Rings of (radius, height) round the y axis; a last radius of 0 is the tip. Smooth normals, outward clockwise faces.
        static Mesh Revolve(float[] radii, float[] heights, int sides, string name)
        {
            var vertices = new List<Vector3>();
            for (var k = 0; k < radii.Length; k++)
            {
                for (var i = 0; i < sides; i++)
                {
                    var angle = 2f * Mathf.PI * i / sides;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * radii[k], heights[k], Mathf.Sin(angle) * radii[k]));
                }
            }

            var indices = new List<int>();
            for (var k = 0; k < radii.Length - 1; k++)
            {
                for (var i = 0; i < sides; i++)
                {
                    int a = k * sides + i, b = k * sides + (i + 1) % sides, c = (k + 1) * sides + i, d = (k + 1) * sides + (i + 1) % sides;
                    indices.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            // Planar, one unit per radius like SurfaceSkin's scale-based tiling: without UVs a textured park hill showed one flat texel (tour 17).
            mesh.SetUVs(0, vertices.ConvertAll(v => new Vector2(v.x, v.z)));
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
