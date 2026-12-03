using CircusGame.Character;
using CircusGame.World;
using static CircusGame.Art.Frames;

namespace CircusGame.Art
{
    /// <summary>
    /// The art model of the truck (#450), the Carpatica flatbed, built from soft low-poly solids and flat decals instead of the old imported
    /// model: a bevelled cab with a chrome grille and badge, round headlights with rims, bumpers with plates, mirrors, door handles, steps,
    /// wheel arches with flared lips, tyres with tread and hub detail, and a bed with plank gaps, stakes and side boards. Everything is
    /// looks only. It sits on the numbers of the grey-box truck (wheel centres, the cab at z 2.05 to 4.15, the bed behind it), so the colliders,
    /// seats, cab interior, lights and styling stay where they were. Local space: +z forward, y up, ground at y = 0.
    /// </summary>
    public static class TruckMeshes
    {
        public const float WheelRadius = 0.48f;
        public const float TyreWidth = 0.3f;
        public const float WheelX = 1.1f;
        public const float FrontAxleZ = 2.7f;
        public const float RearAxleZ = -2.7f;
        const int k_TyreSegments = 20;

        static readonly Rgb k_Line = new Rgb(0.07f, 0.05f, 0.04f);
        static readonly Rgb k_Hub = new Rgb(0.30f, 0.30f, 0.33f);

        public static VehicleParts Build()
        {
            var p = new VehicleParts();
            Wheels(p);
            Cab(p);
            Front(p);
            Bed(p);
            Rear(p);
            return p.Finish();
        }

        /// <summary>
        /// The lettering of the bought circus sign (#79) on one side (-1 left, 1 right): the crew's circus name in red capitals between two
        /// stars, in the board's own frame (its centre is the origin, the board's outer face 2 cm out), so it turns with the crooked board.
        /// </summary>
        public static MeshData CircusSign(int side)
        {
            var m = new MeshData();
            var f = SideAt(side, 0.02f);
            var brand = Brands.CircusLazar;
            m.SetTint(brand.Primary.R, brand.Primary.G, brand.Primary.B);
            Decals.Text(m, f, brand.Name, 0f, 0.05f, 0.028f, 0.003f, 1f);
            foreach (var u in new[] { -0.82f, 0.82f })
            {
                Decals.Logo(m, f, brand.Logo, u, 0.064f, 0.16f, 0.003f, 1f);
            }

            m.RecalculateNormals();
            return m;
        }

        static void Wheels(VehicleParts p)
        {
            foreach (var side in new[] { -1, 1 })
            {
                foreach (var z in new[] { FrontAxleZ, RearAxleZ })
                {
                    var cx = side * WheelX;
                    PartShapes.Tyre(p.Trim(Rgb.Rubber), cx, WheelRadius, z, WheelRadius, TyreWidth, k_TyreSegments, 1f);

                    // A dark well behind the wheel (centred high enough that it stops at the ground), so the arch reads as a hole in the body, and the flared lip round it.
                    PartShapes.Drum(p.Trim(k_Line), PartShapes.AlongX, z, 0.58f, side * 1.205f, side * 1.213f, 0.58f, 0.58f, 12, 1f, false, true);
                    PartShapes.ArchLip(p.Paint, side, 1.2f, WheelRadius, z, 0.58f, 0.07f, 0.07f, 9, 0.95f);

                    var face = side * (WheelX + TyreWidth * 0.5f);
                    PartShapes.Drum(p.Trim(Rgb.Steel), PartShapes.AlongX, z, WheelRadius, face - side * 0.01f, face + side * 0.02f, 0.31f, 0.29f, 12, 1f, false, true);
                    PartShapes.Drum(p.Trim(k_Hub), PartShapes.AlongX, z, WheelRadius, face + side * 0.015f, face + side * 0.05f, 0.12f, 0.1f, 8, 1f, false, true);
                    for (var k = 0; k < 5; k++)
                    {
                        var a = k * 2f * (float)System.Math.PI / 5f;
                        PartShapes.Drum(p.Trim(Rgb.Chrome), PartShapes.AlongX, z + (float)System.Math.Cos(a) * 0.2f, WheelRadius + (float)System.Math.Sin(a) * 0.2f,
                            face + side * 0.02f, face + side * 0.04f, 0.02f, 0.02f, 4, 1f, false, true);
                    }
                }
            }
        }

