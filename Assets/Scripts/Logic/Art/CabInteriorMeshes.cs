using System;
using CircusGame.Character;
using CircusGame.World;
using static CircusGame.Art.CabShapes;

namespace CircusGame.Art
{
    /// <summary>
    /// The inside of the truck's cab (#452), a worn 1950s pickup cab in soft low-poly: a painted dashboard worn to bare metal and rust with a
    /// fan-shaped red speedometer, round knobs, toggles, an ignition with a key, a radio and a glovebox with a Carpatica badge; a thin
    /// two-spoke wheel with a horn ring on a column with a shifter; a quilted brown bench; door panels with window cranks and handles; a
    /// rear-view mirror, a sun visor, a dome light, a rubber mat and pedals; and dangling bits (a fuzzy charm with a medallion, a pouch,
    /// tangled wires). Looks only, no colliders. Local space is the truck's (+z forward, y up, the driver at x = -0.5), so it sits inside the grey-box
    /// cab and never leaves it (<see cref="CabMinX"/> to <see cref="CabMaxZ"/>), and the art model's bounds do not change.
    /// The pieces that move are separate meshes: <see cref="Wheel"/>, <see cref="Needle"/> and <see cref="Charm"/>.
    /// </summary>
    public static class CabInteriorMeshes
    {
        /// <summary>The room inside the cab that every part of <see cref="Build"/> stays in (the grey-box cab's inner faces, the floor and the roof liner).</summary>
        public const float CabMinX = -1.1f, CabMaxX = 1.1f, CabMinY = 1.04f, CabMaxY = 2.36f, CabMinZ = 2.1f, CabMaxZ = 4.06f;

        /// <summary>The steering wheel's rim radius (m). The driver's hands grip it at about this distance from its centre.</summary>
        public const float WheelRadius = 0.2f;

        /// <summary>Where the wheel's centre is, in the truck's space (the pivot of the "Steering Wheel" object).</summary>
        public static readonly Pt WheelCentre = new Pt(-0.5f, 1.62f, 3.38f);

        /// <summary>The speedometer's plate: leans back 31 degrees to look up at the driver.</summary>
        public static readonly WallFrame SpeedoFrame = Tilted(new Pt(-0.5f, 1.575f, 3.65f), 31f);

        /// <summary>Where the speedometer needle pivots (on <see cref="SpeedoFrame"/>, a hair above the face).</summary>
        public static readonly Pt SpeedoHub = SpeedoFrame.At(0f, SpeedoHubV, 0.007f);

        /// <summary>The upright dashboard front the small dials, switches and the glovebox sit on.</summary>
        public static readonly WallFrame DashFront = DashFace(3.64f);

        /// <summary>Where the fuel gauge needle pivots (on <see cref="DashFront"/>).</summary>
        public static readonly Pt FuelHub = DashFront.At(FuelU, SmallDialV - 0.012f, 0.0175f);

        /// <summary>Where the temperature gauge needle pivots (on <see cref="DashFront"/>).</summary>
        public static readonly Pt TemperatureHub = DashFront.At(TemperatureU, SmallDialV - 0.012f, 0.0175f);

        /// <summary>Where the charm's thread is tied: under the rear-view mirror's right end.</summary>
        public static readonly Pt CharmAttach = new Pt(0.14f, 2.2f, 3.95f);

        /// <summary>Length of the speedometer needle and of the small gauge needles (m).</summary>
        public const float SpeedoNeedleLength = 0.1f, SmallNeedleLength = 0.034f;

        const float SpeedoHubV = -0.05f;
        const float FuelU = -0.9f, TemperatureU = -0.22f, SmallDialV = 1.335f;

