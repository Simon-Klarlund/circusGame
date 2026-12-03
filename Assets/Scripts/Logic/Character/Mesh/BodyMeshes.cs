using System;
using System.Collections.Generic;

namespace CircusGame.Character
{
    /// <summary>
    /// The engine-free low-poly meshes of a character (GFX-31): torso with chest, waist and hips, neck, arms and legs with
    /// elbows and knees, hands with a thumb, boots, a head with jaw, chin, brow ridge, nose and ears, and the chunky beard
    /// shapes. Everything is in metres in the rig's local space (feet on y = 0, hip at <see cref="HipHeight"/>, the face along +Z).
    /// Limbs are 1 m long along -Y (scale Y to the bone length). Runtime builds each once per build and caches it.
    /// Exaggerated proportions on purpose: big nose and chin, strong brow, pointy ears, big hands and forearms, chunky boots.
    /// </summary>
    public static class BodyMeshes
    {
        public const float HipHeight = 0.74f;
        public const float ShoulderHeight = 1.27f;
        public const float UpperArmLength = 0.29f;
        public const float ForearmLength = 0.27f;
        public const float ThighLength = 0.36f;
        public const float ShinLength = 0.30f;
        public const float BootHeight = 0.08f;
        public const float HeadHeight = 1.6f;

        const int k_BodySegments = 24;
        const int k_LimbSegments = 16;
        const int k_SmallSegments = 12;

        // Every body loft gets a smooth ring between its given rings, and twice the segments round (#472, PT3-1: 3 to 5x the polygons).
        static MeshData Loft(IReadOnlyList<LoftRing> rings, int segments, bool capFirst = false, bool capLast = false) =>
            RingLoft.Build(RingLoft.Subdivide(rings), segments, capFirst, capLast);

        // The y heights of the torso rings, from the hips up to the neck base.
        static readonly float[] k_TorsoY = { 0.60f, 0.70f, 0.82f, 0.95f, 1.08f, 1.20f, 1.30f, 1.39f, 1.46f };
        static readonly float[] k_TorsoShade = { 0.70f, 0.85f, 0.80f, 0.90f, 1.00f, 0.95f, 0.90f, 0.80f, 0.70f };
        static readonly float[] k_BellyWeight = { 0f, 0.3f, 1f, 1f, 0.5f, 0f, 0f, 0f, 0f };

        static LoftRing[] TorsoRings(BodyDims d, float inflate)
        {
            var mid = (d.WaistRx + d.ChestRx) * 0.5f;
            var rx = new[] { d.HipRx * 0.85f, d.HipRx, d.WaistRx, mid, d.ChestRx, (d.ChestRx + d.ShoulderRx) * 0.5f, d.ShoulderRx, d.ShoulderRx * 0.6f, 0.09f };
            var rz = new[]
            {
                d.WaistRz * 0.9f, d.WaistRz, d.WaistRz, (d.WaistRz + d.ChestRz) * 0.5f, d.ChestRz, d.ChestRz, d.ChestRz * 0.85f, d.ChestRz * 0.6f, 0.075f,
            };
            var rings = new LoftRing[k_TorsoY.Length];
            for (var i = 0; i < rings.Length; i++)
            {
                var bulge = d.Belly * k_BellyWeight[i];
                rings[i] = new LoftRing(k_TorsoY[i], rx[i] + inflate, rz[i] + bulge + inflate, 0f, bulge * 0.9f, k_TorsoShade[i]);
            }

            return rings;
        }

