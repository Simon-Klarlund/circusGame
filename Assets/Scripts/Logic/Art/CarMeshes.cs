using CircusGame.Character;
using CircusGame.World;
using static CircusGame.Art.Frames;

namespace CircusGame.Art
{
    /// <summary>
    /// The cars on the road (#450), on a lighter budget than the truck: the Cerbul saloon (also the police car) and the Cerbul van, with
    /// bevelled bodies, a glass cabin between painted pillars and roof, round headlights, a grille with badge and make, bumpers with plates,
    /// tail lamps, door seams, mirrors and tyres with hubs. Local space: +z forward, ground at y = 0; the paint mesh takes the car colour.
    /// </summary>
    public static class CarMeshes
    {
        static readonly Rgb k_Line = new Rgb(0.07f, 0.05f, 0.04f);
        static readonly Rgb k_Hub = new Rgb(0.30f, 0.30f, 0.33f);
        static readonly Rgb k_PoliceBlue = new Rgb(0.10f, 0.16f, 0.42f);

        /// <summary>The police car's body colour (navy); white doors are trim.</summary>
        public static readonly Rgb PoliceNavy = new Rgb(0.12f, 0.16f, 0.28f);

        /// <summary>The saloon: 4.1 m long, 1.74 m wide, 1.57 m high. <paramref name="police"/> adds white doors, lettering and a light bar.</summary>
        public static VehicleParts Sedan(string plate, bool police = false)
        {
            var p = new VehicleParts();
            const float hw = 0.87f;
            SolidShapes.ChamferBox(p.Paint, 0f, 0.3f, 0f, hw * 2f, 0.64f, 4f, 0.12f, 0.92f);

            // The cabin: a glass hull between painted pillars and a roof.
            var glass = p.Trim(Rgb.Glass);
            Hull(glass, 0.94f, 1.5f, 0.95f, 0.55f, -1.55f, -1.15f, 0.78f, 0.66f, 0.95f);
            foreach (var side in new[] { -1, 1 })
            {
                SolidShapes.Beam(p.Paint, new Pt(side * 0.78f, 0.94f, 0.95f), new Pt(side * 0.66f, 1.5f, 0.55f), 0.09f, 0.9f);
                SolidShapes.Beam(p.Paint, new Pt(side * 0.78f, 0.94f, -1.55f), new Pt(side * 0.66f, 1.5f, -1.15f), 0.11f, 0.9f);
                SolidShapes.Beam(p.Paint, new Pt(side * 0.78f, 0.94f, -0.3f), new Pt(side * 0.66f, 1.5f, -0.3f), 0.07f, 0.9f);
            }

            SolidShapes.ChamferBox(p.Paint, 0f, 1.5f, -0.3f, 1.46f, 0.07f, 1.8f, 0.04f, 1f);

            Front(p, 2f, 0.55f, 0.73f, 0.62f, 0.9f, plate);
            Rear(p, -2f, 0.66f, 0.65f, 0.9f, plate);
            Wheels(p, 0.76f, 1.3f, 0.35f, 0.22f, hw, 14, 0.42f);
            foreach (var side in new[] { -1, 1 })
            {
                var wall = SideAt(side, hw + 0.002f);
                SolidShapes.RingFrame(p.Trim(k_Line), wall, -side * 0.25f, 0.59f, 1f, 0.42f, 0.985f, 0.405f, 0.006f, 1f);
                SolidShapes.RingFrame(p.Trim(k_Line), wall, -side * -0.9f, 0.59f, 1.1f, 0.42f, 1.085f, 0.405f, 0.006f, 1f);
                SolidShapes.Box(p.Trim(Rgb.Chrome), wall, -side * -0.12f, -side * 0.02f, 0.72f, 0.745f, 0f, 0.02f, 1f, false, false);
                SolidShapes.Box(p.Trim(Rgb.Chrome), wall, -side * -1.32f, -side * -1.22f, 0.72f, 0.745f, 0f, 0.02f, 1f, false, false);
                SolidShapes.ChamferBox(p.Trim(Rgb.Black), side * 0.95f, 0.96f, 0.62f, 0.1f, 0.1f, 0.14f, 0.03f, 1f);
            }

            if (police)
            {
                PoliceDress(p, hw);
            }

            return p.Finish();
        }

