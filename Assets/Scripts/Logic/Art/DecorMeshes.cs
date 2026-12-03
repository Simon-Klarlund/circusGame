using System;
using CircusGame.Character;
using CircusGame.Decor;
using CircusGame.World;
using static CircusGame.Art.Frames;

namespace CircusGame.Art
{
    /// <summary>
    /// The lot's decor as stylised low-poly meshes (#502), in the style of <see cref="FarmMeshes"/>: flat-shaded solids with hand-painted
    /// vertex shade, one vertex tint per part, so every piece is one cached body mesh and, for lit ones, one glow mesh. Each fits the
    /// footprint of its <see cref="DecorDefinition"/> (<c>DecorTests</c> checks) and stands on y = 0 with its front towards +z.
    /// </summary>
    public static class DecorMeshes
    {
        static readonly Rgb k_Wood = new Rgb(0.50f, 0.36f, 0.22f);
        static readonly Rgb k_DarkWood = new Rgb(0.32f, 0.22f, 0.14f);
        static readonly Rgb k_Iron = new Rgb(0.20f, 0.20f, 0.22f);
        static readonly Rgb k_Hay = new Rgb(0.88f, 0.72f, 0.36f);
        static readonly Rgb k_Cobalt = new Rgb(0.11f, 0.31f, 0.50f);
        static readonly Rgb k_Green = new Rgb(0.25f, 0.49f, 0.35f);
        static readonly Rgb k_Flame = new Rgb(1.00f, 0.62f, 0.15f);
        static readonly Rgb k_FlameCore = new Rgb(1.00f, 0.90f, 0.55f);
        static readonly Rgb[] k_Flags = { Rgb.Red, Rgb.Cream, Rgb.Gold, k_Cobalt };
        static readonly Rgb[] k_Bulbs = { Rgb.HeadGlass, Rgb.Amber, Rgb.Gold };

        /// <summary>The meshes of <paramref name="kind"/>.</summary>
        public static DecorParts Build(DecorKind kind)
        {
            var p = new DecorParts();
            switch (kind)
            {
                case DecorKind.StringLights: StringLights(p); break;
                case DecorKind.Bunting: Bunting(p); break;
                case DecorKind.Torch: Torch(p); break;
                case DecorKind.EntranceGate: Gate(p); break;
                case DecorKind.ArrowSign: ArrowSign(p); break;
                case DecorKind.PosterColumn: PosterColumn(p); break;
                case DecorKind.Cage: Cage(p); break;
                case DecorKind.GlassCabinet: GlassCabinet(p); break;
                case DecorKind.ArtistBanner: ArtistBanner(p); break;
                default: HayBale(p); break;
            }

            return p.Finish();
        }

        /// <summary>Height of the collider of a solid piece, metres (0 for pieces people walk through).</summary>
        public static float ColliderHeight(DecorKind kind)
        {
            switch (kind)
            {
                case DecorKind.Cage: return 1.7f;
                case DecorKind.GlassCabinet: return 1.9f;
                case DecorKind.PosterColumn: return 2.7f;
                case DecorKind.HayBale: return 0.8f;
                default: return 0f;
            }
        }

        static MeshData T(MeshData m, Rgb c) => m.SetTint(c.R, c.G, c.B);

        // A flat two-sided polygon in the plane z = z0 (flags, arrow boards).
        static void Flat(MeshData m, float z0, float shade, params float[] xy)
        {
            var pts = new Pt[xy.Length / 2];
            float cx = 0f, cy = 0f;
            for (var i = 0; i < pts.Length; i++)
            {
                pts[i] = new Pt(xy[i * 2], xy[i * 2 + 1], z0);
                cx += xy[i * 2];
                cy += xy[i * 2 + 1];
            }

            var centre = new Pt(cx / pts.Length, cy / pts.Length, z0);
            SolidShapes.Face(m, centre + new Pt(0f, 0f, 1f), false, shade, pts);
            SolidShapes.Face(m, centre + new Pt(0f, 0f, -1f), false, shade * 0.85f, pts);
        }

        // A wire sagging between two points; returns the points along it so bulbs and flags can hang from them.
        static Pt[] Wire(MeshData m, Rgb colour, float x0, float x1, float y, float sag, int segments)
        {
            var pts = new Pt[segments + 1];
            for (var i = 0; i <= segments; i++)
            {
                var t = i / (float)segments;
                var d = t * 2f - 1f;
                pts[i] = new Pt(x0 + (x1 - x0) * t, y - sag * (1f - d * d), 0f);
            }

            T(m, colour);
            for (var i = 0; i < segments; i++)
            {
                SolidShapes.Beam(m, pts[i], pts[i + 1], 0.025f, 0.8f);
            }

            return pts;
        }

