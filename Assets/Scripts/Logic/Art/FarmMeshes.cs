using System;
using CircusGame.Character;
using CircusGame.World;
using static CircusGame.Art.Frames;

namespace CircusGame.Art
{
    /// <summary>
    /// The slow traffic on the roads into Braila (#468), in the style of <see cref="CarMeshes"/>: a farm tractor and a horse cart with a
    /// horse, as <see cref="VehicleParts"/> (paint = the machine's or the cart's body colour, trim = everything with its own colour).
    /// Local space: +z forward, ground at y = 0.
    /// </summary>
    public static class FarmMeshes
    {
        static readonly Rgb k_Hub = new Rgb(0.30f, 0.30f, 0.33f);
        static readonly Rgb k_Line = new Rgb(0.07f, 0.05f, 0.04f);
        static readonly Rgb k_Wood = new Rgb(0.45f, 0.33f, 0.20f);
        static readonly Rgb k_Hay = new Rgb(0.88f, 0.72f, 0.36f);
        static readonly Rgb k_Horse = new Rgb(0.45f, 0.30f, 0.20f);
        static readonly Rgb k_Mane = new Rgb(0.16f, 0.11f, 0.08f);

        /// <summary>A farm tractor with its hay trailer, 7.6 m long, 2.2 m wide, 2.8 m high: bonnet with grille and lamps, cab with glass and roof, fenders, big rear and small front wheels, exhaust and a drawbar.</summary>
        public static VehicleParts Tractor()
        {
            var p = new VehicleParts();
            // Bonnet, grille and lamps at the front.
            SolidShapes.ChamferBox(p.Paint, 0f, 0.62f, 1.25f, 0.9f, 0.8f, 1.8f, 0.1f, 0.95f);
            SolidShapes.ChamferBox(p.Paint, 0f, 0.55f, -0.45f, 1.1f, 0.9f, 1.5f, 0.08f, 0.9f);
            var front = FrontAt(2.152f);
            SolidShapes.Pane(p.Trim(Rgb.Black), front, 0f, 1.05f, 0.62f, 0.5f, 0.004f, 0.8f);
            for (var k = -2; k <= 2; k++)
            {
                SolidShapes.Box(p.Trim(Rgb.Chrome), front, k * 0.1f - 0.012f, k * 0.1f + 0.012f, 0.84f, 1.26f, 0.004f, 0.02f, 1f, false, false);
            }

            foreach (var side in new[] { -1, 1 })
            {
                PartShapes.Drum(p.Trim(Rgb.Chrome), front, side * 0.36f, 1.28f, 0f, 0.03f, 0.1f, 0.1f, 10, 1f, false, true);
                PartShapes.Drum(p.Trim(Rgb.HeadGlass), front, side * 0.36f, 1.28f, 0.03f, 0.042f, 0.075f, 0.065f, 10, 1f, false, true);

                // Wheels: big and small, hub caps in paint.
                PartShapes.Tyre(p.Trim(Rgb.Rubber), side * 1.0f, 0.8f, -0.5f, 0.8f, 0.46f, 14, 1f);
                PartShapes.Drum(p.Trim(k_Hub), PartShapes.AlongX, -0.5f, 0.8f, side * 1.0f + side * 0.23f, side * 1.0f + side * 0.27f, 0.3f, 0.26f, 10, 1f, false, true);
                PartShapes.Tyre(p.Trim(Rgb.Rubber), side * 0.8f, 0.45f, 1.7f, 0.45f, 0.26f, 12, 1f);
                PartShapes.Drum(p.Trim(k_Hub), PartShapes.AlongX, 1.7f, 0.45f, side * 0.8f + side * 0.13f, side * 0.8f + side * 0.16f, 0.17f, 0.14f, 8, 1f, false, true);
                // Fender over the big wheel and the step beside the cab.
                SolidShapes.ChamferBox(p.Paint, side * 1.0f, 1.62f, -0.5f, 0.62f, 0.06f, 1.5f, 0.03f, 0.95f);
                SolidShapes.ChamferBox(p.Paint, side * 0.64f, 1.2f, -0.5f, 0.1f, 0.42f, 1.2f, 0.03f, 0.85f);
                SolidShapes.Box(p.Trim(Rgb.Steel), WallFrame.World, side * 0.62f - 0.12f, side * 0.62f + 0.12f, 0.92f, 0.96f, -0.3f, 0.2f, 0.8f, true, true);
            }

            // Cab: glass block between four painted pillars and a roof.
            SolidShapes.Block(p.Trim(Rgb.Glass), 0f, 1.5f, -0.55f, 1.12f, 1.12f, 1.2f, 0.95f);
            foreach (var sx in new[] { -1, 1 })
            {
                foreach (var z in new[] { -1.12f, 0.02f })
                {
                    SolidShapes.Beam(p.Paint, new Pt(sx * 0.58f, 1.45f, z), new Pt(sx * 0.62f, 2.7f, z + (z < -0.5f ? -0.1f : 0.1f)), 0.09f, 0.9f);
                }
            }

            SolidShapes.ChamferBox(p.Paint, 0f, 2.66f, -0.55f, 1.5f, 0.09f, 1.6f, 0.04f, 1f);
            SolidShapes.Block(p.Trim(Rgb.Black), 0f, 1.45f, -0.55f, 0.5f, 0.06f, 0.5f, 0.7f); // the seat's shadow

            // Exhaust with a flap, a hitch and a plate-sized tail lamp pair.
            SolidShapes.Cylinder(p.Trim(Rgb.Steel), 0.32f, 1.4f, 1.7f, 0.05f, 0.95f, 8, 0.8f);
            SolidShapes.Cone(p.Trim(k_Line), 0.32f, 2.35f, 1.7f, 0.07f, 0.08f, 8, 0.8f);
            SolidShapes.Block(p.Trim(Rgb.Steel), 0f, 0.4f, -1.4f, 0.22f, 0.12f, 0.45f, 0.8f);
            foreach (var side in new[] { -1, 1 })
            {
                SolidShapes.Box(p.Trim(Rgb.TailGlass), BackAt(-1.2f), side * 0.4f - 0.06f, side * 0.4f + 0.06f, 1.0f, 1.1f, 0f, 0.02f, 1f, false, false);
            }

            // The hay trailer behind (the old model had one): bed, slatted sides, a heap of hay and two wheels.
            SolidShapes.ChamferBox(p.Trim(k_Wood), 0f, 0.8f, -3.7f, 1.9f, 0.14f, 3.6f, 0.03f, 0.9f);
            foreach (var sx in new[] { -1, 1 })
            {
                for (var k = 0; k < 2; k++)
                {
                    SolidShapes.Box(p.Trim(k_Wood.Scaled(0.9f)), WallFrame.World, sx * 0.93f - 0.025f, sx * 0.93f + 0.025f, 0.95f + k * 0.28f, 1.15f + k * 0.28f, -5.45f, -1.95f, 0.85f, true, true);
                }

                PartShapes.Tyre(p.Trim(Rgb.Rubber), sx * 1.0f, 0.5f, -4.1f, 0.5f, 0.28f, 12, 1f);
                PartShapes.Drum(p.Trim(k_Hub), PartShapes.AlongX, -4.1f, 0.5f, sx * 1.0f + sx * 0.14f, sx * 1.0f + sx * 0.17f, 0.18f, 0.15f, 8, 1f, false, true);
            }

            SolidShapes.ChamferBox(p.Trim(k_Hay), 0f, 0.94f, -3.65f, 1.7f, 1.0f, 3.2f, 0.25f, 0.95f);
            SolidShapes.Beam(p.Trim(Rgb.Steel), new Pt(0f, 0.55f, -2.0f), new Pt(0f, 0.45f, -1.4f), 0.09f, 0.8f);
            return p.Finish();
        }