        static readonly Rgb k_Copper = new Rgb(0.68f, 0.45f, 0.27f);
        static readonly Rgb k_CopperLight = new Rgb(0.74f, 0.54f, 0.33f);
        static readonly Rgb k_Silver = new Rgb(0.62f, 0.61f, 0.56f);
        static readonly Rgb k_Bare = new Rgb(0.66f, 0.60f, 0.52f);
        static readonly Rgb k_Rust = new Rgb(0.46f, 0.24f, 0.12f);
        static readonly Rgb k_Leather = new Rgb(0.46f, 0.25f, 0.14f);
        static readonly Rgb k_LeatherLight = new Rgb(0.62f, 0.40f, 0.25f);
        static readonly Rgb k_Stitch = new Rgb(0.19f, 0.10f, 0.06f);
        static readonly Rgb k_Mat = new Rgb(0.15f, 0.13f, 0.12f);
        static readonly Rgb k_Pod = new Rgb(0.17f, 0.17f, 0.18f);
        static readonly Rgb k_RedFace = new Rgb(0.74f, 0.17f, 0.10f);
        static readonly Rgb k_Dial = new Rgb(0.87f, 0.83f, 0.70f);
        static readonly Rgb k_Ink = new Rgb(0.12f, 0.08f, 0.06f);
        static readonly Rgb k_Wheel = new Rgb(0.20f, 0.20f, 0.22f);
        static readonly Rgb k_Fur = new Rgb(0.38f, 0.25f, 0.14f);
        static readonly Rgb k_Pouch = new Rgb(0.22f, 0.22f, 0.24f);
        static readonly Rgb k_Panel = new Rgb(0.68f, 0.52f, 0.36f);
        static readonly Rgb k_PanelDark = new Rgb(0.46f, 0.33f, 0.21f);

        // The fan of the speedometer face, as (u, v) pairs: narrow at the hub, wide at the shoulders, flat on top.
        static readonly float[] k_Fan = { -0.06f, -0.065f, 0.06f, -0.065f, 0.215f, 0.035f, 0.15f, 0.085f, -0.15f, 0.085f, -0.215f, 0.035f };

        static MeshData Tint(MeshData m, Rgb c) => m.SetTint(c.R, c.G, c.B);

        /// <summary>The cab's fixed furniture as one mesh with its own colours per vertex.</summary>
        public static MeshData Build()
        {
            var m = new MeshData();
            Floor(m);
            Dash(m);
            Speedo(m);
            Controls(m);
            Column(m);
            Pedals(m);
            Bench(m);
            Door(m, -1);
            Door(m, 1);
            Roof(m);
            UnderDash(m);
            return m;
        }

        /// <summary>
        /// The thin two-spoke steering wheel with its horn ring, in the wheel's own space: the rim lies flat round the y axis, y points at
        /// the driver, and the hub dips a little away from them. <see cref="WheelRadius"/> to the rim's middle.
        /// </summary>
        public static MeshData Wheel()
        {
            var m = new MeshData();
            Torus(Tint(m, k_Wheel), new Pt(0f, 0f, 0f), WheelRadius, 0.012f, 18, 6, 0.95f);
            foreach (var side in new[] { -1f, 1f })
            {
                SolidShapes.Beam(m, new Pt(side * 0.035f, -0.03f, 0f), new Pt(side * 0.11f, -0.018f, 0f), 0.02f, 0.9f);
                SolidShapes.Beam(m, new Pt(side * 0.11f, -0.018f, 0f), new Pt(side * (WheelRadius - 0.008f), 0f, 0f), 0.018f, 0.9f);
            }

            PartShapes.Drum(Tint(m, Rgb.Steel), PartShapes.AlongY, 0f, 0f, -0.05f, -0.005f, 0.05f, 0.042f, 10, 0.9f, true, true);
            Torus(Tint(m, Rgb.Chrome), new Pt(0f, -0.016f, 0f), 0.068f, 0.007f, 12, 4, 0.95f);
            PartShapes.Drum(Tint(m, Rgb.Chrome), PartShapes.AlongY, 0f, 0f, -0.012f, 0.012f, 0.034f, 0.03f, 10, 0.95f, false, true);
            PartShapes.Drum(Tint(m, Rgb.Gold), PartShapes.AlongY, 0f, 0f, 0.012f, 0.016f, 0.018f, 0.018f, 8, 1f, false, true);
            return m;
        }