        static void Post(DecorParts p, float x, float height)
        {
            SolidShapes.Block(T(p.Body, k_Wood), x, 0f, 0f, 0.12f, height, 0.12f, 0.9f);
            SolidShapes.Block(T(p.Body, k_DarkWood), x, 0f, 0f, 0.26f, 0.08f, 0.26f, 0.85f);
        }

        static void StringLights(DecorParts p)
        {
            Post(p, -2.4f, 2.6f);
            Post(p, 2.4f, 2.6f);
            var pts = Wire(p.Body, k_Iron, -2.4f, 2.4f, 2.55f, 0.35f, 8);
            for (var i = 1; i < pts.Length - 1; i++)
            {
                SolidShapes.Block(T(p.Glow, k_Bulbs[i % k_Bulbs.Length]), pts[i].X, pts[i].Y - 0.16f, 0f, 0.13f, 0.16f, 0.13f, 1f);
            }
        }

        static void Bunting(DecorParts p)
        {
            Post(p, -2.0f, 2.4f);
            Post(p, 2.0f, 2.4f);
            var pts = Wire(p.Body, k_Iron, -2.0f, 2.0f, 2.35f, 0.3f, 9);
            for (var i = 0; i < pts.Length - 1; i++)
            {
                var a = pts[i];
                var b = pts[i + 1];
                T(p.Body, k_Flags[i % k_Flags.Length]);
                Flat(p.Body, 0f, 0.95f, a.X + 0.03f, a.Y - 0.02f, b.X - 0.03f, b.Y - 0.02f, (a.X + b.X) * 0.5f, Math.Min(a.Y, b.Y) - 0.42f);
            }
        }

        static void Torch(DecorParts p)
        {
            SolidShapes.Block(T(p.Body, k_DarkWood), 0f, 0f, 0f, 0.3f, 0.08f, 0.3f, 0.85f);
            SolidShapes.Cylinder(T(p.Body, k_Wood), 0f, 0.08f, 0f, 0.04f, 1.62f, 6, 0.9f);
            SolidShapes.Cylinder(T(p.Body, k_Iron), 0f, 1.7f, 0f, 0.1f, 0.12f, 8, 0.9f);
            SolidShapes.Cone(T(p.Glow, k_Flame), 0f, 1.82f, 0f, 0.09f, 0.32f, 6, 1f);
            SolidShapes.Cone(T(p.Glow, k_FlameCore), 0f, 1.82f, 0f, 0.05f, 0.2f, 6, 1f);
        }

        static void Gate(DecorParts p)
        {
            foreach (var side in new[] { -1, 1 })
            {
                SolidShapes.ChamferBox(T(p.Body, Rgb.Red), side * 2.2f, 0f, 0f, 0.5f, 3.5f, 0.5f, 0.06f, 0.95f);
                SolidShapes.ChamferBox(T(p.Body, Rgb.Gold), side * 2.2f, 3.5f, 0f, 0.62f, 0.14f, 0.62f, 0.04f, 1f);
                SolidShapes.Pyramid(T(p.Body, Rgb.Gold), side * 2.2f, 3.64f, 0f, 0.4f, 0.4f, 0.35f, 1f);
            }

            // The sign board between the pillars, the name on both faces.
            SolidShapes.ChamferBox(T(p.Body, Rgb.Cream), 0f, 3.2f, 0f, 4.4f, 0.95f, 0.3f, 0.05f, 0.95f);
            SolidShapes.ChamferBox(T(p.Body, k_DarkWood), 0f, 3.1f, 0f, 4.6f, 0.1f, 0.34f, 0.03f, 0.85f);
            var px = 4.0f / BlockFont.WidthInPixels(DecorCatalog.CircusName);
            var v = 3.2f + 0.475f;
            Decals.Text(T(p.Body, Rgb.Red.Scaled(0.8f)), FrontAt(0.15f), DecorCatalog.CircusName, 0f, v, px, 0.004f, 1f);
            Decals.Text(T(p.Body, Rgb.Red.Scaled(0.8f)), BackAt(-0.15f), DecorCatalog.CircusName, 0f, v, px, 0.004f, 1f);
            for (var i = 0; i < 7; i++)
            {
                SolidShapes.Block(T(p.Glow, k_Bulbs[i % k_Bulbs.Length]), -1.8f + i * 0.6f, 4.15f, 0f, 0.14f, 0.14f, 0.14f, 1f);
            }
        }