        /// <summary>The van: 5.6 m long, 2 m wide, 2.25 m high, a cream stripe down the sides and the make on the back doors.</summary>
        public static VehicleParts Van(string plate)
        {
            var p = new VehicleParts();
            SolidShapes.ChamferBox(p.Paint, 0f, 0.35f, -0.35f, 2f, 1.9f, 4.5f, 0.15f, 0.92f);
            SolidShapes.ChamferBox(p.Paint, 0f, 0.35f, 2.4f, 1.9f, 0.95f, 1.1f, 0.12f, 0.95f);
            SolidShapes.Pane(p.Trim(Rgb.Glass), FrontAt(1.9f), 0f, 1.75f, 1.7f, 0.6f, 0.005f, 0.95f);
            foreach (var side in new[] { -1, 1 })
            {
                var wall = SideAt(side, 1.002f);
                SolidShapes.Pane(p.Trim(Rgb.Glass), wall, -side * 1.35f, 1.72f, 0.9f, 0.55f, 0.004f, 0.95f);
                SolidShapes.Box(p.Trim(Rgb.Cream), wall, -side * -2.5f, -side * 1.8f, 1.1f, 1.35f, 0f, 0.01f, 1f, false, false);
                SolidShapes.RingFrame(p.Trim(k_Line), wall, -side * 1.35f, 1.0f, 1.0f, 1.3f, 0.985f, 1.285f, 0.006f, 1f);
                SolidShapes.Box(p.Trim(Rgb.Chrome), wall, -side * 0.95f, -side * 0.85f, 1.1f, 1.135f, 0f, 0.02f, 1f, false, false);
                SolidShapes.ChamferBox(p.Trim(Rgb.Black), side * 1.08f, 1.55f, 1.8f, 0.1f, 0.3f, 0.14f, 0.03f, 1f);
            }

            Front(p, 2.95f, 0.55f, 0.95f, 0.85f, 0.95f, plate);
            Rear(p, -2.6f, 1f, 0.8f, 0.9f, plate);
            var back = BackAt(-2.6f);
            Decals.Text(p.Trim(Rgb.Cream), back, Brands.Cerbul.Name, 0f, 1.6f, 0.03f, 0.008f, 1f);
            Wheels(p, 0.86f, 1.65f, 0.4f, 0.24f, 1f, 14, 0.48f, 1.7f, -1.6f);
            return p.Finish();
        }

        // Grille with badge and make, round headlights and the bumper with plate at the front face z; hw is half the grille width.
        static void Front(VehicleParts p, float z, float grilleWidthHalf, float textV, float lightY, float lightX, string plate)
        {
            var f = FrontAt(z);
            var grilleV = textV - 0.18f;
            SolidShapes.Pane(p.Trim(Rgb.Black), f, 0f, grilleV, grilleWidthHalf * 1.3f, 0.16f, 0.004f, 0.8f);
            for (var k = -1; k <= 1; k++)
            {
                SolidShapes.Box(p.Trim(Rgb.Chrome), f, -grilleWidthHalf * 0.65f, grilleWidthHalf * 0.65f, grilleV + k * 0.045f - 0.01f, grilleV + k * 0.045f + 0.01f, 0.004f, 0.02f, 1f, false, false);
            }

            SolidShapes.Disc(p.Trim(Rgb.Chrome), f, 0f, grilleV, 0.05f, 0.025f, 10, 1f);
            Decals.Logo(p.Trim(Brands.Cerbul.Accent), f, Brands.Cerbul.Logo, 0f, grilleV, 0.06f, 0.027f, 1f);
            Decals.Text(p.Trim(Rgb.Chrome), f, Brands.Cerbul.Name, 0f, textV, 0.0105f, 0.006f, 1f);
            foreach (var side in new[] { -1, 1 })
            {
                PartShapes.Drum(p.Trim(Rgb.Chrome), f, side * lightX * 0.72f, lightY, 0f, 0.03f, 0.1f, 0.1f, 10, 1f, false, true);
                PartShapes.Drum(p.Trim(Rgb.HeadGlass), f, side * lightX * 0.72f, lightY, 0.03f, 0.042f, 0.075f, 0.065f, 10, 1f, false, true);
            }

            SolidShapes.ChamferBox(p.Trim(Rgb.Steel), 0f, 0.3f, z + 0.02f, 1.8f, 0.2f, 0.14f, 0.04f, 1f);
            Plate(p, FrontAt(z + 0.09f), 0.4f, plate);
        }

        // Tail lamps in chrome frames, a bumper and the plate at the back face z.
        static void Rear(VehicleParts p, float z, float lampY, float lampX, float shade, string plate)
        {
            var b = BackAt(z);
            foreach (var side in new[] { -1, 1 })
            {
                SolidShapes.RingFrame(p.Trim(Rgb.Chrome), b, -side * lampX, lampY, 0.24f, 0.13f, 0.19f, 0.09f, 0.03f, shade);
                SolidShapes.Pane(p.Trim(Rgb.TailGlass), b, -side * lampX, lampY, 0.19f, 0.09f, 0.005f, 1f);
            }

            SolidShapes.ChamferBox(p.Trim(Rgb.Steel), 0f, 0.3f, z - 0.02f, 1.8f, 0.2f, 0.14f, 0.04f, 1f);
            Plate(p, BackAt(z - 0.09f), 0.4f, plate);
        }

        static void Plate(VehicleParts p, WallFrame f, float v, string plate)
        {
            SolidShapes.Box(p.Trim(Rgb.Cream), f, -0.19f, 0.19f, v - 0.055f, v + 0.055f, 0f, 0.008f, 1f, false, false);
            Decals.Text(p.Trim(Rgb.Black), f, plate, 0f, v - 0.005f, 0.0085f, 0.011f, 1f);
        }