        /// <summary>
        /// A gauge needle in its own space: it points up the y axis from the origin, faces +z and has a short tail and a hub cap. Turn it about
        /// z to read the dial (clockwise from the front is a negative turn).
        /// </summary>
        public static MeshData Needle(float length, float width, Rgb colour)
        {
            var m = new MeshData();
            SolidShapes.Face(Tint(m, colour), new Pt(0f, 0f, 1f), false, 1f, new Pt(0f, -0.14f * length, 0.002f), new Pt(width * 0.5f, 0f, 0.002f),
                new Pt(0f, length, 0.002f), new Pt(-width * 0.5f, 0f, 0.002f));
            SolidShapes.Disc(Tint(m, Rgb.Chrome), WallFrame.World, 0f, 0f, width * 1.5f, 0.005f, 8, 1f);
            return m;
        }

        /// <summary>
        /// What hangs under the rear-view mirror, with the thread's tie at the origin and everything below it: a thread, a gold medallion with a
        /// star on both faces and a fuzzy pom of two crossed cubes.
        /// </summary>
        public static MeshData Charm()
        {
            var m = new MeshData();
            SolidShapes.Beam(Tint(m, k_Ink), new Pt(0f, 0f, 0f), new Pt(0f, -0.14f, 0f), 0.005f, 0.8f);
            PartShapes.Drum(Tint(m, Rgb.Gold), PartShapes.AlongZ, 0f, -0.07f, -0.004f, 0.004f, 0.024f, 0.024f, 10, 0.95f, true, true);
            Tint(m, new Rgb(0.55f, 0.36f, 0.08f));
            Decals.Logo(m, WallFrame.World, LogoShape.Star, 0f, -0.07f, 0.03f, 0.0045f, 1f);
            Decals.Logo(m, DashFace(0f), LogoShape.Star, 0f, -0.07f, 0.03f, 0.0045f, 1f);
            for (var k = 0; k < 2; k++)
            {
                var cube = new MeshData();
                Tint(cube, k == 0 ? new Rgb(0.92f, 0.45f, 0.55f) : new Rgb(0.95f, 0.78f, 0.35f));
                SolidShapes.ChamferBox(cube, 0f, -0.027f, 0f, 0.054f, 0.054f, 0.054f, 0.014f, 0.95f);
                cube.RotateY(k * 45f + 15f).RotateX(k * 30f).Translate(0f, -0.16f, 0f);
                m.Append(cube);
            }

            return m;
        }

        // A thin flat strip from (u0, v0) to (u1, v1) on a frame, w out of it.
        static void Stroke(MeshData m, WallFrame f, float u0, float v0, float u1, float v1, float thick, float w, float shade)
        {
            float du = u1 - u0, dv = v1 - v0;
            var len = (float)Math.Sqrt(du * du + dv * dv);
            if (len < 1e-5f)
            {
                return;
            }

            float nu = -dv / len * thick * 0.5f, nv = du / len * thick * 0.5f;
            SolidShapes.Face(m, f.At((u0 + u1) * 0.5f, (v0 + v1) * 0.5f, w + 1f), false, shade, f.At(u0 - nu, v0 - nv, w), f.At(u1 - nu, v1 - nv, w),
                f.At(u1 + nu, v1 + nv, w), f.At(u0 + nu, v0 + nv, w));
        }

        // The mat on the cab floor (the art model's floor is at y 1.09) and a slip of paper on it.
        static void Floor(MeshData m)
        {
            SolidShapes.Pane(Tint(m, k_Mat), PartShapes.AlongY, 0f, 3.05f, 2.04f, 1.6f, 1.093f, 0.9f);
            Decals.Quad(Tint(m, Rgb.Cream), PartShapes.AlongY, -0.78f, -0.64f, 3.3f, 3.48f, 1.0945f, 0.95f);
            Decals.Quad(Tint(m, k_Ink), PartShapes.AlongY, -0.75f, -0.67f, 3.37f, 3.38f, 1.095f, 0.8f);
            Decals.Quad(m, PartShapes.AlongY, -0.75f, -0.67f, 3.41f, 3.42f, 1.095f, 0.8f);
        }