        /// <summary>
        /// A horse cart with its horse, 6 m long from the horse's nose to the tailboard: a planked bed with slatted sides and a heap of
        /// hay on two spoked wheels, shafts, and a brown horse with a body, neck, head, ears, mane, tail, harness and four jointed legs.
        /// </summary>
        public static VehicleParts HorseCart()
        {
            var p = new VehicleParts();
            // Cart: bed in paint, slats and hay in trim.
            SolidShapes.ChamferBox(p.Paint, 0f, 0.9f, -1.2f, 1.7f, 0.18f, 2.8f, 0.04f, 0.95f);
            foreach (var sx in new[] { -1, 1 })
            {
                for (var k = 0; k < 3; k++)
                {
                    SolidShapes.Box(p.Paint, WallFrame.World, sx * 0.85f - 0.04f, sx * 0.85f + 0.04f, 1.08f + k * 0.2f, 1.24f + k * 0.2f, -2.6f, 0.2f, 0.85f - 0.05f * k, true, true);
                }

                foreach (var z in new[] { -2.55f, -1.2f, 0.15f })
                {
                    SolidShapes.Block(p.Trim(k_Wood), sx * 0.85f, 1.08f, z, 0.09f, 0.6f, 0.09f, 0.8f);
                }

                // Spoked wheel: a wooden disc with an iron rim and spokes raised on the outer face.
                var x = sx * 0.95f;
                PartShapes.Drum(p.Trim(k_Wood), PartShapes.AlongX, -1.2f, 0.65f, x - 0.05f, x + 0.05f, 0.6f, 0.6f, 14, 0.9f, true, true);
                PartShapes.Drum(p.Trim(Rgb.Steel), PartShapes.AlongX, -1.2f, 0.65f, x - 0.055f, x + 0.055f, 0.65f, 0.65f, 14, 0.8f, false, false);
                var face = x + sx * 0.05f;
                PartShapes.Drum(p.Trim(k_Hub), PartShapes.AlongX, -1.2f, 0.65f, face, face + sx * 0.06f, 0.12f, 0.09f, 8, 1f, false, true);
                for (var k = 0; k < 8; k++)
                {
                    var a = k * (float)Math.PI / 4f;
                    SolidShapes.Beam(p.Trim(k_Wood.Scaled(0.7f)), new Pt(face + sx * 0.02f, 0.65f + (float)Math.Sin(a) * 0.1f, -1.2f + (float)Math.Cos(a) * 0.1f),
                        new Pt(face + sx * 0.02f, 0.65f + (float)Math.Sin(a) * 0.55f, -1.2f + (float)Math.Cos(a) * 0.55f), 0.05f, 0.9f);
                }
            }

            SolidShapes.ChamferBox(p.Trim(k_Hay), 0f, 1.1f, -1.5f, 1.5f, 0.75f, 2.1f, 0.25f, 0.95f);

            // Horse: a barrel, neck, head, ears, mane, tail, collar and four legs.
            const float zc = 1.95f;
            var horse = p.Trim(k_Horse);
            horse.Append(RingLoft.Build(new[]
            {
                new LoftRing(-0.92f, 0f, 0f), new LoftRing(-0.84f, 0.15f, 0.19f, 0f, 0f, 0.8f), new LoftRing(-0.55f, 0.2f, 0.26f, 0f, 0f, 0.95f),
                new LoftRing(-0.1f, 0.2f, 0.27f, 0f, 0f, 1f), new LoftRing(0.4f, 0.19f, 0.26f, 0f, 0f, 0.95f), new LoftRing(0.82f, 0.15f, 0.22f, 0f, 0f, 0.85f),
                new LoftRing(0.94f, 0f, 0f, 0f, 0f, 0.8f),
            }, 12, false, false).RotateX(90f).Translate(0f, 1.3f, zc).TintAll(k_Horse.R, k_Horse.G, k_Horse.B));
            var neckBase = new Pt(0f, 1.38f, zc + 0.65f);
            horse.Append(RingLoft.Build(new[]
            {
                new LoftRing(-0.05f, 0.13f, 0.15f, 0f, 0f, 0.85f), new LoftRing(0.3f, 0.095f, 0.12f, 0f, 0f, 0.95f), new LoftRing(0.7f, 0.075f, 0.09f, 0f, 0f, 1f),
            }, 10, true, true).RotateX(41f).Translate(neckBase.X, neckBase.Y, neckBase.Z).TintAll(k_Horse.R, k_Horse.G, k_Horse.B));
            var headBase = new Pt(0f, neckBase.Y + 0.7f * 0.755f, neckBase.Z + 0.7f * 0.656f);
            horse.Append(RingLoft.Build(new[]
            {
                new LoftRing(-0.05f, 0.085f, 0.1f, 0f, 0f, 0.95f), new LoftRing(0.15f, 0.075f, 0.09f, 0f, 0f, 1f), new LoftRing(0.35f, 0.055f, 0.06f, 0f, 0f, 0.95f),
                new LoftRing(0.5f, 0.05f, 0.05f, 0f, 0f, 0.85f),
            }, 10, true, true).RotateX(120f).Translate(headBase.X, headBase.Y, headBase.Z).TintAll(k_Horse.R * 0.9f, k_Horse.G * 0.9f, k_Horse.B * 0.9f));
            p.Trim(k_Horse);
            foreach (var sx in new[] { -1, 1 })
            {
                SolidShapes.Cone(p.TrimData, sx * 0.05f, headBase.Y + 0.06f, headBase.Z - 0.04f, 0.025f, 0.12f, 6, 0.9f);
                // Legs: thigh and cannon with a knee, then a dark hoof.
                foreach (var z in new[] { zc + 0.55f, zc - 0.6f })
                {
                    var knee = new Pt(sx * 0.13f, 0.55f, z + (z > zc ? 0.03f : -0.07f));
                    SolidShapes.Beam(p.TrimData, new Pt(sx * 0.14f, 1.2f, z), knee, 0.13f, 0.95f);
                    SolidShapes.Beam(p.TrimData, knee, new Pt(sx * 0.13f, 0.08f, z + 0.01f), 0.08f, 0.9f);
                    SolidShapes.Block(p.Trim(k_Mane), sx * 0.13f, 0f, z + 0.01f, 0.12f, 0.1f, 0.14f, 0.7f);
                    p.Trim(k_Horse);
                }
            }

            p.Trim(k_Mane);
            SolidShapes.Beam(p.TrimData, new Pt(0f, neckBase.Y + 0.12f, neckBase.Z + 0.02f), new Pt(0f, headBase.Y + 0.1f, headBase.Z - 0.05f), 0.07f, 0.8f);
            SolidShapes.Beam(p.TrimData, new Pt(0f, 1.45f, zc - 0.9f), new Pt(0f, 0.75f, zc - 1.1f), 0.1f, 0.75f);
            // Harness: a collar, a girth strap and the two shafts back to the cart.
            p.Trim(Rgb.Rust);
            SolidShapes.Beam(p.TrimData, new Pt(-0.2f, 1.35f, zc + 0.55f), new Pt(0.2f, 1.35f, zc + 0.55f), 0.1f, 0.8f);
            SolidShapes.Beam(p.TrimData, new Pt(-0.21f, 1.1f, zc + 0.1f), new Pt(0.21f, 1.1f, zc + 0.1f), 0.06f, 0.8f);
            p.Trim(k_Wood);
            foreach (var sx in new[] { -1, 1 })
            {
                SolidShapes.Beam(p.TrimData, new Pt(sx * 0.45f, 1.0f, 0.15f), new Pt(sx * 0.28f, 1.2f, zc + 0.5f), 0.08f, 0.85f);
            }

            return p.Finish();
        }
    }
}
