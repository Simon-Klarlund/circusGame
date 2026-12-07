using System;
using CircusGame.Art;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>
    /// The town-life props of #479 (camps, posters, bunting, café tables, laundry, playgrounds, port clutter, cats, pigeons, hay) as
    /// flat-shaded meshes in the houses' style. Everything is painted in the vertex tint (the prop materials are white), so one kind can
    /// carry many colours. Origin on the ground, front towards +z. Engine-free.
    /// </summary>
    public static class TownLifeMeshes
    {
        /// <summary>How many poster designs <see cref="PortPropKind.Poster"/>, <see cref="PortPropKind.Billboard"/> and the column cycle through.</summary>
        public const int PosterDesigns = 10;

        /// <summary>Height of the bunting wire at the poles; a truck passes under the lowest flag.</summary>
        public const float BuntingHeight = 5.6f;

        static readonly Rgb k_Wood = new Rgb(0.50f, 0.36f, 0.22f);
        static readonly Rgb k_DarkWood = new Rgb(0.30f, 0.21f, 0.13f);
        static readonly Rgb k_Iron = new Rgb(0.20f, 0.21f, 0.22f);
        static readonly Rgb k_Stone = new Rgb(0.52f, 0.50f, 0.47f);
        static readonly Rgb k_Paper = new Rgb(0.95f, 0.92f, 0.84f);
        static readonly Rgb k_ColumnGreen = new Rgb(0.16f, 0.32f, 0.24f);
        static readonly Rgb k_Hay = new Rgb(0.86f, 0.70f, 0.36f);
        static readonly Rgb[] k_Flags = { Rgb.Red, Rgb.Cream, Rgb.Gold, new Rgb(0.12f, 0.33f, 0.55f), new Rgb(0.25f, 0.52f, 0.32f) };
        static readonly Rgb[] k_Canvas = { new Rgb(0.90f, 0.48f, 0.16f), new Rgb(0.30f, 0.50f, 0.30f), new Rgb(0.22f, 0.40f, 0.65f), Rgb.Red };
        static readonly Rgb[] k_Clothes = { Rgb.Cream, Rgb.Red, new Rgb(0.30f, 0.45f, 0.75f), Rgb.Gold, new Rgb(0.55f, 0.75f, 0.50f), new Rgb(0.85f, 0.55f, 0.65f) };
        static readonly Rgb[] k_Cats = { new Rgb(0.88f, 0.52f, 0.20f), new Rgb(0.12f, 0.11f, 0.12f), new Rgb(0.62f, 0.62f, 0.60f) };

        public static PortPropParts Build(PortPropKind kind, int variant)
        {
            var p = new PortPropParts();
            switch (kind)
            {
                case PortPropKind.Campfire: Campfire(p); break;
                case PortPropKind.Tent: Tent(p, variant); break;
                case PortPropKind.LogBench: LogBench(p); break;
                case PortPropKind.Poster: Poster(p, variant); break;
                case PortPropKind.Billboard: Billboard(p, variant); break;
                case PortPropKind.PosterColumn: PosterColumn(p, variant); break;
                case PortPropKind.StreetBunting: StreetBunting(p, variant); break;
                case PortPropKind.CafeTable: CafeTable(p, variant); break;
                case PortPropKind.Laundry: Laundry(p, variant); break;
                case PortPropKind.Swing: Swing(p); break;
                case PortPropKind.Seesaw: Seesaw(p); break;
                case PortPropKind.CrateStack: CrateStack(p, variant); break;
                case PortPropKind.Cat: Cat(p, variant); break;
                case PortPropKind.Pigeons: Pigeons(p, variant); break;
                default: HayBales(p); break;
            }

            return p;
        }

        /// <summary>Size (x, height, z) of the box collider a solid prop gets, or zero for props people walk through.</summary>
        public static (float X, float Y, float Z) ColliderSize(PortPropKind kind)
        {
            switch (kind)
            {
                case PortPropKind.Tent: return (1.9f, 1.4f, 2.3f);
                case PortPropKind.PosterColumn: return (1.1f, 2.8f, 1.1f);
                case PortPropKind.CrateStack: return (2.2f, 1.2f, 1.4f);
                default: return (0f, 0f, 0f);
            }
        }

        static MeshData T(MeshData m, Rgb c) => m.SetTint(c.R, c.G, c.B);

        // A round log lying along x, centred on (cx, cy, cz).
        static void Log(MeshData m, Rgb colour, float cx, float cy, float cz, float radius, float length, float yaw = 0f)
        {
            var log = T(new MeshData(), colour);
            SolidShapes.Cylinder(log, 0f, -length * 0.5f, 0f, radius, length, 7, 0.85f);
            m.Append(log.RotateZ(90f).RotateY(yaw).Translate(cx, cy, cz));
        }

        static void Campfire(PortPropParts p)
        {
            for (var i = 0; i < 9; i++)
            {
                var a = i * Math.PI * 2.0 / 9.0;
                SolidShapes.ChamferBox(T(p.Main, k_Stone.Scaled(0.85f + 0.05f * (i % 3))), 0.75f * (float)Math.Cos(a), 0f, 0.75f * (float)Math.Sin(a),
                    0.32f, 0.2f + 0.04f * (i % 2), 0.26f, 0.05f, 0.85f);
            }

            T(p.Main, Rgb.Black.Lerp(k_DarkWood, 0.3f));
            SolidShapes.Block(p.Main, 0f, 0f, 0f, 1.1f, 0.04f, 1.1f, 0.5f);
            for (var i = 0; i < 3; i++)
            {
                var yaw = i * 45f;
                var log = T(new MeshData(), k_DarkWood);
                SolidShapes.Cylinder(log, 0f, -0.45f, 0f, 0.07f, 0.9f, 6, 0.8f);
                p.Main.Append(log.RotateZ(70f).RotateY(yaw).Translate(0f, 0.25f, 0f));
            }

            // A tripod with a soot-black pot over the fire.
            foreach (var a in new[] { 0.0, 2.1, 4.2 })
            {
                SolidShapes.Beam(T(p.Main, k_Iron), new Pt(1.0f * (float)Math.Cos(a), 0f, 1.0f * (float)Math.Sin(a)), new Pt(0f, 1.5f, 0f), 0.04f, 0.8f);
            }

            SolidShapes.Cylinder(T(p.Main, Rgb.Black), 0f, 0.75f, 0f, 0.2f, 0.26f, 8, 0.8f);
            SolidShapes.Beam(p.Main, new Pt(0f, 1.0f, 0f), new Pt(0f, 1.5f, 0f), 0.015f, 0.7f);
            SolidShapes.Cone(T(p.Accent, new Rgb(1f, 0.55f, 0.12f)), 0f, 0.1f, 0f, 0.38f, 0.6f, 7, 1f);
            SolidShapes.Cone(T(p.Accent, new Rgb(1f, 0.88f, 0.45f)), 0f, 0.1f, 0f, 0.2f, 0.4f, 6, 1f);
        }

        // An A-frame tent 1.8 m wide, 2.2 m long and 1.4 m high, door flap towards +z, pegged out with guy ropes.
        static void Tent(PortPropParts p, int variant)
        {
            var canvas = k_Canvas[Math.Abs(variant) % k_Canvas.Length];
            const float hw = 0.9f, hl = 1.1f, top = 1.4f;
            var ridgeF = new Pt(0f, top, hl);
            var ridgeB = new Pt(0f, top, -hl);
            var centre = new Pt(0f, 0.5f, 0f);
            T(p.Main, canvas);
            SolidShapes.Face(p.Main, centre, true, 0.9f, new Pt(-hw, 0f, hl), new Pt(-hw, 0f, -hl), ridgeB, ridgeF);
            SolidShapes.Face(p.Main, centre, true, 0.75f, new Pt(hw, 0f, hl), new Pt(hw, 0f, -hl), ridgeB, ridgeF);
            SolidShapes.Face(p.Main, centre, true, 0.7f, new Pt(-hw, 0f, -hl), new Pt(hw, 0f, -hl), ridgeB);
            // Front: the canvas each side and a dark open doorway between the flaps.
            SolidShapes.Face(p.Main, centre, true, 0.85f, new Pt(-hw, 0f, hl), new Pt(-0.35f, 0f, hl), new Pt(-0.08f, 1.12f, hl), ridgeF);
            SolidShapes.Face(p.Main, centre, true, 0.85f, new Pt(hw, 0f, hl), new Pt(0.35f, 0f, hl), new Pt(0.08f, 1.12f, hl), ridgeF);
            T(p.Main, Rgb.Black.Lerp(canvas, 0.25f));
            SolidShapes.Face(p.Main, centre, true, 0.6f, new Pt(-0.35f, 0f, hl - 0.02f), new Pt(0.35f, 0f, hl - 0.02f), new Pt(0.08f, 1.12f, hl - 0.02f), new Pt(-0.08f, 1.12f, hl - 0.02f));
            T(p.Accent, k_DarkWood);
            SolidShapes.Block(p.Accent, 0f, 0f, hl + 0.02f, 0.05f, top + 0.15f, 0.05f, 0.8f);
            SolidShapes.Block(p.Accent, 0f, 0f, -hl - 0.02f, 0.05f, top + 0.15f, 0.05f, 0.8f);
            T(p.Accent, Rgb.Cream.Scaled(0.85f));
            foreach (var z in new[] { hl, -hl })
            {
                var peg = new Pt(0f, 0f, z + Math.Sign(z) * 0.9f);
                SolidShapes.Beam(p.Accent, new Pt(0f, top + 0.1f, z), peg, 0.02f, 0.85f);
                SolidShapes.Block(T(p.Accent, k_DarkWood), peg.X, 0f, peg.Z, 0.05f, 0.12f, 0.05f, 0.8f);
                T(p.Accent, Rgb.Cream.Scaled(0.85f));
            }
        }

        static void LogBench(PortPropParts p)
        {
            Log(p.Main, k_Wood, 0f, 0.36f, 0f, 0.2f, 1.9f);
            T(p.Main, k_Wood.Lerp(Rgb.Cream, 0.4f));
            SolidShapes.Block(p.Main, 0f, 0.5f, 0f, 1.7f, 0.05f, 0.3f, 0.9f); // the flat top it was split to
            Log(p.Accent, k_DarkWood, -0.6f, 0.16f, 0f, 0.16f, 0.45f, 90f);
            Log(p.Accent, k_DarkWood, 0.6f, 0.16f, 0f, 0.16f, 0.45f, 90f);
        }

        // ---- Posters -------------------------------------------------------------------------------------------------------------

        readonly struct Design
        {
            public Design(Rgb background, Rgb ink, Rgb accent, string top, string bottom, LogoShape? logo, string small)
            {
                Background = background;
                Ink = ink;
                Accent = accent;
                Top = top;
                Bottom = bottom;
                Logo = logo;
                Small = small;
            }

            public Rgb Background { get; }
            public Rgb Ink { get; }
            public Rgb Accent { get; }
            public string Top { get; }
            public string Bottom { get; }
            public LogoShape? Logo { get; }
            public string Small { get; }
        }

        // Fictional brands and shows only (#450). Index 1 draws the bearded lady instead of a logo.
        static readonly Design[] k_Designs =
        {
            new Design(Rgb.Red, Rgb.Cream, Rgb.Gold, "CIRCUL", "LAZAR", LogoShape.Star, "ÎN CURÂND"),
            new Design(new Rgb(0.40f, 0.22f, 0.50f), Rgb.Gold, Rgb.Cream, "FEMEIA", "CU BARBĂ", null, "CIRCUL LAZAR"),
            new Design(Brands.UrsulBrun.Primary, Rgb.Cream, Rgb.Gold, "URSUL", "BRUN", LogoShape.Bear, "BERE RECE"),
            new Design(Brands.Dunarea.Primary, Rgb.Cream, Rgb.Gold, "DUNĂREA", "ȚIGĂRI", LogoShape.Wave, "FUMAȚI CU MÂNDRIE"),
            new Design(Rgb.Cream, Rgb.Black, Rgb.Red, "CERBUL", "NOUL MODEL", LogoShape.Diamond, "1959"),
            new Design(new Rgb(0.20f, 0.46f, 0.30f), Rgb.Gold, Rgb.Cream, "BAL MARE", "SÂMBĂTĂ", LogoShape.Ring, "LA CÂRCIUMĂ"),
            new Design(Rgb.Gold, Rgb.Black, Rgb.Red, "ATENȚIE", "URS", LogoShape.Bear, "PE STRADĂ"),
            new Design(Brands.Vrajitor.Primary, Rgb.Gold, Rgb.Cream, "VRĂJITOR", "MAGIE", LogoShape.Ring, "ȚIGĂRI"),
            new Design(new Rgb(0.18f, 0.48f, 0.50f), Rgb.Cream, Rgb.Gold, "PEȘTE", "PROASPĂT", LogoShape.Wave, "LA PORT"),
            new Design(Rgb.Black.Lerp(Rgb.Steel, 0.4f), Rgb.Cream, Rgb.Red, "CARPATICA", "CAMIOANE", LogoShape.Mountains, "TARI CA MUNTELE"),
        };

        // One poster design on frame f over the box (u0..u1, v0..v1), standing w off the surface.
        static void DrawDesign(MeshData m, WallFrame f, float u0, float u1, float v0, float v1, float w, int variant)
        {
            var d = k_Designs[Math.Abs(variant) % k_Designs.Length];
            var width = u1 - u0;
            var height = v1 - v0;
            var uc = (u0 + u1) * 0.5f;
            Decals.Quad(T(m, d.Background), f, u0, u1, v0, v1, w, 0.95f);
            Decals.Quad(T(m, d.Accent), f, u0 + width * 0.04f, u1 - width * 0.04f, v1 - height * 0.05f, v1 - height * 0.03f, w + 0.002f, 1f);
            Decals.Quad(m, f, u0 + width * 0.04f, u1 - width * 0.04f, v0 + height * 0.03f, v0 + height * 0.05f, w + 0.002f, 1f);
            Line(m, f, d.Top, uc, v0 + height * 0.84f, width * 0.86f, height * 0.035f, w, d.Ink);
            Line(m, f, d.Bottom, uc, v0 + height * 0.68f, width * 0.86f, height * 0.035f, w, d.Ink);
            Line(m, f, d.Small, uc, v0 + height * 0.11f, width * 0.8f, height * 0.016f, w, d.Accent);
            var picture = Math.Min(width, height) * 0.36f;
            var pv = v0 + height * 0.38f;
            if (d.Logo.HasValue)
            {
                Decals.Logo(T(m, d.Accent), f, d.Logo.Value, uc, pv, picture, w + 0.004f, 1f);
                return;
            }

            // The bearded lady: a face, two eyes, a red smile and a big brown beard.
            Disc(T(m, new Rgb(0.93f, 0.74f, 0.58f)), f, uc, pv + picture * 0.12f, picture * 0.32f, w + 0.004f);
            Decals.Quad(T(m, new Rgb(0.36f, 0.20f, 0.10f)), f, uc - picture * 0.3f, uc + picture * 0.3f, pv - picture * 0.45f, pv - picture * 0.02f, w + 0.006f, 1f);
            Decals.Quad(m, f, uc - picture * 0.34f, uc + picture * 0.34f, pv + picture * 0.3f, pv + picture * 0.46f, w + 0.006f, 1f); // hair
            Decals.Quad(T(m, Rgb.Black), f, uc - picture * 0.14f, uc - picture * 0.07f, pv + picture * 0.15f, pv + picture * 0.22f, w + 0.008f, 1f);
            Decals.Quad(m, f, uc + picture * 0.07f, uc + picture * 0.14f, pv + picture * 0.15f, pv + picture * 0.22f, w + 0.008f, 1f);
            Decals.Quad(T(m, Rgb.Red), f, uc - picture * 0.1f, uc + picture * 0.1f, pv + picture * 0.0f, pv + picture * 0.05f, w + 0.008f, 1f);
        }

        // Text as big as fits the width, at most maxPx per font pixel.
        static void Line(MeshData m, WallFrame f, string text, float u, float v, float width, float maxPx, float w, Rgb ink)
        {
            var px = Math.Min(maxPx, width / Math.Max(1, BlockFont.WidthInPixels(text)));
            Decals.Text(T(m, ink), f, text, u, v, px, w + 0.004f, 1f);
        }

        static void Disc(MeshData m, WallFrame f, float u, float v, float r, float w)
        {
            const int n = 10;
            var pts = new Pt[n];
            for (var i = 0; i < n; i++)
            {
                var a = i * Math.PI * 2.0 / n;
                pts[i] = f.At(u + r * (float)Math.Cos(a), v + r * (float)Math.Sin(a), w);
            }

            SolidShapes.Face(m, f.At(u, v, w + 1f), false, 1f, pts);
        }

        // A paper poster pasted on a wall: 1.0 x 1.4 m, its foot 1.1 m up, a curled corner.
        static void Poster(PortPropParts p, int variant)
        {
            var f = Frames.FrontAt(0.02f);
            Decals.Quad(T(p.Main, k_Paper), f, -0.52f, 0.52f, 1.08f, 2.52f, 0f, 0.9f);
            DrawDesign(p.Accent, f, -0.5f, 0.5f, 1.1f, 2.5f, 0.004f, variant);
            T(p.Accent, k_Paper.Scaled(0.8f));
            SolidShapes.Face(p.Accent, new Pt(0.4f, 2.4f, 1f), false, 0.8f, new Pt(0.5f, 2.32f, 0.02f), new Pt(0.5f, 2.5f, 0.02f), new Pt(0.36f, 2.5f, 0.06f));
        }

        // A roadside billboard: a 4 x 2.6 m board on two posts, its foot 1.8 m up, the poster on the front and plain planks behind.
        static void Billboard(PortPropParts p, int variant)
        {
            foreach (var x in new[] { -1.4f, 1.4f })
            {
                SolidShapes.Block(T(p.Main, k_DarkWood), x, 0f, -0.1f, 0.18f, 4.5f, 0.18f, 0.8f);
                SolidShapes.Beam(p.Main, new Pt(x, 0f, -1.0f), new Pt(x, 2.2f, -0.12f), 0.1f, 0.75f);
            }

            T(p.Main, k_Wood);
            SolidShapes.Block(p.Main, 0f, 1.75f, 0f, 4.2f, 2.75f, 0.08f, 0.85f);
            SolidShapes.Block(T(p.Main, k_DarkWood), 0f, 4.5f, 0f, 4.3f, 0.08f, 0.14f, 0.8f);
            DrawDesign(p.Accent, Frames.FrontAt(0.05f), -2f, 2f, 1.82f, 4.42f, 0f, variant);
        }

        // A green Morris column with posters round it and a little dome.
        static void PosterColumn(PortPropParts p, int variant)
        {
            T(p.Main, k_ColumnGreen);
            SolidShapes.Cylinder(p.Main, 0f, 0f, 0f, 0.62f, 0.25f, 10, 0.8f);
            SolidShapes.Cylinder(p.Main, 0f, 0.25f, 0f, 0.52f, 2.3f, 10, 0.85f);
            SolidShapes.Cylinder(p.Main, 0f, 2.55f, 0f, 0.62f, 0.12f, 10, 0.9f);
            SolidShapes.Cone(p.Main, 0f, 2.67f, 0f, 0.5f, 0.45f, 10, 0.9f);
            SolidShapes.Cylinder(T(p.Main, Rgb.Gold), 0f, 3.1f, 0f, 0.05f, 0.2f, 6, 0.9f);
            for (var i = 0; i < 3; i++)
            {
                var poster = new MeshData();
                DrawDesign(poster, Frames.FrontAt(0.53f), -0.25f, 0.25f, 0.7f, 1.7f + 0.15f * (i % 2), 0f, variant + i * 3);
                p.Accent.Append(poster.RotateY(i * 120f));
            }
        }

        // Flags or bulbs on a sagging wire across a street. The variant is the span in metres; odd spans carry bulbs, even ones flags.
        static void StreetBunting(PortPropParts p, int variant)
        {
            var half = Math.Max(4, variant) * 0.5f;
            foreach (var x in new[] { -half, half })
            {
                SolidShapes.Block(T(p.Main, k_DarkWood), x, 0f, 0f, 0.14f, BuntingHeight + 0.3f, 0.14f, 0.8f);
                SolidShapes.Block(p.Main, x, 0f, 0f, 0.3f, 0.12f, 0.3f, 0.75f);
            }

            var segments = (int)Math.Max(6, Math.Round(half * 2f / 0.8f));
            var sag = 0.35f + half * 0.06f;
            var points = new Pt[segments + 1];
            for (var i = 0; i <= segments; i++)
            {
                var t = i / (float)segments;
                var d = t * 2f - 1f;
                points[i] = new Pt(-half + 2f * half * t, BuntingHeight - sag * (1f - d * d), 0f);
            }

            T(p.Main, k_Iron);
            for (var i = 0; i < segments; i++)
            {
                SolidShapes.Beam(p.Main, points[i], points[i + 1], 0.025f, 0.8f);
            }

            var bulbs = variant % 2 == 1;
            for (var i = 0; i < segments; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                if (bulbs)
                {
                    SolidShapes.Block(T(p.Accent, i % 2 == 0 ? Rgb.HeadGlass : Rgb.Amber), b.X, b.Y - 0.18f, 0f, 0.13f, 0.16f, 0.13f, 1f);
                    continue;
                }

                T(p.Accent, k_Flags[i % k_Flags.Length]);
                var tip = new Pt((a.X + b.X) * 0.5f, Math.Min(a.Y, b.Y) - 0.45f, 0f);
                SolidShapes.Face(p.Accent, new Pt(0f, a.Y, 1f), false, 0.95f, new Pt(a.X + 0.03f, a.Y - 0.02f, 0f), new Pt(b.X - 0.03f, b.Y - 0.02f, 0f), tip);
                SolidShapes.Face(p.Accent, new Pt(0f, a.Y, -1f), false, 0.8f, new Pt(a.X + 0.03f, a.Y - 0.02f, 0f), new Pt(b.X - 0.03f, b.Y - 0.02f, 0f), tip);
            }
        }

        // A round café table under a striped parasol, two chairs.
        static void CafeTable(PortPropParts p, int variant)
        {
            var stripe = k_Flags[Math.Abs(variant) % 4 == 1 ? 3 : Math.Abs(variant) % 4 == 2 ? 4 : 0];
            T(p.Main, k_Iron);
            SolidShapes.Cylinder(p.Main, 0f, 0f, 0f, 0.25f, 0.04f, 8, 0.8f);
            SolidShapes.Cylinder(p.Main, 0f, 0.04f, 0f, 0.04f, 0.7f, 6, 0.8f);
            SolidShapes.Cylinder(T(p.Main, Rgb.Cream), 0f, 0.72f, 0f, 0.4f, 0.04f, 10, 0.95f);
            SolidShapes.Cylinder(T(p.Main, k_Wood), 0f, 0.76f, 0f, 0.025f, 1.55f, 6, 0.8f);
            const int n = 8;
            for (var i = 0; i < n; i++)
            {
                var a0 = i * Math.PI * 2.0 / n;
                var a1 = (i + 1) * Math.PI * 2.0 / n;
                T(p.Accent, i % 2 == 0 ? stripe : Rgb.Cream);
                SolidShapes.Face(p.Accent, new Pt(0f, 1.8f, 0f), true, 0.95f, new Pt(0f, 2.4f, 0f),
                    new Pt(1.2f * (float)Math.Cos(a0), 1.95f, 1.2f * (float)Math.Sin(a0)), new Pt(1.2f * (float)Math.Cos(a1), 1.95f, 1.2f * (float)Math.Sin(a1)));
                SolidShapes.Face(p.Accent, new Pt(0f, 2.6f, 0f), true, 0.6f, new Pt(0f, 2.4f, 0f),
                    new Pt(1.2f * (float)Math.Cos(a0), 1.95f, 1.2f * (float)Math.Sin(a0)), new Pt(1.2f * (float)Math.Cos(a1), 1.95f, 1.2f * (float)Math.Sin(a1)));
            }

            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * 0.7f;
                T(p.Main, k_Iron);
                foreach (var (lx, lz) in new[] { (-0.17f, -0.17f), (0.17f, -0.17f), (-0.17f, 0.17f), (0.17f, 0.17f) })
                {
                    SolidShapes.Block(p.Main, x + lx, 0f, lz, 0.03f, 0.45f, 0.03f, 0.75f);
                }

                SolidShapes.Block(T(p.Main, k_Wood), x, 0.45f, 0f, 0.42f, 0.04f, 0.42f, 0.9f);
                SolidShapes.Block(p.Main, x + side * 0.2f, 0.45f, 0f, 0.04f, 0.45f, 0.42f, 0.85f);
            }
        }

        // A washing line between two T-posts, 3.2 m along x, with shirts, sheets and socks.
        static void Laundry(PortPropParts p, int variant)
        {
            foreach (var x in new[] { -1.6f, 1.6f })
            {
                SolidShapes.Block(T(p.Main, k_Wood), x, 0f, 0f, 0.08f, 1.9f, 0.08f, 0.85f);
                SolidShapes.Block(p.Main, x, 1.85f, 0f, 0.08f, 0.06f, 0.6f, 0.85f);
            }

            foreach (var z in new[] { -0.25f, 0.25f })
            {
                SolidShapes.Beam(T(p.Main, Rgb.Cream.Scaled(0.8f)), new Pt(-1.6f, 1.88f, z), new Pt(0f, 1.78f, z), 0.015f, 0.85f);
                SolidShapes.Beam(p.Main, new Pt(0f, 1.78f, z), new Pt(1.6f, 1.88f, z), 0.015f, 0.85f);
            }

            var x0 = -1.35f;
            for (var i = 0; x0 < 1.3f; i++)
            {
                var c = k_Clothes[(i + variant) % k_Clothes.Length];
                var wide = (i + variant) % 3 == 0 ? 0.8f : (i + variant) % 3 == 1 ? 0.45f : 0.22f;
                var drop = wide > 0.7f ? 1.0f : wide > 0.4f ? 0.6f : 0.35f;
                var z = i % 2 == 0 ? -0.25f : 0.25f;
                var top = 1.8f + 0.06f * Math.Abs(x0 + wide * 0.5f) / 1.6f;
                SolidShapes.Block(T(p.Accent, c), x0 + wide * 0.5f, top - drop, z, wide, drop, 0.02f, 0.9f);
                x0 += wide + 0.08f;
            }
        }

        static void Swing(PortPropParts p)
        {
            T(p.Main, new Rgb(0.20f, 0.42f, 0.62f));
            foreach (var x in new[] { -1.5f, 1.5f })
            {
                SolidShapes.Beam(p.Main, new Pt(x, 0f, -0.8f), new Pt(x, 2.3f, 0f), 0.1f, 0.8f);
                SolidShapes.Beam(p.Main, new Pt(x, 0f, 0.8f), new Pt(x, 2.3f, 0f), 0.1f, 0.8f);
            }

            SolidShapes.Beam(T(p.Main, Rgb.Red), new Pt(-1.6f, 2.3f, 0f), new Pt(1.6f, 2.3f, 0f), 0.12f, 0.85f);
            foreach (var x in new[] { -0.6f, 0.6f })
            {
                T(p.Accent, k_Iron);
                SolidShapes.Beam(p.Accent, new Pt(x - 0.2f, 2.25f, 0f), new Pt(x - 0.2f, 0.5f, 0f), 0.02f, 0.8f);
                SolidShapes.Beam(p.Accent, new Pt(x + 0.2f, 2.25f, 0f), new Pt(x + 0.2f, 0.5f, 0f), 0.02f, 0.8f);
                SolidShapes.Block(T(p.Accent, Rgb.Gold), x, 0.45f, 0f, 0.5f, 0.05f, 0.22f, 0.9f);
            }

            T(p.Accent, new Rgb(0.85f, 0.75f, 0.50f));
            SolidShapes.Block(p.Accent, 0f, 0f, 0f, 2.6f, 0.03f, 1.2f, 0.8f); // sand worn under the seats
        }

        static void Seesaw(PortPropParts p)
        {
            SolidShapes.Block(T(p.Main, Rgb.Red), 0f, 0f, 0f, 0.3f, 0.45f, 0.3f, 0.85f);
            var plank = T(new MeshData(), Rgb.Gold);
            SolidShapes.Block(plank, 0f, -0.03f, 0f, 3.2f, 0.06f, 0.3f, 0.9f);
            foreach (var x in new[] { -1.35f, 1.35f })
            {
                SolidShapes.Block(T(plank, new Rgb(0.2f, 0.42f, 0.62f)), x, 0.03f, 0f, 0.05f, 0.3f, 0.3f, 0.85f);
            }

            p.Main.Append(plank.RotateZ(12f).Translate(0f, 0.48f, 0f));
            SolidShapes.Cylinder(T(p.Accent, new Rgb(0.20f, 0.20f, 0.18f)), -1.4f, 0f, 0f, 0.3f, 0.06f, 8, 0.6f); // old tyre under the low end
        }

        // Crates and barrels by a warehouse; the variant shuffles the stack.
        static void CrateStack(PortPropParts p, int variant)
        {
            var flip = variant % 2 == 0 ? 1f : -1f;
            T(p.Main, k_Wood);
            SolidShapes.ChamferBox(p.Main, -0.4f * flip, 0f, 0f, 0.8f, 0.6f, 0.8f, 0.04f, 0.85f);
            SolidShapes.ChamferBox(T(p.Main, k_Wood.Scaled(0.85f)), 0.35f * flip, 0f, 0.1f, 0.6f, 0.5f, 0.6f, 0.04f, 0.85f);
            SolidShapes.ChamferBox(T(p.Main, k_Wood.Scaled(1.1f)), -0.35f * flip, 0.6f, 0.05f, 0.6f, 0.5f, 0.6f, 0.04f, 0.9f);
            Decals.Text(T(p.Main, Rgb.Black), Frames.FrontAt(0.41f), variant % 3 == 0 ? "BRĂILA" : variant % 3 == 1 ? "FRAGIL" : "PORT 3", -0.4f * flip, 0.3f, 0.035f, 0f, 0.9f);
            foreach (var (x, z) in new[] { (0.85f, -0.35f), (0.9f, 0.4f) })
            {
                SolidShapes.Cylinder(T(p.Accent, variant % 3 == 2 ? new Rgb(0.25f, 0.40f, 0.55f) : Rgb.Rust), x * flip, 0f, z, 0.28f, 0.85f, 10, 0.85f);
                SolidShapes.Cylinder(T(p.Accent, k_Iron), x * flip, 0.2f, z, 0.29f, 0.04f, 10, 0.7f);
                SolidShapes.Cylinder(p.Accent, x * flip, 0.62f, z, 0.29f, 0.04f, 10, 0.7f);
            }
        }

        // A sitting cat facing +z: body, head, ears and a tail curled round its feet.
        static void Cat(PortPropParts p, int variant)
        {
            var fur = k_Cats[Math.Abs(variant) % k_Cats.Length];
            T(p.Main, fur);
            SolidShapes.Cone(p.Main, 0f, 0f, 0f, 0.13f, 0.3f, 8, 0.85f);
            SolidShapes.Cylinder(p.Main, 0f, 0f, 0f, 0.13f, 0.12f, 8, 0.8f);
            SolidShapes.ChamferBox(p.Main, 0f, 0.24f, 0.03f, 0.15f, 0.12f, 0.13f, 0.03f, 0.9f);
            SolidShapes.Cone(p.Main, -0.05f, 0.35f, 0.03f, 0.03f, 0.07f, 4, 0.9f);
            SolidShapes.Cone(p.Main, 0.05f, 0.35f, 0.03f, 0.03f, 0.07f, 4, 0.9f);
            SolidShapes.Beam(p.Main, new Pt(0.05f, 0.02f, -0.12f), new Pt(0.16f, 0.02f, 0.02f), 0.04f, 0.75f);
            SolidShapes.Beam(p.Main, new Pt(0.16f, 0.02f, 0.02f), new Pt(0.1f, 0.02f, 0.14f), 0.04f, 0.75f);
            T(p.Accent, new Rgb(0.55f, 0.80f, 0.25f));
            SolidShapes.Block(p.Accent, -0.035f, 0.3f, 0.095f, 0.025f, 0.02f, 0.01f, 1f);
            SolidShapes.Block(p.Accent, 0.035f, 0.3f, 0.095f, 0.025f, 0.02f, 0.01f, 1f);
        }

        // Six pigeons pecking about on the cobbles.
        static void Pigeons(PortPropParts p, int variant)
        {
            var random = new Random(31 + variant);
            for (var i = 0; i < 6; i++)
            {
                var bird = new MeshData();
                T(bird, new Rgb(0.48f, 0.50f, 0.56f).Scaled(0.85f + 0.3f * (float)random.NextDouble()));
                SolidShapes.ChamferBox(bird, 0f, 0.05f, 0f, 0.1f, 0.1f, 0.2f, 0.03f, 0.85f);
                SolidShapes.ChamferBox(bird, 0f, 0.12f, 0.1f, 0.07f, 0.07f, 0.07f, 0.02f, 0.9f);
                SolidShapes.Block(bird, 0f, 0.1f, -0.13f, 0.08f, 0.02f, 0.08f, 0.8f);
                T(bird, new Rgb(0.30f, 0.55f, 0.45f));
                SolidShapes.Block(bird, 0f, 0.1f, 0.08f, 0.075f, 0.03f, 0.04f, 0.9f); // the green neck sheen
                T(bird, new Rgb(0.85f, 0.45f, 0.35f));
                SolidShapes.Block(bird, 0f, 0f, 0f, 0.06f, 0.05f, 0.02f, 0.8f);
                p.Main.Append(bird.RotateY((float)random.NextDouble() * 360f).Translate((float)random.NextDouble() * 1.6f - 0.8f, 0f, (float)random.NextDouble() * 1.6f - 0.8f));
            }

            T(p.Accent, Rgb.Cream.Scaled(0.85f));
            SolidShapes.Block(p.Accent, 0.2f, 0f, 0.3f, 0.3f, 0.01f, 0.2f, 0.9f); // a dropped bread crust
        }

        // Three round hay bales lying in a row, one on top.
        static void HayBales(PortPropParts p)
        {
            foreach (var (x, y) in new[] { (-0.75f, 0.6f), (0.75f, 0.6f), (0f, 1.7f) })
            {
                Log(p.Main, k_Hay, x, y, 0f, 0.6f, 1.2f, 90f);
            }

            T(p.Accent, k_Hay.Scaled(0.8f));
            SolidShapes.Block(p.Accent, 0f, 0f, 0f, 3f, 0.03f, 1.8f, 0.7f); // loose straw
        }
    }
}