        // The painted dashboard: a copper body under a silver top slab that overhangs it, worn to bare metal and rust, with a chrome line,
        // defroster slots and a bit of fur on top.
        static void Dash(MeshData m)
        {
            SolidShapes.Box(Tint(m, k_Copper), WallFrame.World, -1.06f, 1.06f, 1.2f, 1.46f, 3.64f, 4.04f, 0.9f, true, false);
            SolidShapes.ChamferBox(Tint(m, k_Silver), 0f, 1.44f, 3.825f, 2.2f, 0.12f, 0.45f, 0.04f, 0.95f);
            SolidShapes.Box(Tint(m, Rgb.Chrome), DashFront, -1.04f, 1.04f, 1.418f, 1.436f, 0f, 0.012f, 0.95f, false, false);
            Patches(m, DashFront, -1.0f, 1.0f, 1.22f, 1.4f, 9, 0.07f, 0.004f, k_Bare, k_Rust, 452u);
            Patches(m, PartShapes.AlongY, -1.0f, 1.0f, 3.68f, 3.98f, 8, 0.09f, 1.5625f, k_Bare, k_Rust, 453u);
            var slots = Tint(m, k_Ink);
            Decals.Quad(slots, PartShapes.AlongY, -0.9f, -0.15f, 3.985f, 4.005f, 1.5615f, 0.7f);
            Decals.Quad(slots, PartShapes.AlongY, 0.15f, 0.9f, 3.985f, 4.005f, 1.5615f, 0.7f);
            SolidShapes.ChamferBox(Tint(m, k_Fur), 0.62f, 1.56f, 3.84f, 0.2f, 0.03f, 0.13f, 0.01f, 0.9f);
        }

        // The chrome-framed fan-shaped speedometer with its red face, ticks and numbers, in a hood on top of the dash. The needle is its own mesh.
        static void Speedo(MeshData m)
        {
            var s = SpeedoFrame;
            SolidShapes.Box(Tint(m, k_Pod), s, -0.25f, 0.25f, -0.1f, 0.1f, -0.1f, 0f, 0.85f, true, false);
            SolidShapes.Face(Tint(m, Rgb.Chrome), s.At(0f, 0f, 1f), false, 0.95f, Fan(s, 1.12f, 0.003f));
            SolidShapes.Face(Tint(m, k_RedFace), s.At(0f, 0f, 1f), false, 0.95f, Fan(s, 1f, 0.006f));
            Tint(m, Rgb.Cream);
            for (var k = 0; k <= 12; k++)
            {
                var major = k % 2 == 0;
                var a = CabGaugeMath.NeedleDegrees(k / 12f, CabGaugeMath.SpeedoHalfSweep) * (float)Math.PI / 180f;
                float su = (float)Math.Sin(a), cv = (float)Math.Cos(a);
                var r0 = major ? 0.108f : 0.118f;
                const float r1 = 0.132f;
                Stroke(m, s, su * r0, SpeedoHubV + cv * r0, su * r1, SpeedoHubV + cv * r1, major ? 0.0045f : 0.0028f, 0.0075f, 1f);
            }

            var labels = new[] { "0", "20", "40", "60" };
            for (var k = 0; k < labels.Length; k++)
            {
                var a = CabGaugeMath.NeedleDegrees(k / 3f, CabGaugeMath.SpeedoHalfSweep) * (float)Math.PI / 180f;
                Decals.Text(m, s, labels[k], (float)Math.Sin(a) * 0.084f, SpeedoHubV + (float)Math.Cos(a) * 0.084f, 0.0028f, 0.0075f, 1f);
            }

            Decals.Text(m, s, "KMH", 0f, -0.018f, 0.002f, 0.0075f, 1f);
            SolidShapes.Disc(Tint(m, Rgb.Amber), s, -0.17f, 0.045f, 0.009f, 0.011f, 8, 1f);
            SolidShapes.Disc(Tint(m, new Rgb(0.30f, 0.75f, 0.35f)), s, 0.17f, 0.045f, 0.009f, 0.011f, 8, 1f);
        }