        // Four tyres with hubs and a dark well and flared lip over each wheel. z1 is the front axle, z2 the rear (the negative of z1 if omitted).
        static void Wheels(VehicleParts p, float wheelX, float z1, float radius, float width, float bodyHalf, int segments, float archRadius,
            float frontZ = float.NaN, float rearZ = float.NaN)
        {
            var zs = new[] { float.IsNaN(frontZ) ? z1 : frontZ, float.IsNaN(rearZ) ? -z1 : rearZ };
            foreach (var side in new[] { -1, 1 })
            {
                foreach (var z in zs)
                {
                    var cx = side * wheelX;
                    PartShapes.Tyre(p.Trim(Rgb.Rubber), cx, radius, z, radius, width, segments, 1f);
                    PartShapes.Drum(p.Trim(k_Line), PartShapes.AlongX, z, archRadius, side * (bodyHalf - 0.004f), side * (bodyHalf + 0.003f), archRadius, archRadius, 10, 1f, false, true);
                    PartShapes.ArchLip(p.Paint, side, bodyHalf - 0.002f, radius, z, archRadius, 0.04f, 0.05f, 6, 0.95f);
                    var face = side * (wheelX + width * 0.5f);
                    PartShapes.Drum(p.Trim(Rgb.Steel), PartShapes.AlongX, z, radius, face - side * 0.01f, face + side * 0.02f, radius * 0.62f, radius * 0.58f, 10, 1f, false, true);
                    PartShapes.Drum(p.Trim(k_Hub), PartShapes.AlongX, z, radius, face + side * 0.015f, face + side * 0.04f, radius * 0.22f, radius * 0.18f, 8, 1f, false, true);
                }
            }
        }

        // A convex hull between a bottom and a top rectangle, flat shaded: front and back lean, the sides narrow towards the roof.
        static void Hull(MeshData m, float y0, float y1, float zf0, float zf1, float zb0, float zb1, float hw0, float hw1, float shade)
        {
            var inside = new Pt(0f, (y0 + y1) * 0.5f, (zf0 + zf1 + zb0 + zb1) * 0.25f);
            Pt B(float x, float z) => new Pt(x, y0, z);
            Pt T(float x, float z) => new Pt(x, y1, z);
            SolidShapes.Face(m, inside, true, shade, B(-hw0, zf0), B(hw0, zf0), T(hw1, zf1), T(-hw1, zf1));
            SolidShapes.Face(m, inside, true, shade, B(-hw0, zb0), B(hw0, zb0), T(hw1, zb1), T(-hw1, zb1));
            SolidShapes.Face(m, inside, true, shade, B(-hw0, zb0), B(-hw0, zf0), T(-hw1, zf1), T(-hw1, zb1));
            SolidShapes.Face(m, inside, true, shade, B(hw0, zb0), B(hw0, zf0), T(hw1, zf1), T(hw1, zb1));
            SolidShapes.Face(m, inside, true, shade * 1.1f, T(-hw1, zb1), T(hw1, zb1), T(hw1, zf1), T(-hw1, zf1));
            SolidShapes.Face(m, inside, true, shade * 0.6f, B(-hw0, zb0), B(hw0, zb0), B(hw0, zf0), B(-hw0, zf0));
        }

        // White door panels, the POLITIA lettering and a gold star on both sides, and a blue and red light bar on the roof.
        static void PoliceDress(VehicleParts p, float hw)
        {
            foreach (var side in new[] { -1, 1 })
            {
                var wall = SideAt(side, hw + 0.004f);
                SolidShapes.Box(p.Trim(Rgb.Cream), wall, -side * 0.75f, -side * -1.45f, 0.4f, 0.8f, 0f, 0.006f, 1f, false, false);
                Decals.Text(p.Trim(k_PoliceBlue), wall, Brands.PoliceText, side * 0.35f, 0.6f, 0.03f, 0.01f, 1f);
                Decals.Logo(p.Trim(Rgb.Gold), wall, LogoShape.Star, -side * 0.45f, 0.6f, 0.2f, 0.01f, 1f);
            }

            SolidShapes.Box(p.Trim(Rgb.Black), WallFrame.World, -0.45f, 0.45f, 1.57f, 1.62f, -0.55f, -0.05f, 0.9f, true, false);
            SolidShapes.Box(p.Trim(new Rgb(0.2f, 0.35f, 0.95f)), WallFrame.World, -0.42f, -0.02f, 1.62f, 1.72f, -0.5f, -0.1f, 1f, true, false);
            SolidShapes.Box(p.Trim(new Rgb(0.95f, 0.15f, 0.12f)), WallFrame.World, 0.02f, 0.42f, 1.62f, 1.72f, -0.5f, -0.1f, 1f, true, false);
        }
    }
}