        // The cab: a bevelled lower shell and roof, pillars with open side windows (the cab view's door panes roll up in them), glass in
        // the windscreen and rear window, mirrors, door seams, handles, steps and roof lamps.
        static void Cab(VehicleParts p)
        {
            var paint = p.Paint;
            // A centimetre longer than the grey-box cab at both ends, so the faces never share a plane with it.
            SolidShapes.ChamferBox(paint, 0f, 0.62f, 3.11f, 2.44f, 0.96f, 2.14f, 0.1f, 0.92f);
            SolidShapes.ChamferBox(paint, 0f, 2.32f, 3.1f, 2.5f, 0.14f, 2.1f, 0.06f, 1f);
            SolidShapes.Box(paint, WallFrame.World, -1.1f, 1.1f, 2.3f, 2.36f, 3.95f, 4.28f, 0.95f, true, false);
            SolidShapes.Box(paint, WallFrame.World, -1.22f, 1.22f, 1.58f, 2.4f, 2f, 2.05f, 0.9f, true, false);
            foreach (var side in new[] { -1, 1 })
            {
                SolidShapes.Beam(paint, new Pt(side * 1.17f, 1.58f, 4.12f), new Pt(side * 1.15f, 2.34f, 3.93f), 0.1f, 0.9f);
                SolidShapes.Beam(paint, new Pt(side * 1.17f, 1.58f, 2.18f), new Pt(side * 1.17f, 2.34f, 2.18f), 0.12f, 0.9f);
            }

            var glass = p.Trim(Rgb.Glass);
            SolidShapes.Face(glass, new Pt(0f, 1.9f, 6f), false, 0.95f, new Pt(-1.12f, 1.58f, 4.1f), new Pt(1.12f, 1.58f, 4.1f),
                new Pt(1.1f, 2.32f, 3.96f), new Pt(-1.1f, 2.32f, 3.96f));
            SolidShapes.Pane(glass, BackAt(2f), 0f, 1.98f, 1.5f, 0.5f, 0.012f, 0.95f);

            foreach (var x in new[] { -0.4f, 0f, 0.4f })
            {
                SolidShapes.Box(p.Trim(Rgb.Amber), WallFrame.World, x - 0.07f, x + 0.07f, 2.39f, 2.45f, 4f, 4.08f, 1f, true, false);
            }

            foreach (var side in new[] { -1, 1 })
            {
                var wall = SideAt(side, 1.222f);
                SolidShapes.RingFrame(p.Trim(k_Line), wall, -side * 3.15f, 1.08f, 1.6f, 0.72f, 1.585f, 0.705f, 0.006f, 1f);
                SolidShapes.Box(p.Trim(Rgb.Chrome), wall, -side * 2.56f, -side * 2.4f, 1.28f, 1.31f, 0f, 0.03f, 1f, false, false);
                SolidShapes.Box(p.Trim(Rgb.Steel), WallFrame.World, side * 1.15f, side * 1.4f, 0.5f, 0.54f, 3.4f, 3.95f, 0.9f, true, false);

                // Mirror on an arm: the housing, and a glass face looking back along the truck.
                SolidShapes.Beam(p.Trim(Rgb.Black), new Pt(side * 1.22f, 1.85f, 3.92f), new Pt(side * 1.37f, 1.9f, 4f), 0.035f, 1f);
                SolidShapes.ChamferBox(p.Trim(Rgb.Black), side * 1.42f, 1.72f, 4f, 0.1f, 0.3f, 0.14f, 0.03f, 1f);
                SolidShapes.Pane(p.Trim(new Rgb(0.72f, 0.80f, 0.82f)), BackAt(3.93f), -side * 1.42f, 1.87f, 0.08f, 0.22f, 0.004f, 1f);
            }
        }