        /// <summary>The torso's half-width, half-depth and forward offset at height <paramref name="y"/> (clamped to the torso).</summary>
        public static void TorsoAt(BodyBuild build, float y, out float rx, out float rz, out float cz)
        {
            var rings = TorsoRings(BodyBuilds.Dims(build), 0f);
            y = Math.Max(rings[0].Y, Math.Min(rings[rings.Length - 1].Y, y));
            for (var i = 0; i + 1 < rings.Length; i++)
            {
                if (y <= rings[i + 1].Y)
                {
                    var t = (y - rings[i].Y) / (rings[i + 1].Y - rings[i].Y);
                    rx = Lerp(rings[i].Rx, rings[i + 1].Rx, t);
                    rz = Lerp(rings[i].Rz, rings[i + 1].Rz, t);
                    cz = Lerp(rings[i].Cz, rings[i + 1].Cz, t);
                    return;
                }
            }

            var last = rings[rings.Length - 1];
            rx = last.Rx;
            rz = last.Rz;
            cz = last.Cz;
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;

        public static MeshData Torso(BodyBuild build) => Loft(TorsoRings(BodyBuilds.Dims(build), 0f), k_BodySegments, true, true);

        /// <summary>A slightly bigger copy of the torso for costumes and sleeves to wear over it.</summary>
        public static MeshData TorsoShell(BodyBuild build) => Loft(TorsoRings(BodyBuilds.Dims(build), 0.014f), k_BodySegments, true, true);

        /// <summary>The hips in trousers, between the torso and the legs.</summary>
        public static MeshData Pelvis(BodyBuild build) => Band(build, 0.58f, 0.80f, 0.012f, 0.75f);

        public static MeshData Belt(BodyBuild build) => Band(build, 0.80f, 0.865f, 0.024f, 0.85f);

        public static MeshData Buckle(BodyBuild build)
        {
            TorsoAt(build, 0.83f, out _, out var rz, out var cz);
            return PrimitiveMeshes.RoundedBox().Scale(0.075f, 0.06f, 0.02f).Translate(0f, 0.833f, cz + rz + 0.03f);
        }

        static MeshData Band(BodyBuild build, float y0, float y1, float inflate, float shade)
        {
            var rings = new List<LoftRing>();
            const int steps = 3;
            for (var i = 0; i <= steps; i++)
            {
                var y = Lerp(y0, y1, i / (float)steps);
                TorsoAt(build, y, out var rx, out var rz, out var cz);
                rings.Add(new LoftRing(y, rx + inflate, rz + inflate, 0f, cz, shade));
            }

            return Loft(rings, k_BodySegments, true, true);
        }

        /// <summary>Neck, from y = 0 (base, place it at 1.40) up into the head.</summary>
        public static MeshData Neck(BodyBuild build)
        {
            var r = BodyBuilds.Dims(build).NeckR;
            return Loft(new[]
            {
                new LoftRing(0f, r * 1.15f, r * 1.05f, 0f, 0f, 0.7f),
                new LoftRing(0.06f, r, r, 0f, 0f, 0.8f),
                new LoftRing(0.17f, r * 0.95f, r * 0.95f, 0f, 0.01f, 0.85f),
            }, k_SmallSegments, true, true);
        }

        /// <summary>Shoulder to elbow, 1 m long down -Y, with a bicep and a rounded elbow.</summary>
        public static MeshData UpperArm(BodyBuild build)
        {
            var r = BodyBuilds.Dims(build).UpperArmR;
            return Loft(new[]
            {
                new LoftRing(0f, r * 0.75f, r * 0.75f, 0f, 0f, 0.8f),
                new LoftRing(-0.08f, r, r * 0.95f, 0f, 0f, 0.85f),
                new LoftRing(-0.45f, r * 1.08f, r * 1.02f, 0f, 0f, 0.95f),
                new LoftRing(-0.9f, r * 0.82f, r * 0.8f, 0f, -0.004f, 0.88f),
                new LoftRing(-1f, r * 0.62f, r * 0.62f, 0f, 0f, 0.8f),
            }, k_LimbSegments, true, true);
        }

        /// <summary>Elbow to wrist, 1 m long down -Y, with a big forearm.</summary>
        public static MeshData Forearm(BodyBuild build)
        {
            var r = BodyBuilds.Dims(build).ForearmR;
            return Loft(new[]
            {
                new LoftRing(0f, r * 0.7f, r * 0.7f, 0f, 0f, 0.8f),
                new LoftRing(-0.08f, r * 0.95f, r * 0.95f, 0f, 0f, 0.85f),
                new LoftRing(-0.3f, r * 1.18f, r * 1.1f, 0f, 0f, 1.0f),
                new LoftRing(-0.7f, r * 0.88f, r * 0.85f, 0f, 0f, 0.92f),
                new LoftRing(-1f, r * 0.66f, r * 0.66f, 0f, 0f, 0.85f),
            }, k_LimbSegments, true, true);
        }

        /// <summary>A sleeve cuff that goes round the wrist end of <see cref="Forearm"/> (same unit coordinates).</summary>
        public static MeshData Cuff(BodyBuild build)
        {
            var r = BodyBuilds.Dims(build).ForearmR;
            return Loft(new[]
            {
                new LoftRing(-0.78f, r * 0.98f, r * 0.96f, 0f, 0f, 0.8f),
                new LoftRing(-0.8f, r * 1.04f, r * 1.02f, 0f, 0f, 0.95f),
                new LoftRing(-0.98f, r * 0.96f, r * 0.94f, 0f, 0f, 0.95f),
                new LoftRing(-1f, r * 0.8f, r * 0.8f, 0f, 0f, 0.7f),
            }, k_LimbSegments, true, true);
        }

        /// <summary>Hip to knee, 1 m long down -Y.</summary>
        public static MeshData Thigh(BodyBuild build)
        {
            var d = BodyBuilds.Dims(build);
            return Loft(new[]
            {
                new LoftRing(0f, d.ThighR * 0.8f, d.ThighR * 0.8f, 0f, 0f, 0.75f),
                new LoftRing(-0.06f, d.ThighR, d.ThighR, 0f, 0f, 0.85f),
                new LoftRing(-0.4f, d.ThighR * 0.95f, d.ThighR * 0.97f, 0f, 0f, 0.95f),
                new LoftRing(-0.92f, d.KneeR, d.KneeR, 0f, 0.004f, 0.95f),
                new LoftRing(-1f, d.KneeR * 0.8f, d.KneeR * 0.8f, 0f, 0f, 0.8f),
            }, k_LimbSegments, true, true);
        }

        /// <summary>Knee to ankle in a flared trouser leg, 1 m long down -Y.</summary>
        public static MeshData Shin(BodyBuild build)
        {
            var d = BodyBuilds.Dims(build);
            return Loft(new[]
            {
                new LoftRing(0f, d.KneeR * 0.85f, d.KneeR * 0.85f, 0f, 0f, 0.75f),
                new LoftRing(-0.08f, d.KneeR, d.KneeR, 0f, 0.004f, 0.9f),
                new LoftRing(-0.4f, d.KneeR * 0.86f, d.KneeR * 0.86f, 0f, 0f, 0.92f),
                new LoftRing(-0.85f, d.HemR * 0.88f, d.HemR * 0.88f, 0f, 0f, 0.92f),
                new LoftRing(-1f, d.HemR, d.HemR, 0f, 0f, 0.7f),
            }, k_LimbSegments, true, true);
        }

        /// <summary>A chunky boot with its origin at the ankle: heel behind, toe along +Z, sole at y = -<see cref="BootHeight"/>.</summary>
        public static MeshData Boot()
        {
            // Lofted along Y and then turned so Y becomes +Z; a ring's Cz moves its centre down by Cz.
            return Loft(new[]
            {
                new LoftRing(-0.07f, 0.045f, 0.05f, 0f, 0.03f, 0.7f),
                new LoftRing(-0.03f, 0.062f, 0.065f, 0f, 0.015f, 0.85f),
                new LoftRing(0.04f, 0.066f, 0.05f, 0f, 0.03f, 0.9f),
                new LoftRing(0.15f, 0.07f, 0.04f, 0f, 0.04f, 0.95f),
                new LoftRing(0.26f, 0.06f, 0.035f, 0f, 0.045f, 1.0f),
                new LoftRing(0.31f, 0.04f, 0.028f, 0f, 0.05f, 0.9f),
            }, k_LimbSegments, true, true).RotateX(90f);
        }

        /// <summary>The dark flat sole under <see cref="Boot"/>.</summary>
        public static MeshData BootSole() => PrimitiveMeshes.RoundedBox().Scale(0.15f, 0.026f, 0.4f).Translate(0f, -BootHeight + 0.008f, 0.1f);

        /// <summary>The dark toe cap at the tip of <see cref="Boot"/>.</summary>
        public static MeshData ToeCap() => PrimitiveMeshes.Sphere(k_SmallSegments, 6).Scale(0.125f, 0.075f, 0.11f).Translate(0f, -0.04f, 0.245f);

        /// <summary>
        /// A big hand for the left side: palm and mitten fingers pointing down -Y, the thumb forward and inward, centred on the
        /// palm. Use <see cref="MeshData.Mirrored"/> for the right hand.
        /// </summary>
        public static MeshData Hand()
        {
            var palm = Loft(new[]
            {
                new LoftRing(0.035f, 0.036f, 0.022f, 0f, 0f, 0.8f),
                new LoftRing(0.0f, 0.052f, 0.03f, 0f, 0f, 1.0f),
                new LoftRing(-0.05f, 0.054f, 0.028f, 0f, 0f, 0.95f),
                new LoftRing(-0.105f, 0.046f, 0.022f, 0f, 0f, 0.9f),
                new LoftRing(-0.14f, 0.028f, 0.015f, 0f, 0f, 0.95f),
            }, k_SmallSegments, true, true);
            var thumb = Loft(new[]
            {
                new LoftRing(0f, 0.016f, 0.016f, 0f, 0f, 0.85f),
                new LoftRing(-0.03f, 0.019f, 0.018f, 0f, 0f, 0.95f),
                new LoftRing(-0.065f, 0.013f, 0.012f, 0f, 0f, 1.0f),
            }, k_SmallSegments, true, true).RotateX(-50f).RotateZ(25f).Translate(0.04f, 0.01f, 0.012f);
            return palm.Append(thumb);
        }

        // ---------------------------------------------------------------- head

        static LoftRing[] HeadRings() => new[]
        {
            new LoftRing(0.165f, 0.06f, 0.065f, 0f, -0.012f, 0.9f),
            new LoftRing(0.14f, 0.115f, 0.115f, 0f, -0.015f, 0.95f),
            new LoftRing(0.09f, 0.146f, 0.143f, 0f, -0.004f, 0.95f),
            new LoftRing(0.03f, 0.15f, 0.148f, 0f, 0f, 0.95f),
            new LoftRing(-0.03f, 0.145f, 0.14f, 0f, 0.005f, 1.0f),
            new LoftRing(-0.08f, 0.115f, 0.125f, 0f, 0.02f, 0.9f),
            new LoftRing(-0.13f, 0.075f, 0.095f, 0f, 0.045f, 0.9f),
            new LoftRing(-0.17f, 0.045f, 0.06f, 0f, 0.06f, 0.7f),
        };

        /// <summary>Skull with a jaw and a big chin plus a strong brow ridge, at head width 1 centred on the eyes' height.</summary>
        public static MeshData Head()
        {
            var skull = Loft(HeadRings(), k_BodySegments, true, true);
            var ridge = PrimitiveMeshes.RoundedBox().Scale(0.27f, 0.034f, 0.07f).Translate(0f, 0.066f, 0.123f)
                .ScaleShade((x, y, z) => y < 0.066f ? 0.72f : 1f);
            return skull.Append(ridge);
        }

        /// <summary>Z of the face's surface at x (metres) and y, for a head widened by <paramref name="headWidth"/>; features sit on it.</summary>
        public static float HeadSurfaceZ(float x, float y, float headWidth)
        {
            var rings = RingLoft.Subdivide(HeadRings()); // the same rings the skull is lofted from
            y = Math.Max(rings[rings.Length - 1].Y, Math.Min(rings[0].Y, y));
            for (var i = 0; i + 1 < rings.Length; i++)
            {
                if (y >= rings[i + 1].Y)
                {
                    var t = (y - rings[i].Y) / (rings[i + 1].Y - rings[i].Y);
                    var rx = Lerp(rings[i].Rx, rings[i + 1].Rx, t) * headWidth;
                    var rz = Lerp(rings[i].Rz, rings[i + 1].Rz, t);
                    var cz = Lerp(rings[i].Cz, rings[i + 1].Cz, t);
                    var u = Math.Min(1f, Math.Abs(x) / rx);
                    // The loft is a polygon, so its flat faces lie a little inside the ellipse.
                    return cz + rz * (float)Math.Sqrt(1f - u * u) * 0.99f;
                }
            }

            return 0.1f;
        }

        /// <summary>A big nose, root at the origin with the tip along +Z (about 7 cm) and drooping a little.</summary>
        public static MeshData Nose()
        {
            return Loft(new[]
            {
                new LoftRing(0f, 0.013f, 0.016f, 0f, 0f, 0.8f),
                new LoftRing(0.025f, 0.016f, 0.022f, 0f, 0.005f, 0.95f),
                new LoftRing(0.05f, 0.026f, 0.03f, 0f, 0.012f, 1.0f),
                new LoftRing(0.065f, 0.021f, 0.022f, 0f, 0.014f, 1.0f),
                new LoftRing(0.072f, 0f, 0f, 0f, 0.015f, 0.95f),
            }, k_SmallSegments, true, false).RotateX(90f).RotateX(14f);
        }

        /// <summary>A pointy right ear (tip up and out) centred on its root; use <see cref="MeshData.Mirrored"/> for the left.</summary>
        public static MeshData Ear()
        {
            return Loft(new[]
            {
                new LoftRing(-0.03f, 0.012f, 0.018f, 0f, -0.006f, 0.75f),
                new LoftRing(0f, 0.014f, 0.032f, 0f, -0.01f, 0.95f),
                new LoftRing(0.04f, 0.012f, 0.03f, 0f, -0.01f, 0.9f),
                new LoftRing(0.075f, 0.005f, 0.01f, 0f, -0.008f, 1.0f),
            }, k_SmallSegments, true, true).RotateZ(-15f);
        }

        /// <summary>A heavy eyebrow along X, 6.4 cm wide, about 1.5 cm thick.</summary>
        public static MeshData Brow()
        {
            return Loft(new[]
            {
                new LoftRing(-0.032f, 0.005f, 0.007f, -0.003f, 0f, 0.8f),
                new LoftRing(-0.02f, 0.009f, 0.011f, -0.001f, 0f, 0.9f),
                new LoftRing(0f, 0.011f, 0.013f, 0.002f, 0f, 0.95f),
                new LoftRing(0.02f, 0.009f, 0.011f, 0.001f, 0f, 0.9f),
                new LoftRing(0.032f, 0.005f, 0.007f, -0.002f, 0f, 0.8f),
            }, k_SmallSegments, true, true).RotateZ(90f);
        }

        /// <summary>A chunky beard around the chin in head coordinates (below the mouth), solid and pointed.</summary>
        public static MeshData Beard()
        {
            return Loft(new[]
            {
                new LoftRing(-0.09f, 0.135f, 0.125f, 0f, 0.03f, 0.85f),
                new LoftRing(-0.125f, 0.15f, 0.15f, 0f, 0.03f, 1.0f),
                new LoftRing(-0.16f, 0.12f, 0.13f, 0f, 0.04f, 0.9f),
                new LoftRing(-0.21f, 0.075f, 0.085f, 0f, 0.05f, 0.8f),
                new LoftRing(-0.245f, 0f, 0f, 0f, 0.055f, 0.7f),
            }, k_BodySegments, true, false);
        }

        /// <summary>A big drooping moustache along X, 17 cm wide, centred on its middle.</summary>
        public static MeshData Moustache()
        {
            return Loft(new[]
            {
                new LoftRing(-0.085f, 0.01f, 0.012f, -0.016f, 0f, 0.8f),
                new LoftRing(-0.06f, 0.016f, 0.02f, -0.008f, 0f, 0.9f),
                new LoftRing(-0.03f, 0.019f, 0.024f, -0.002f, 0f, 0.95f),
                new LoftRing(0f, 0.02f, 0.026f, 0f, 0f, 1.0f),
                new LoftRing(0.03f, 0.019f, 0.024f, -0.002f, 0f, 0.95f),
                new LoftRing(0.06f, 0.016f, 0.02f, -0.008f, 0f, 0.9f),
                new LoftRing(0.085f, 0.01f, 0.012f, -0.016f, 0f, 0.8f),
            }, k_SmallSegments, true, true).RotateZ(90f);
        }
    }
}
