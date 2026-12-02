using System;
using System.Collections.Generic;

namespace CircusGame.Character
{
    /// <summary>
    /// Soft low-poly stand-ins for Unity's primitives with the same sizes (sphere: 1 m wide, capsule and cylinder: 2 m tall and
    /// 1 m wide, cube: 1 m), so the old part scales keep working. The cube is a rounded box.
    /// </summary>
    public static class PrimitiveMeshes
    {
        public const int SphereLongitudes = 12;
        public const int SphereLatitudes = 8;
        const float k_BoxRadius = 0.1f;

        public static MeshData Sphere(int longitudes = SphereLongitudes, int latitudes = SphereLatitudes)
        {
            var rings = new List<LoftRing>();
            AddRings(rings, latitudes, 0f, 0, latitudes);
            return RingLoft.Build(rings, longitudes);
        }

        public static MeshData Capsule(int longitudes = SphereLongitudes, int latitudes = SphereLatitudes)
        {
            var rings = new List<LoftRing>();
            AddRings(rings, latitudes, -0.5f, 0, latitudes / 2);
            AddRings(rings, latitudes, 0.5f, latitudes / 2, latitudes);
            return RingLoft.Build(rings, longitudes);
        }

        public static MeshData Cylinder(int longitudes = SphereLongitudes) =>
            RingLoft.Build(new[] { new LoftRing(-1f, 0.5f, 0.5f), new LoftRing(1f, 0.5f, 0.5f) }, longitudes, true, true);

        // Latitude steps from the south pole (0) to the north pole (latitudes); latitudes must be even.
        static void AddRings(List<LoftRing> rings, int latitudes, float centre, int from, int to)
        {
            for (var i = from; i <= to; i++)
            {
                var phi = -Math.PI / 2 + i * Math.PI / latitudes;
                var radius = i == 0 || i == latitudes ? 0f : 0.5f * (float)Math.Cos(phi);
                rings.Add(new LoftRing(centre + 0.5f * (float)Math.Sin(phi), radius, radius));
            }
        }

        /// <summary>A 1 m box with soft bevelled edges, 108 triangles, welded so the shading is smooth.</summary>
        public static MeshData RoundedBox()
        {
            const float inner = 0.5f - k_BoxRadius;
            var stops = new[] { -0.5f, -inner, inner, 0.5f };
            var mesh = new MeshData();
            var ids = new int[4, 4, 4];
            for (var i = 0; i < 4; i++)
            {
                for (var j = 0; j < 4; j++)
                {
                    for (var k = 0; k < 4; k++)
                    {
                        var surface = i == 0 || i == 3 || j == 0 || j == 3 || k == 0 || k == 3;
                        if (!surface)
                        {
                            continue;
                        }

                        float px = stops[i], py = stops[j], pz = stops[k];
                        float qx = Clamp(px, inner), qy = Clamp(py, inner), qz = Clamp(pz, inner);
                        float dx = px - qx, dy = py - qy, dz = pz - qz;
                        var length = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                        var scale = length > 0f ? k_BoxRadius / length : 0f;
                        ids[i, j, k] = mesh.AddVertex(qx + dx * scale, qy + dy * scale, qz + dz * scale);
                    }
                }
            }

            for (var axis = 0; axis < 3; axis++)
            {
                foreach (var side in new[] { 0, 3 })
                {
                    for (var u = 0; u < 3; u++)
                    {
                        for (var v = 0; v < 3; v++)
                        {
                            int a = At(ids, axis, side, u, v), b = At(ids, axis, side, u + 1, v);
                            int c = At(ids, axis, side, u + 1, v + 1), d = At(ids, axis, side, u, v + 1);
                            AddOutward(mesh, a, b, c);
                            AddOutward(mesh, a, c, d);
                        }
                    }
                }
            }

            mesh.RecalculateNormals();
            return mesh;
        }

        static int At(int[,,] ids, int axis, int side, int u, int v) =>
            axis == 0 ? ids[side, u, v] : axis == 1 ? ids[u, side, v] : ids[u, v, side];

        static float Clamp(float value, float limit) => Math.Max(-limit, Math.Min(limit, value));

        // The box is convex around the origin, so the triangle faces outward when its normal points away from its centroid.
        static void AddOutward(MeshData mesh, int a, int b, int c)
        {
            float ux = mesh.X(b) - mesh.X(a), uy = mesh.Y(b) - mesh.Y(a), uz = mesh.Z(b) - mesh.Z(a);
            float vx = mesh.X(c) - mesh.X(a), vy = mesh.Y(c) - mesh.Y(a), vz = mesh.Z(c) - mesh.Z(a);
            float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
            var cx = mesh.X(a) + mesh.X(b) + mesh.X(c);
            var cy = mesh.Y(a) + mesh.Y(b) + mesh.Y(c);
            var cz = mesh.Z(a) + mesh.Z(b) + mesh.Z(c);
            if (nx * cx + ny * cy + nz * cz >= 0f)
            {
                mesh.AddTriangle(a, b, c);
            }
            else
            {
                mesh.AddTriangle(a, c, b);
            }
        }
    }
}