        // The face of the cab: chrome grille with bars and the Carpatica badge, the make on a plate above it, round headlights with rims,
        // indicators, and the bumper with plate and fog lamps.
        static void Front(VehicleParts p)
        {
            var f = FrontAt(4.18f);
            SolidShapes.RingFrame(p.Trim(Rgb.Chrome), f, 0f, 1.13f, 1.12f, 0.5f, 0.98f, 0.38f, 0.045f, 1f);
            SolidShapes.Pane(p.Trim(Rgb.Black), f, 0f, 1.13f, 0.98f, 0.38f, 0.004f, 0.8f);
            for (var k = 0; k < 5; k++)
            {
                var v = 1.13f + (k - 2) * 0.075f;
                SolidShapes.Box(p.Trim(Rgb.Chrome), f, -0.49f, 0.49f, v - 0.012f, v + 0.012f, 0.004f, 0.03f, 1f, false, false);
            }

            SolidShapes.Disc(p.Trim(Rgb.Chrome), f, 0f, 1.13f, 0.085f, 0.05f, 12, 1f);
            Decals.Logo(p.Trim(Brands.Carpatica.Accent), f, Brands.Carpatica.Logo, 0f, 1.13f, 0.1f, 0.052f, 1f);
            SolidShapes.Box(p.Trim(Rgb.Chrome), f, -0.24f, 0.24f, 1.395f, 1.475f, 0f, 0.012f, 1f, false, false);
            Decals.Text(p.Trim(Rgb.Black), f, Brands.Carpatica.Name, 0f, 1.435f, 0.0105f, 0.016f, 1f);

            foreach (var side in new[] { -1, 1 })
            {
                PartShapes.Drum(p.Trim(Rgb.Chrome), f, side * 0.86f, 0.88f, 0f, 0.035f, 0.17f, 0.17f, 12, 1f, false, true);
                PartShapes.Drum(p.Trim(Rgb.HeadGlass), f, side * 0.86f, 0.88f, 0.035f, 0.045f, 0.135f, 0.12f, 12, 1f, false, true);
                SolidShapes.Box(p.Trim(Rgb.Amber), f, side * 1.07f - 0.03f, side * 1.07f + 0.03f, 0.83f, 0.93f, 0f, 0.02f, 1f, false, false);
            }

            SolidShapes.ChamferBox(p.Trim(Rgb.Chrome), 0f, 0.38f, 4.27f, 2.5f, 0.3f, 0.16f, 0.06f, 1f);
            var bumper = FrontAt(4.35f);
            SolidShapes.Box(p.Trim(Rgb.Cream), bumper, -0.2f, 0.2f, 0.43f, 0.55f, 0f, 0.012f, 1f, false, false);
            Decals.Text(p.Trim(Rgb.Black), bumper, Brands.PlateText, 0f, 0.49f, 0.0095f, 0.016f, 1f);
            foreach (var side in new[] { -1, 1 })
            {
                PartShapes.Drum(p.Trim(Rgb.HeadGlass), bumper, side * 0.62f, 0.53f, 0f, 0.03f, 0.06f, 0.05f, 8, 1f, false, true);
            }
        }

