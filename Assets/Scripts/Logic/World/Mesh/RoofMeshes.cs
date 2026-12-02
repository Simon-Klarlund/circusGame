using System;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>
    /// Roof solids for the stylised town (#437), each with its base on y = 0 and centred on the origin, ridge along X. They are
    /// convex before the small warps (a sagging ridge, a little tilt), so they stay closed. Shade runs from dark eaves and
    /// undersides to bright ridges, the hand-painted look of the characters.
    /// </summary>
    public static class RoofMeshes
    {
        /// <summary>Gable roof over <paramref name="span"/> (front to back) and <paramref name="length"/> (along the ridge): 26 triangles.</summary>
        public static MeshData Gable(float length, float span, float rise, float overhang, float thick, float sag, float tiltDegrees)
        {
            var m = new MeshData();
            var zEave = span * 0.5f + overhang;
            var half = length * 0.5f + overhang * 0.6f;
            var profile = new[] { (z: zEave, y: 0f), (z: 0f, y: rise), (z: -zEave, y: 0f), (z: -zEave, y: -thick), (z: zEave, y: -thick) };
            Extrude(m, profile, new[] { -half, 0f, half });
            return Finish(m, rise, sag, half, tiltDegrees);
        }

        /// <summary>Lean-to (one slope, high at the back, solid underneath so it closes the wall): 12 triangles.</summary>
        public static MeshData LeanTo(float length, float span, float rise, float overhang, float thick, float tiltDegrees)
        {
            var m = new MeshData();
            var zEave = span * 0.5f + overhang;
            var half = length * 0.5f + overhang * 0.6f;
            var profile = new[] { (z: zEave, y: 0f), (z: -zEave, y: rise), (z: -zEave, y: -thick), (z: zEave, y: -thick) };
            Extrude(m, profile, new[] { -half, half });
            return Finish(m, rise, 0f, half, tiltDegrees);
        }

        /// <summary>
        /// Hip roof with a fascia band under the eaves; a square footprint gives a spire (no ridge). 16 triangles, 14 for a spire.
        /// The longer side runs along X unless <paramref name="width"/> is the shorter one, then the ridge is turned.
        /// </summary>
        public static MeshData Hip(float width, float depth, float rise, float overhang, float thick, float tiltDegrees)
        {
            var turned = depth > width;
            var m = Hip(turned ? depth : width, turned ? width : depth, rise, overhang, thick);
            if (turned)
            {
                m.RotateY(90f);
            }

            return Finish(m, rise, 0f, 1f, tiltDegrees);
        }

        static MeshData Hip(float longSide, float shortSide, float rise, float overhang, float thick)
        {
            var m = new MeshData();
            float hw = longSide * 0.5f + overhang, hd = shortSide * 0.5f + overhang;
            var ridge = hw - hd;
            var a = new Pt(-hw, 0f, hd);
            var b = new Pt(hw, 0f, hd);
            var c = new Pt(hw, 0f, -hd);
            var d = new Pt(-hw, 0f, -hd);
            var a2 = new Pt(-hw, -thick, hd);
            var b2 = new Pt(hw, -thick, hd);
            var c2 = new Pt(hw, -thick, -hd);
            var d2 = new Pt(-hw, -thick, -hd);
            var inside = new Pt(0f, 0f, 0f);
            if (ridge > 0.05f)
            {
                var r1 = new Pt(-ridge, rise, 0f);
                var r2 = new Pt(ridge, rise, 0f);
                SolidShapes.Face(m, inside, true, 0.9f, a, b, r2, r1);
                SolidShapes.Face(m, inside, true, 0.9f, c, d, r1, r2);
                SolidShapes.Face(m, inside, true, 0.9f, b, c, r2);
                SolidShapes.Face(m, inside, true, 0.9f, d, a, r1);
            }
            else
            {
                var apex = new Pt(0f, rise, 0f);
                SolidShapes.Face(m, inside, true, 0.9f, a, b, apex);
                SolidShapes.Face(m, inside, true, 0.9f, b, c, apex);
                SolidShapes.Face(m, inside, true, 0.9f, c, d, apex);
                SolidShapes.Face(m, inside, true, 0.9f, d, a, apex);
            }

            SolidShapes.Face(m, inside, true, 0.9f, a, b, b2, a2);
            SolidShapes.Face(m, inside, true, 0.9f, b, c, c2, b2);
            SolidShapes.Face(m, inside, true, 0.9f, c, d, d2, c2);
            SolidShapes.Face(m, inside, true, 0.9f, d, a, a2, d2);
            SolidShapes.Face(m, inside, true, 0.9f, a2, b2, c2, d2);
            return m;
        }

        /// <summary>A flat roof with a chamfered parapet edge, 0.35 m tall: 44 triangles.</summary>
        public static MeshData Parapet(float width, float depth)
        {
            var m = new MeshData();
            SolidShapes.ChamferBox(m, 0f, -0.05f, 0f, width + 0.3f, 0.4f, depth + 0.3f, 0.07f, 0.9f);
            m.ScaleShade((x, y, z) => y < 0f ? 0.6f : 0.95f);
            m.RecalculateNormals();
            return m;
        }

        // Profile points are (z, y) in cyclic order; the solid is convex, so the faces are oriented from a point inside it.
        static void Extrude(MeshData m, (float z, float y)[] profile, float[] xs)
        {
            var inside = new Pt(0f, 0f, 0f);
            var n = profile.Length;
            for (var s = 0; s < xs.Length - 1; s++)
            {
                for (var e = 0; e < n; e++)
                {
                    var p0 = profile[e];
                    var p1 = profile[(e + 1) % n];
                    SolidShapes.Face(m, inside, true, 0.9f, new Pt(xs[s], p0.y, p0.z), new Pt(xs[s + 1], p0.y, p0.z),
                        new Pt(xs[s + 1], p1.y, p1.z), new Pt(xs[s], p1.y, p1.z));
                }
            }

            foreach (var x in new[] { xs[0], xs[xs.Length - 1] })
            {
                var cap = new Pt[n];
                for (var e = 0; e < n; e++)
                {
                    cap[e] = new Pt(x, profile[e].y, profile[e].z);
                }

                SolidShapes.Face(m, inside, true, 0.9f, cap);
            }
        }

        static MeshData Finish(MeshData m, float rise, float sag, float half, float tiltDegrees)
        {
            m.ScaleShade((x, y, z) => y < -0.01f ? 0.6f : 0.78f + 0.22f * Math.Min(1f, y / Math.Max(0.1f, rise)));
            if (sag > 0f)
            {
                m.Warp((x, y, z) =>
                {
                    var t = x / half;
                    return (0f, -sag * (1f - t * t), 0f);
                });
            }

            if (Math.Abs(tiltDegrees) > 0.001f)
            {
                m.RotateZ(tiltDegrees);
            }

            m.RecalculateNormals();
            return m;
        }
    }
}