        static Pt[] Fan(WallFrame f, float scale, float w)
        {
            var poly = new Pt[k_Fan.Length / 2];
            for (var i = 0; i < poly.Length; i++)
            {
                poly[i] = f.At(k_Fan[i * 2] * scale, 0.01f + (k_Fan[i * 2 + 1] - 0.01f) * scale, w);
            }

            return poly;
        }

        // Fuel and temperature dials, the row of knobs, toggles and the ignition, the radio and the glovebox with its chrome badge.
        static void Controls(MeshData m)
        {
            var f = DashFront;
            SmallDial(m, FuelU, "E", "F");
            SmallDial(m, TemperatureU, "C", "H");

            Toggle(m, f, -0.12f, 1.25f);
            Knob(m, f, -0.04f, 1.25f);
            Ignition(m, f, 0.04f, 1.25f);
            Knob(m, f, 0.12f, 1.25f);
            Toggle(m, f, 0.2f, 1.25f);

            // The radio: chrome face, an amber dial window with a needle, and two knobs.
            SolidShapes.Box(Tint(m, Rgb.Chrome), f, -0.02f, 0.26f, 1.31f, 1.42f, 0f, 0.03f, 0.95f, false, false);
            Decals.Quad(Tint(m, new Rgb(0.45f, 0.26f, 0.06f)), f, 0f, 0.17f, 1.36f, 1.4f, 0.0305f, 1f);
            Decals.Quad(Tint(m, Rgb.Cream), f, 0.07f, 0.075f, 1.36f, 1.4f, 0.031f, 1f);
            Knob(m, f, 0.215f, 1.39f);
            Knob(m, f, 0.215f, 1.34f);

            // The glovebox (Viorel's manual is in it): a lighter door in a chrome frame, a latch and the make's badge.
            const float gu = 0.665f;
            SolidShapes.Box(Tint(m, k_CopperLight), f, 0.38f, 0.95f, 1.26f, 1.44f, 0f, 0.01f, 0.92f, false, false);
            SolidShapes.RingFrame(Tint(m, Rgb.Chrome), f, gu, 1.35f, 0.59f, 0.2f, 0.55f, 0.16f, 0.014f, 0.95f);
            SolidShapes.Box(Tint(m, Rgb.Chrome), f, gu - 0.085f, gu + 0.085f, 1.326f, 1.374f, 0.01f, 0.018f, 0.95f, false, false);
            Decals.Text(Tint(m, Rgb.Black), f, "CARPATICA", gu + 0.02f, 1.35f, 0.0019f, 0.0185f, 1f);
            Decals.Logo(Tint(m, Brands.Carpatica.Accent), f, Brands.Carpatica.Logo, gu - 0.066f, 1.35f, 0.032f, 0.0185f, 1f);
            PartShapes.Drum(Tint(m, Rgb.Chrome), f, 0.9f, 1.39f, 0.01f, 0.022f, 0.014f, 0.012f, 8, 0.95f, false, true);
            Patches(m, f, 0.4f, 0.93f, 1.28f, 1.42f, 3, 0.05f, 0.0125f, k_Bare, k_Rust, 454u);
        }

        static void SmallDial(MeshData m, float u, string low, string high)
        {
            var f = DashFront;
            PartShapes.Drum(Tint(m, Rgb.Chrome), f, u, SmallDialV, 0f, 0.012f, 0.055f, 0.055f, 12, 0.95f, false, true);
            PartShapes.Drum(Tint(m, k_Dial), f, u, SmallDialV, 0.012f, 0.0135f, 0.047f, 0.047f, 12, 1f, false, true);
            Tint(m, k_Ink);
            var hubV = SmallDialV - 0.012f;
            for (var k = 0; k <= 4; k++)
            {
                var a = CabGaugeMath.NeedleDegrees(k / 4f, CabGaugeMath.SmallHalfSweep) * (float)Math.PI / 180f;
                float su = (float)Math.Sin(a), cv = (float)Math.Cos(a);
                Stroke(m, f, u + su * 0.036f, hubV + cv * 0.036f, u + su * 0.044f, hubV + cv * 0.044f, k % 2 == 0 ? 0.004f : 0.0025f, 0.0145f, 1f);
            }

            Decals.Text(m, f, low, u - 0.026f, SmallDialV - 0.026f, 0.002f, 0.0145f, 1f);
            Decals.Text(m, f, high, u + 0.026f, SmallDialV - 0.026f, 0.002f, 0.0145f, 1f);
        }