        static void ArrowSign(DecorParts p)
        {
            SolidShapes.Block(T(p.Body, k_Wood), 0f, 0f, 0f, 0.1f, 1.7f, 0.1f, 0.9f);
            // The arrow points along local +x, shaft and head in two convex pieces, a board each side.
            T(p.Body, Rgb.Cream);
            Flat(p.Body, 0.06f, 0.95f, -0.8f, 1.15f, 0.2f, 1.15f, 0.2f, 1.4f, -0.8f, 1.4f);
            Flat(p.Body, 0.06f, 0.95f, 0.2f, 1.0f, 0.9f, 1.275f, 0.2f, 1.55f);
            T(p.Body, Rgb.Red);
            Flat(p.Body, 0.07f, 1f, -0.7f, 1.22f, 0.1f, 1.22f, 0.1f, 1.33f, -0.7f, 1.33f);
        }

        static void PosterColumn(DecorParts p)
        {
            SolidShapes.Cylinder(T(p.Body, k_DarkWood), 0f, 0f, 0f, 0.68f, 0.15f, 12, 0.85f);
            SolidShapes.Cylinder(T(p.Body, Rgb.Cream), 0f, 0.15f, 0f, 0.6f, 2.4f, 12, 0.95f);
            SolidShapes.Cylinder(T(p.Body, Rgb.Red), 0f, 0.7f, 0f, 0.62f, 0.55f, 12, 0.95f);
            SolidShapes.Cylinder(T(p.Body, k_Cobalt), 0f, 1.55f, 0f, 0.62f, 0.55f, 12, 0.95f);
            SolidShapes.Cylinder(T(p.Body, Rgb.Gold), 0f, 2.55f, 0f, 0.66f, 0.1f, 12, 1f);
            SolidShapes.Cone(T(p.Body, Rgb.Gold), 0f, 2.65f, 0f, 0.62f, 0.35f, 12, 1f);
        }

        static void Cage(DecorParts p)
        {
            SolidShapes.Block(T(p.Body, k_DarkWood), 0f, 0f, 0f, 2.4f, 0.15f, 2.0f, 0.85f);
            SolidShapes.ChamferBox(T(p.Body, k_DarkWood), 0f, 1.6f, 0f, 2.4f, 0.12f, 2.0f, 0.04f, 0.9f);
            T(p.Body, k_Iron);
            for (var i = 0; i <= 8; i++)
            {
                var x = -1.15f + i * 0.2875f;
                SolidShapes.Block(p.Body, x, 0.15f, 0.95f, 0.04f, 1.45f, 0.04f, 0.9f, false);
                SolidShapes.Block(p.Body, x, 0.15f, -0.95f, 0.04f, 1.45f, 0.04f, 0.9f, false);
            }

            for (var i = 1; i < 7; i++)
            {
                var z = -0.95f + i * 0.2714f;
                SolidShapes.Block(p.Body, -1.15f, 0.15f, z, 0.04f, 1.45f, 0.04f, 0.9f, false);
                SolidShapes.Block(p.Body, 1.15f, 0.15f, z, 0.04f, 1.45f, 0.04f, 0.9f, false);
            }

            SolidShapes.Block(p.Body, 0f, 0.8f, 0.95f, 2.3f, 0.05f, 0.05f, 0.9f);
            SolidShapes.Block(p.Body, 0f, 0.8f, -0.95f, 2.3f, 0.05f, 0.05f, 0.9f);
            // A heap of hay and a dented bowl: nobody is inside, but someone was.
            SolidShapes.ChamferBox(T(p.Body, k_Hay), -0.4f, 0.15f, -0.2f, 1.0f, 0.3f, 0.8f, 0.1f, 0.95f);
            SolidShapes.Cylinder(T(p.Body, Rgb.Steel), 0.6f, 0.15f, 0.3f, 0.2f, 0.08f, 8, 0.9f);
        }