        // The bed: a headboard, stake posts and side boards that stand proud of the grey-box sides, rails on top, dark gaps between the deck
        // planks, and the tailgate with its boards, latches and the circus name.
        static void Bed(VehicleParts p)
        {
            var paint = p.Paint;
            SolidShapes.ChamferBox(paint, 0f, 0.9f, 1.7f, 2.44f, 0.62f, 0.14f, 0.04f, 0.95f);
            foreach (var side in new[] { -1, 1 })
            {
                SolidShapes.Box(paint, WallFrame.World, side * 1.14f, side * 1.27f, 1.5f, 1.58f, -4.05f, 1.77f, 1f, true, false);
                var wall = SideAt(side, 1.2f);
                foreach (var z in new[] { -3.9f, -2.55f, -0.25f, 0.9f, 1.5f })
                {
                    SolidShapes.Box(paint, wall, -side * (z - 0.05f), -side * (z + 0.05f), 0.9f, 1.58f, 0f, 0.065f, 0.9f, false, false);
                }

                foreach (var v in new[] { 1.1f, 1.3f })
                {
                    SolidShapes.Box(paint, wall, -side * -4f, -side * 1.6f, v - 0.02f, v + 0.02f, 0f, 0.012f, 0.82f, false, false);
                }
            }

            // Gaps between the deck planks, as dark strips on the deck.
            var gap = p.Trim(k_Line);
            for (var k = 0; k < 9; k++)
            {
                var x = (k - 4) * 0.26f;
                SolidShapes.Face(gap, new Pt(x, 3f, 0f), false, 0.9f, new Pt(x - 0.007f, 0.906f, -3.95f), new Pt(x + 0.007f, 0.906f, -3.95f),
                    new Pt(x + 0.007f, 0.906f, 1.55f), new Pt(x - 0.007f, 0.906f, 1.55f));
            }

            var gate = BackAt(-4f);
            foreach (var v in new[] { 1.04f, 1.2f, 1.36f })
            {
                SolidShapes.Box(paint, gate, -1.15f, 1.15f, v, v + 0.04f, 0f, 0.012f, 0.85f, false, false);
            }

            foreach (var side in new[] { -1, 1 })
            {
                SolidShapes.Box(p.Trim(Rgb.Chrome), gate, side * 1.05f - 0.04f, side * 1.05f + 0.04f, 1.2f, 1.32f, 0f, 0.03f, 1f, false, false);
                Decals.Logo(p.Trim(Brands.CircusLazar.Accent), gate, Brands.CircusLazar.Logo, side * 0.66f, 1.15f, 0.12f, 0.016f, 1f);
            }

            Decals.Text(p.Trim(Brands.CircusLazar.Secondary), gate, Brands.CircusLazar.Name, 0f, 1.14f, 0.02f, 0.016f, 1f);
        }

        // Rear bumper with plate, tail lamps in chrome frames, a tailpipe, the fuel tank and the battery box.
        static void Rear(VehicleParts p)
        {
            SolidShapes.ChamferBox(p.Trim(Rgb.Steel), 0f, 0.4f, -4.12f, 2.44f, 0.26f, 0.16f, 0.05f, 1f);
            var bumper = BackAt(-4.2f);
            SolidShapes.Box(p.Trim(Rgb.Cream), bumper, -0.2f, 0.2f, 0.44f, 0.56f, 0f, 0.012f, 1f, false, false);
            Decals.Text(p.Trim(Rgb.Black), bumper, Brands.PlateText, 0f, 0.5f, 0.0095f, 0.016f, 1f);

            var gate = BackAt(-4f);
            foreach (var side in new[] { -1, 1 })
            {
                SolidShapes.RingFrame(p.Trim(Rgb.Chrome), gate, -side * 1f, 0.78f, 0.22f, 0.26f, 0.16f, 0.2f, 0.04f, 1f);
                SolidShapes.Pane(p.Trim(Rgb.TailGlass), gate, -side * 1f, 0.78f, 0.16f, 0.2f, 0.006f, 1f);
                SolidShapes.Box(p.Trim(Rgb.Rubber), WallFrame.World, side * 0.85f, side * 1.2f, 0.2f, 0.55f, -3.35f, -3.32f, 0.9f, true, false);
            }

            PartShapes.Drum(p.Trim(Rgb.Steel), PartShapes.AlongZ, -0.85f, 0.3f, -4.1f, -4.34f, 0.055f, 0.055f, 8, 0.9f, false, true);
            PartShapes.Drum(p.Trim(Rgb.Steel), PartShapes.AlongX, 0f, 0.4f, 1.1f, 1.42f, 0.25f, 0.25f, 10, 0.9f, true, true);
            SolidShapes.Box(p.Trim(Rgb.Steel), WallFrame.World, -1.1f, -1.4f, 0.3f, 0.62f, 1f, 1.5f, 0.85f, true, false);
        }
    }
}