        // A round pull knob: a chrome bezel and a black knob.
        static void Knob(MeshData m, WallFrame f, float u, float v)
        {
            PartShapes.Drum(Tint(m, Rgb.Chrome), f, u, v, 0f, 0.006f, 0.022f, 0.022f, 8, 0.95f, false, true);
            PartShapes.Drum(Tint(m, Rgb.Black), f, u, v, 0.006f, 0.03f, 0.017f, 0.014f, 8, 0.9f, false, true);
        }

        // A toggle switch: a chrome nut and a short lever with a black tip, pointing up.
        static void Toggle(MeshData m, WallFrame f, float u, float v)
        {
            PartShapes.Drum(Tint(m, Rgb.Chrome), f, u, v, 0f, 0.007f, 0.016f, 0.016f, 8, 0.95f, false, true);
            SolidShapes.Beam(m, f.At(u, v, 0.007f), f.At(u, v + 0.03f, 0.04f), 0.008f, 0.95f);
            SolidShapes.Box(Tint(m, Rgb.Black), f, u - 0.006f, u + 0.006f, v + 0.028f, v + 0.04f, 0.036f, 0.046f, 0.9f, true, true);
        }

        // The ignition: a chrome plate with a keyhole and a gold key in it.
        static void Ignition(MeshData m, WallFrame f, float u, float v)
        {
            PartShapes.Drum(Tint(m, Rgb.Chrome), f, u, v, 0f, 0.008f, 0.027f, 0.027f, 10, 0.95f, false, true);
            Decals.Quad(Tint(m, Rgb.Black), f, u - 0.004f, u + 0.004f, v - 0.014f, v + 0.014f, 0.0085f, 1f);
            SolidShapes.Beam(Tint(m, Rgb.Gold), f.At(u, v, 0.008f), f.At(u, v, 0.038f), 0.006f, 0.95f);
            SolidShapes.Box(m, f, u - 0.011f, u + 0.011f, v - 0.004f, v + 0.016f, 0.038f, 0.043f, 0.95f, true, true);
        }

        // The steering column with a leather cuff, and the column shifter's lever with a chrome knob.
        static void Column(MeshData m)
        {
            // The wheel faces the driver along (0, 0.574, -0.819): the column runs away from them down to the dash.
            SolidShapes.Beam(Tint(m, Rgb.Black), new Pt(-0.5f, 1.586f, 3.429f), new Pt(-0.5f, 1.44f, 3.634f), 0.045f, 0.9f);
            SolidShapes.Beam(Tint(m, k_Leather), new Pt(-0.5f, 1.522f, 3.519f), new Pt(-0.5f, 1.456f, 3.613f), 0.075f, 0.9f);
            SolidShapes.Beam(Tint(m, Rgb.Chrome), new Pt(-0.46f, 1.49f, 3.53f), new Pt(-0.34f, 1.43f, 3.4f), 0.016f, 0.95f);
            SolidShapes.ChamferBox(Tint(m, Rgb.Chrome), -0.34f, 1.39f, 3.4f, 0.042f, 0.042f, 0.042f, 0.012f, 0.95f);
        }

        // Clutch, brake and throttle on rubber pads with grooves, leaning away from the driver.
        static void Pedals(MeshData m)
        {
            var xs = new[] { -0.68f, -0.5f, -0.32f };
            for (var i = 0; i < xs.Length; i++)
            {
                var wide = i < 2 ? 0.045f : 0.028f;
                var tall = i < 2 ? 0.065f : 0.055f;
                var f = Tilted(new Pt(xs[i], 1.16f, 3.57f), 40f);
                SolidShapes.Box(Tint(m, Rgb.Rubber), f, -wide, wide, -tall, tall, -0.02f, 0f, 0.9f, true, true);
                Tint(m, Rgb.Steel);
                foreach (var v in new[] { -0.03f, 0f, 0.03f })
                {
                    Decals.Quad(m, f, -wide * 0.8f, wide * 0.8f, v - 0.005f, v + 0.005f, 0.003f, 0.9f);
                }

                SolidShapes.Beam(m, f.At(0f, tall, -0.01f), new Pt(xs[i], 1.21f, 3.66f), 0.012f, 0.8f);
            }
        }