        static void GlassCabinet(DecorParts p)
        {
            SolidShapes.ChamferBox(T(p.Body, k_DarkWood), 0f, 0f, 0f, 1.6f, 0.8f, 1.0f, 0.05f, 0.9f);
            SolidShapes.ChamferBox(T(p.Body, k_DarkWood), 0f, 1.78f, 0f, 1.6f, 0.12f, 1.0f, 0.04f, 0.95f);
            foreach (var x in new[] { -0.74f, 0.74f })
            {
                foreach (var z in new[] { -0.44f, 0.44f })
                {
                    SolidShapes.Block(T(p.Body, k_Wood), x, 0.8f, z, 0.1f, 0.98f, 0.1f, 0.9f, false);
                }
            }

            SolidShapes.Block(T(p.Body, Rgb.Glass), 0f, 0.82f, 0f, 1.4f, 0.94f, 0.86f, 0.95f, false);
            SolidShapes.Block(T(p.Body, k_Wood), 0f, 1.25f, 0f, 1.4f, 0.04f, 0.8f, 0.9f);
            // Curiosities: three jars (one with something green in it), a skull and a bottled hand.
            foreach (var x in new[] { -0.45f, 0f, 0.45f })
            {
                SolidShapes.Cylinder(T(p.Body, Rgb.Chrome), x, 0.82f, 0.05f, 0.1f, 0.3f, 8, 0.95f);
                SolidShapes.Cylinder(T(p.Body, x == 0f ? k_Green : Rgb.Cream), x, 0.84f, 0.05f, 0.075f, 0.24f, 8, 0.95f);
            }

            SolidShapes.ChamferBox(T(p.Body, Rgb.Cream), -0.4f, 1.29f, 0.05f, 0.2f, 0.18f, 0.2f, 0.05f, 0.95f);
            SolidShapes.Cylinder(T(p.Body, Rgb.Cream.Lerp(Rgb.Rust, 0.3f)), 0.4f, 1.29f, 0.05f, 0.08f, 0.2f, 6, 0.95f);
        }

        static void ArtistBanner(DecorParts p)
        {
            foreach (var side in new[] { -1, 1 })
            {
                SolidShapes.Block(T(p.Body, k_Wood), side * 1.2f, 0f, 0f, 0.09f, 3.1f, 0.09f, 0.9f);
                SolidShapes.Cone(T(p.Body, Rgb.Gold), side * 1.2f, 3.1f, 0f, 0.07f, 0.16f, 6, 1f);
            }

            SolidShapes.Block(T(p.Body, k_DarkWood), 0f, 2.9f, 0f, 2.5f, 0.07f, 0.07f, 0.9f);
            // The painted cloth, the same on both faces: a cobalt field, a gold border, the artist's head and body.
            foreach (var front in new[] { true, false })
            {
                var f = front ? FrontAt(0.05f) : BackAt(-0.05f);
                SolidShapes.Pane(T(p.Body, k_Cobalt), f, 0f, 1.85f, 2.0f, 2.0f, 0.001f, 0.95f);
                SolidShapes.Pane(T(p.Body, Rgb.Gold), f, 0f, 2.82f, 2.0f, 0.08f, 0.003f, 1f);
                SolidShapes.Pane(T(p.Body, Rgb.Gold), f, 0f, 0.9f, 2.0f, 0.08f, 0.003f, 1f);
                SolidShapes.Pane(T(p.Body, Rgb.Red), f, 0f, 1.45f, 0.8f, 1.1f, 0.004f, 1f);
                SolidShapes.Disc(T(p.Body, Rgb.Cream), f, 0f, 2.25f, 0.28f, 0.006f, 10, 1f);
                SolidShapes.Disc(T(p.Body, Rgb.Gold), f, 0f, 2.45f, 0.1f, 0.01f, 8, 1f);
            }
        }

        static void HayBale(DecorParts p)
        {
            SolidShapes.ChamferBox(T(p.Body, k_Hay), 0f, 0f, 0f, 1.4f, 0.75f, 1.0f, 0.12f, 0.95f);
            foreach (var x in new[] { -0.3f, 0.3f })
            {
                SolidShapes.Block(T(p.Body, k_DarkWood), x, 0f, 0f, 0.05f, 0.77f, 1.02f, 0.85f);
            }

            T(p.Body, k_Hay.Scaled(0.85f));
            SolidShapes.Cone(p.Body, -0.1f, 0.74f, 0.1f, 0.12f, 0.12f, 5, 0.95f);
            SolidShapes.Cone(p.Body, 0.45f, 0.74f, -0.2f, 0.1f, 0.1f, 5, 0.95f);
        }
    }
}