        // One quilted brown bench for both riders: a cushion and a back with diamond stitching and a few worn, cracked patches.
        static void Bench(MeshData m)
        {
            SolidShapes.ChamferBox(Tint(m, k_Leather), 0f, 1.05f, 2.5f, 2.04f, 0.15f, 0.64f, 0.06f, 0.92f);
            SolidShapes.ChamferBox(m, 0f, 1.15f, 2.24f, 2.04f, 0.72f, 0.16f, 0.06f, 0.92f);
            Patches(m, PartShapes.AlongY, -0.9f, -0.2f, 2.3f, 2.7f, 3, 0.1f, 1.2015f, k_LeatherLight, new Rgb(0.70f, 0.50f, 0.34f), 455u);
            Patches(m, Frames.FrontAt(2.32f), -0.9f, -0.2f, 1.3f, 1.7f, 2, 0.1f, 0.0015f, k_LeatherLight, new Rgb(0.70f, 0.50f, 0.34f), 456u);
            Tint(m, k_Stitch);
            Stitches(m, PartShapes.AlongY, -0.95f, 0.95f, 2.26f, 2.74f, 0.2f, 1.2025f, 0.008f, 0.8f);
            Stitches(m, Frames.FrontAt(2.32f), -0.9f, 0.9f, 1.22f, 1.76f, 0.2f, 0.0025f, 0.008f, 0.8f);
        }

        // A door's inside: a worn painted panel with pressed ribs, a chrome beltline, a padded armrest, a window crank and a handle.
        static void Door(MeshData m, int side)
        {
            WallFrame inside = DoorInside(side, 1.1f);
            float UA(float z) => -side * z;
            float Lo(float za, float zb) => Math.Min(UA(za), UA(zb));
            float Hi(float za, float zb) => Math.Max(UA(za), UA(zb));
            SolidShapes.Box(Tint(m, k_Panel), inside, Lo(2.2f, 3.95f), Hi(2.2f, 3.95f), 1.09f, 1.5f, 0f, 0.04f, 0.9f, false, false);
            Patches(m, new WallFrame(inside.At(0f, 0f, 0.04f), inside.Right, inside.Up, inside.Out), Lo(2.3f, 3.85f), Hi(2.3f, 3.85f), 1.15f, 1.45f, 5, 0.06f, 0.0015f,
                k_Bare, k_Rust, (uint)(460 + side));

            var p = new WallFrame(inside.At(0f, 0f, 0.04f), inside.Right, inside.Up, inside.Out);
            SolidShapes.Box(Tint(m, Rgb.Chrome), inside, Lo(2.2f, 3.95f), Hi(2.2f, 3.95f), 1.495f, 1.512f, 0f, 0.046f, 0.95f, false, false);
            SolidShapes.ChamferBox(Tint(m, k_Leather), side * 1.05f, 1.5f, 2.7f, 0.1f, 0.075f, 0.7f, 0.025f, 0.92f);
            Tint(m, k_PanelDark);
            foreach (var v in new[] { 1.2f, 1.28f, 1.36f })
            {
                SolidShapes.Box(m, p, Lo(2.35f, 3.8f), Hi(2.35f, 3.8f), v, v + 0.012f, 0f, 0.003f, 0.75f, false, false);
            }

            // Window crank: a round base, a stem, an arm and a black knob.
            var cu = UA(3.1f);
            SolidShapes.Disc(Tint(m, Rgb.Chrome), p, cu, 1.33f, 0.03f, 0.012f, 10, 0.95f);
            SolidShapes.Beam(m, p.At(cu, 1.33f, 0.012f), p.At(cu, 1.33f, 0.06f), 0.014f, 0.95f);
            SolidShapes.Beam(m, p.At(cu, 1.33f, 0.06f), p.At(cu, 1.275f, 0.06f), 0.014f, 0.95f);
            SolidShapes.Box(Tint(m, Rgb.Black), p, cu - 0.012f, cu + 0.012f, 1.255f, 1.285f, 0.045f, 0.075f, 0.9f, true, true);

            // Door handle: a plate and a bar standing off it.
            var hu = UA(2.5f);
            SolidShapes.Box(Tint(m, Rgb.Chrome), p, hu - 0.04f, hu + 0.04f, 1.282f, 1.318f, 0f, 0.01f, 0.95f, false, false);
            SolidShapes.Beam(m, p.At(hu, 1.3f, 0.01f), p.At(hu, 1.3f, 0.05f), 0.012f, 0.95f);
            SolidShapes.Beam(m, p.At(hu - 0.04f, 1.3f, 0.05f), p.At(hu + 0.04f, 1.3f, 0.05f), 0.012f, 0.95f);
        }

        // The mirror with its stem, the sun visor flipped up against the roof, and the dome light.
        static void Roof(MeshData m)
        {
            SolidShapes.Beam(Tint(m, Rgb.Black), new Pt(0f, 2.34f, 3.955f), new Pt(0f, 2.285f, 3.95f), 0.02f, 0.8f);
            SolidShapes.ChamferBox(m, 0f, 2.2f, 3.95f, 0.32f, 0.09f, 0.035f, 0.008f, 0.85f);
            SolidShapes.Pane(Tint(m, new Rgb(0.72f, 0.80f, 0.82f)), Frames.BackAt(3.9325f), 0f, 2.245f, 0.28f, 0.065f, 0.002f, 1f);
            SolidShapes.ChamferBox(Tint(m, new Rgb(0.34f, 0.31f, 0.27f)), -0.55f, 2.285f, 3.82f, 0.78f, 0.045f, 0.26f, 0.012f, 0.9f);
            var dome = new WallFrame(new Pt(0f, 2.34f, 2.75f), new Pt(1f, 0f, 0f), new Pt(0f, 0f, 1f), new Pt(0f, -1f, 0f));
            SolidShapes.Disc(Tint(m, Rgb.Chrome), dome, 0f, 0f, 0.055f, 0.012f, 10, 0.95f);
            SolidShapes.Disc(Tint(m, Rgb.Cream), dome, 0f, 0f, 0.04f, 0.016f, 10, 1f);
        }

        // Tangled wires under the dash and a pouch on a cord from the knob.
        static void UnderDash(MeshData m)
        {
            var colours = new[] { new Rgb(0.72f, 0.10f, 0.08f), new Rgb(0.88f, 0.72f, 0.12f), new Rgb(0.15f, 0.52f, 0.22f), new Rgb(0.16f, 0.32f, 0.68f) };
            for (var k = 0; k < colours.Length; k++)
            {
                var x = -0.33f + 0.035f * k;
                var d = k % 2 == 0 ? 0.03f : -0.03f;
                var path = new[] { new Pt(x, 1.2f, 3.72f), new Pt(x + d, 1.16f, 3.68f), new Pt(x - d * 0.5f, 1.13f, 3.64f), new Pt(x + d, 1.12f, 3.58f) };
                Tint(m, colours[k]);
                for (var i = 0; i + 1 < path.Length; i++)
                {
                    SolidShapes.Beam(m, path[i], path[i + 1], 0.007f, 0.9f);
                }
            }

            SolidShapes.Beam(Tint(m, k_Ink), new Pt(-0.04f, 1.25f, 3.61f), new Pt(-0.03f, 1.27f, 3.56f), 0.005f, 0.8f);
            SolidShapes.ChamferBox(Tint(m, k_Pouch), -0.03f, 1.12f, 3.56f, 0.1f, 0.15f, 0.05f, 0.011f, 0.9f);
            SolidShapes.Box(Tint(m, k_Ink), WallFrame.World, -0.075f, 0.015f, 1.255f, 1.275f, 3.532f, 3.588f, 0.8f, true, true);
        }
    }
}
