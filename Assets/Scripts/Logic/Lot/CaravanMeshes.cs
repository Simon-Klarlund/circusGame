using System;
using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.World;

namespace CircusGame.Lot
{
    /// <summary>One material group of the caravan: each part is one mesh with one colour (and the vertex shade painted into it).</summary>
    public enum CaravanPart
    {
        Body, Trim, Roof, Rust, Wood, Metal, Tyre, Curtain, Jacks,
        /// <summary>Unlit at night: windows.</summary>
        Glass,
        /// <summary>Unlit at night: the lamp over the door.</summary>
        Lamp,
        PaintWhite, PaintRed, PaintBlue, PaintYellow, PaintPink, PaintBlack, PaintGrey,
        /// <summary>The inside skin of the walls and ceiling (the walkable back room, #501).</summary>
        Inner,
    }

    /// <summary>
    /// The caravan behind the truck (#453, LOT-7), engine-free: a barrel-roofed wagon with panel seams, rails, framed windows with uneven
    /// curtains, a door with steps and a lamp, twin axles, an A-frame drawbar, stabiliser jacks, the circus name in brush lettering and
    /// an ugly painted clown, chipped and streaked with rust. Local axes: +Z towards the hitch, +X the door side (the back room when
    /// parked), the clown on the -X side, y = 0 the ground. Everything is flat-coloured polygons with a hand-painted vertex shade.
    /// </summary>
    public static class CaravanMeshes
    {
        public const float HalfWidth = 1.2f;
        public const float HalfLength = 2.6f;
        public const float FloorY = 0.5f;
        public const float EaveY = 2.65f;
        public const float RoofRise = 0.5f;
        public const float RoofHalf = 1.3f;
        public const float WheelRadius = 0.42f;
        public const float WheelX = 1.32f;
        public const float DoorZ = -1.6f;
        public const float DoorWidth = 0.84f;

        // The rear is a walk-in doorway (#501): 1 m wide, steps up to the floor. Walls are real slabs so the inside is a closed room.
        public const float WallThick = 0.1f;
        public const float SkinThick = 0.03f;
        public const float FloorTop = FloorY + 0.08f;
        public const float RearDoorHalf = 0.5f;
        public const float RearDoorTop = 2.15f;
        public const float RearStepDepth = 0.5f;

        /// <summary>Height of the barrel roof's top surface above the ground at sideways position <paramref name="x"/>.</summary>
        public static float RoofY(float x)
        {
            var t = Math.Max(-1f, Math.Min(1f, x / RoofHalf));
            return EaveY + RoofRise * (1f - t * t);
        }

        public static readonly float[] AxleZ = { -0.5f, 0.5f };

        // Wall frames (outside views). u runs left to right as seen from outside: along +Z on the left wall, -Z on the right wall.
        static readonly WallFrame s_Right = WallFrame.RightWall(2f * HalfWidth);
        static readonly WallFrame s_Left = WallFrame.LeftWall(2f * HalfWidth);
        static readonly WallFrame s_Front = WallFrame.FrontWall(2f * HalfLength);
        static readonly WallFrame s_Back = WallFrame.BackWall(2f * HalfLength);

        /// <summary>Builds every part. Deterministic; about 4k triangles in all.</summary>
        public static Dictionary<CaravanPart, MeshData> Build()
        {
            var parts = new Dictionary<CaravanPart, MeshData>();
            foreach (CaravanPart p in Enum.GetValues(typeof(CaravanPart)))
            {
                parts[p] = new MeshData();
            }

            var rng = new Random(453);
            Shell(parts);
            Rails(parts);
            Windows(parts);
            Door(parts);
            Roof(parts);
            Undercarriage(parts);
            Rear(parts, rng);
            Lettering(parts);
            Clown(parts, rng);
            Weathering(parts, rng);
            foreach (var m in parts.Values)
            {
                m.RecalculateNormals();
            }

            return parts;
        }

        // ---- flat decal helpers (a polygon lying on a wall, w metres out of it) ----

        static void Flat(MeshData m, WallFrame f, float w, float shade, params (float u, float v)[] pts)
        {
            var p = new Pt[pts.Length];
            for (var i = 0; i < pts.Length; i++)
            {
                p[i] = f.At(pts[i].u, pts[i].v, w);
            }

            SolidShapes.Face(m, f.At(pts[0].u, pts[0].v, w + 1f), false, shade, p);
        }

        static void Stroke(MeshData m, WallFrame f, float u0, float v0, float u1, float v1, float thick, float w, float shade)
        {
            float du = u1 - u0, dv = v1 - v0;
            var len = (float)Math.Sqrt(du * du + dv * dv);
            if (len < 1e-5f)
            {
                return;
            }

            float eu = du / len * thick * 0.5f, ev = dv / len * thick * 0.5f;
            float nu = -ev, nv = eu;
            Flat(m, f, w, shade, (u0 - eu + nu, v0 - ev + nv), (u1 + eu + nu, v1 + ev + nv), (u1 + eu - nu, v1 + ev - nv), (u0 - eu - nu, v0 - ev - nv));
        }

        // A slightly lopsided ellipse, 12 corners: the painter's hand never makes a circle.
        static void Blob(MeshData m, WallFrame f, float u, float v, float ru, float rv, float rotDeg, float w, float shade, Random rng, float wobble = 0.08f)
        {
            const int n = 12;
            var rot = rotDeg * (float)Math.PI / 180f;
            float cr = (float)Math.Cos(rot), sr = (float)Math.Sin(rot);
            var pts = new (float u, float v)[n];
            for (var i = 0; i < n; i++)
            {
                var a = i * 2f * (float)Math.PI / n;
                var k = 1f + ((float)rng.NextDouble() * 2f - 1f) * wobble;
                float x = (float)Math.Cos(a) * ru * k, y = (float)Math.Sin(a) * rv * k;
                pts[i] = (u + x * cr - y * sr, v + x * sr + y * cr);
            }

            Flat(m, f, w, shade, pts);
        }

        static void Rect(MeshData m, WallFrame f, float u, float v, float hu, float hv, float rotDeg, float w, float shade)
        {
            var rot = rotDeg * (float)Math.PI / 180f;
            float cr = (float)Math.Cos(rot), sr = (float)Math.Sin(rot);
            (float u, float v) P(float x, float y) => (u + x * cr - y * sr, v + x * sr + y * cr);
            Flat(m, f, w, shade, P(-hu, -hv), P(hu, -hv), P(hu, hv), P(-hu, hv));
        }

        static void Letters(MeshData fill, MeshData outline, WallFrame f, string text, float u, float v, float height, float w, float fillShade, float outlineShade)
        {
            var strokes = CaravanLettering.Layout(text, height);
            var thick = CaravanLettering.Thickness(height);
            // A mirrored frame runs u right to left for the viewer: reverse the text inside its own span so it reads left to right and stays put.
            var flip = f.IsMirrored;
            var span = CaravanLettering.Width(text, height);
            float X(float x) => u + (flip ? span - x : x);
            foreach (var s in strokes)
            {
                Stroke(outline, f, X(s.X0), v + s.Y0, X(s.X1), v + s.Y1, thick + 0.06f, w, outlineShade);
            }

            foreach (var s in strokes)
            {
                Stroke(fill, f, X(s.X0), v + s.Y0, X(s.X1), v + s.Y1, thick, w + 0.005f, fillShade);
            }
        }

        // ---- the wagon ----

        static void Shell(Dictionary<CaravanPart, MeshData> parts)
        {
            var body = parts[CaravanPart.Body];
            var inner = parts[CaravanPart.Inner];
            var wallH = EaveY - FloorY;
            const float t = WallThick, k = SkinThick;
            SolidShapes.Block(parts[CaravanPart.Wood], 0f, FloorY, 0f, 2f * HalfWidth - 0.02f, FloorTop - FloorY, 2f * HalfLength - 0.02f, 0.7f);
            foreach (var sx in new[] { -1f, 1f })
            {
                SolidShapes.Block(body, sx * (HalfWidth - t * 0.5f), FloorY, 0f, t, wallH, 2f * HalfLength, 0.88f, false);
                SolidShapes.Block(inner, sx * (HalfWidth - t - k * 0.5f), FloorTop, 0f, k, EaveY - t - k - FloorTop, 2f * (HalfLength - t), 0.9f, false);
            }

            SolidShapes.Block(body, 0f, FloorY, HalfLength - t * 0.5f, 2f * HalfWidth, wallH, t, 0.84f, false);
            SolidShapes.Block(inner, 0f, FloorTop, HalfLength - t - k * 0.5f, 2f * (HalfWidth - t), EaveY - t - k - FloorTop, k, 0.85f, false);

            // Rear wall: two pillars and a header around the doorway.
            var pillar = HalfWidth - RearDoorHalf;
            foreach (var sx in new[] { -1f, 1f })
            {
                var cx = sx * (RearDoorHalf + pillar * 0.5f);
                SolidShapes.Block(body, cx, FloorY, -HalfLength + t * 0.5f, pillar, wallH, t, 0.74f, false);
                SolidShapes.Block(inner, sx * (RearDoorHalf + (pillar - t) * 0.5f), FloorTop, -HalfLength + t + k * 0.5f, pillar - t, EaveY - t - k - FloorTop, k, 0.8f, false);
            }

            SolidShapes.Block(body, 0f, RearDoorTop, -HalfLength + t * 0.5f, 2f * RearDoorHalf, EaveY - RearDoorTop, t, 0.74f, false);
            SolidShapes.Block(inner, 0f, RearDoorTop, -HalfLength + t + k * 0.5f, 2f * RearDoorHalf, EaveY - t - k - RearDoorTop, k, 0.8f, false);

            // Ceiling, inset a hair so it does not fight the wall tops.
            SolidShapes.Block(body, 0f, EaveY - t, 0f, 2f * HalfWidth - 0.02f, t - 0.005f, 2f * HalfLength - 0.02f, 0.8f);
            SolidShapes.Block(inner, 0f, EaveY - t - k, 0f, 2f * (HalfWidth - t), k, 2f * (HalfLength - t), 0.95f);

            // Repainted panels: every board has its own faded shade, and the lower row is dirtier.
            foreach (var f in new[] { s_Left, s_Right })
            {
                for (var i = 0; i < 5; i++)
                {
                    float u0 = -HalfLength + i * 1.04f, u1 = u0 + 1.04f;
                    var tone = 0.78f + 0.17f * Hash(i * 3 + (f.Out.X > 0f ? 11 : 5));
                    Flat(body, f, 0.004f, tone * 0.82f, (u0, FloorY), (u1, FloorY), (u1, 1.35f), (u0, 1.35f));
                    Flat(body, f, 0.004f, 0.74f + 0.2f * Hash(i * 5 + 2 + (f.Out.X > 0f ? 17 : 3)), (u0, 1.35f), (u1, 1.35f), (u1, EaveY), (u0, EaveY));
                }
            }

            // Barrel-roof gables under the roof at both ends.
            foreach (var z in new[] { HalfLength, -HalfLength })
            {
                var pts = new Pt[9];
                for (var i = 0; i < 9; i++)
                {
                    var x = HalfWidth - i * (2f * HalfWidth / 8f);
                    pts[i] = new Pt(x, Math.Max(EaveY, RoofY(x) - 0.09f), z);
                }

                SolidShapes.Face(body, new Pt(0f, EaveY + 0.02f, 0f), true, z > 0f ? 0.84f : 0.74f, pts);
            }
        }

        static void Rails(Dictionary<CaravanPart, MeshData> parts)
        {
            var trim = parts[CaravanPart.Trim];
            // Corner posts.
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    SolidShapes.Block(trim, sx * (HalfWidth - 0.02f), FloorY, sz * (HalfLength - 0.02f), 0.08f, EaveY - FloorY, 0.08f, 0.9f, false);
                }
            }

            // Skirt rail and eave rail all round; the belt rail only on the door side (the clown wall stays a clean canvas).
            foreach (var f in new[] { s_Left, s_Right, s_Front, s_Back })
            {
                var half = f.Right.Z != 0f ? HalfLength : HalfWidth;
                if (f.Out.Z < 0f)
                {
                    SolidShapes.Box(trim, f, -half, -RearDoorHalf, FloorY, FloorY + 0.1f, 0f, 0.025f, 0.85f, false);
                    SolidShapes.Box(trim, f, RearDoorHalf, half, FloorY, FloorY + 0.1f, 0f, 0.025f, 0.85f, false);
                }
                else
                {
                    SolidShapes.Box(trim, f, -half, half, FloorY, FloorY + 0.1f, 0f, 0.025f, 0.85f, false);
                }

                SolidShapes.Box(trim, f, -half, half, EaveY - 0.12f, EaveY, 0f, 0.03f, 0.95f, false);
            }

            foreach (var range in new[] { (-HalfLength, 1.05f), (2.15f, HalfLength) })
            {
                SolidShapes.Box(trim, s_Right, range.Item1, range.Item2, 1.3f, 1.38f, 0f, 0.025f, 0.9f, false);
            }

            // Plank seams on the door side, between the windows and the door.
            foreach (var u in new[] { -1.35f, 0.55f, 2.35f })
            {
                SolidShapes.Box(trim, s_Right, u - 0.025f, u + 0.025f, FloorY + 0.1f, EaveY - 0.12f, 0f, 0.02f, 0.8f, false);
            }
        }

        static void Windows(Dictionary<CaravanPart, MeshData> parts)
        {
            Window(parts, s_Right, -0.3f, 1.85f, 1.0f, 0.7f, 0.18f, 0.26f, 0.12f);
            Window(parts, s_Right, -1.9f, 1.85f, 0.7f, 0.7f, 0.12f, 0.3f, 0.2f);
            Window(parts, s_Left, -1.95f, 1.95f, 0.55f, 0.45f, 0.08f, 0.1f, 0.2f);
            Window(parts, s_Front, 0f, 1.85f, 0.8f, 0.55f, 0.15f, 0.2f, 0.3f);
        }

        // Curtains hang unevenly (two lengths, one pulled to the side); the sill is a thick board.
        static void Window(Dictionary<CaravanPart, MeshData> parts, WallFrame f, float u, float v, float w, float h, float leftWidth, float leftLength, float rightLength)
        {
            var trim = parts[CaravanPart.Trim];
            SolidShapes.RingFrame(trim, f, u, v, w + 0.14f, h + 0.14f, w, h, 0.045f, 0.9f);
            SolidShapes.Pane(parts[CaravanPart.Glass], f, u, v, w, h, 0.012f, 0.95f);
            SolidShapes.Box(trim, f, u - 0.02f, u + 0.02f, v - h * 0.5f, v + h * 0.5f, 0.012f, 0.035f, 0.9f, false);
            SolidShapes.Box(trim, f, u - w * 0.5f - 0.1f, u + w * 0.5f + 0.1f, v - h * 0.5f - 0.13f, v - h * 0.5f - 0.07f, 0f, 0.09f, 0.85f, false);
            var curtain = parts[CaravanPart.Curtain];
            SolidShapes.Box(curtain, f, u - w * 0.5f, u - w * 0.5f + leftWidth, v + h * 0.5f - leftLength, v + h * 0.5f, 0.02f, 0.05f, 0.85f, false);
            SolidShapes.Box(curtain, f, u + w * 0.5f - 0.12f, u + w * 0.5f, v + h * 0.5f - rightLength, v + h * 0.5f, 0.02f, 0.05f, 0.7f, false);
            SolidShapes.Box(trim, f, u - w * 0.5f, u + w * 0.5f, v + h * 0.5f - 0.03f, v + h * 0.5f, 0.02f, 0.06f, 0.8f, false);
        }

        static void Door(Dictionary<CaravanPart, MeshData> parts)
        {
            var f = s_Right;
            var trim = parts[CaravanPart.Trim];
            var wood = parts[CaravanPart.Wood];
            const float u = -DoorZ; // the right wall's u runs along -Z
            const float h = DoorWidth * 0.5f;
            SolidShapes.Box(trim, f, u - h - 0.08f, u - h, FloorY + 0.1f, 2.38f, 0f, 0.04f, 0.9f, false);
            SolidShapes.Box(trim, f, u + h, u + h + 0.08f, FloorY + 0.1f, 2.38f, 0f, 0.04f, 0.9f, false);
            SolidShapes.Box(trim, f, u - h - 0.08f, u + h + 0.08f, 2.3f, 2.38f, 0f, 0.04f, 1f, false);
            SolidShapes.Box(wood, f, u - h, u + h, FloorY + 0.1f, 2.3f, 0f, 0.03f, 0.8f, false);
            SolidShapes.Box(wood, f, u - h + 0.1f, u + h - 0.1f, 0.75f, 1.45f, 0.03f, 0.045f, 0.65f, false);
            SolidShapes.RingFrame(trim, f, u, 1.85f, 0.5f, 0.5f, 0.4f, 0.4f, 0.03f, 0.9f);
            SolidShapes.Pane(parts[CaravanPart.Glass], f, u, 1.85f, 0.4f, 0.4f, 0.034f, 0.95f);
            SolidShapes.Box(parts[CaravanPart.Metal], f, u - h + 0.06f, u - h + 0.2f, 1.28f, 1.34f, 0.03f, 0.09f, 0.9f, false);
        }

        static void Roof(Dictionary<CaravanPart, MeshData> parts)
        {
            ArcBand(parts[CaravanPart.Roof], -HalfLength - 0.15f, HalfLength + 0.15f, 0f, 0.1f, 8, 0.82f);
            foreach (var z in new[] { -2.1f, -1.05f, 0f, 1.05f, 2.1f })
            {
                ArcBand(parts[CaravanPart.Trim], z - 0.04f, z + 0.04f, 0.035f, 0.035f, 8, 0.85f);
            }

            var metal = parts[CaravanPart.Metal];
            // Stove chimney with a rain cap, and a roof vent.
            SolidShapes.Cylinder(metal, -0.5f, RoofY(-0.5f) - 0.05f, -1.0f, 0.07f, 0.6f, 8, 0.7f);
            SolidShapes.Cone(metal, -0.5f, RoofY(-0.5f) + 0.55f, -1.0f, 0.13f, 0.1f, 8, 0.8f);
            SolidShapes.Block(metal, 0.3f, RoofY(0.3f) - 0.03f, 1.0f, 0.5f, 0.1f, 0.5f, 0.75f);
            SolidShapes.Block(metal, 0.3f, RoofY(0.3f) + 0.06f, 1.0f, 0.4f, 0.05f, 0.4f, 0.9f);
        }

        // A band along Z that follows the barrel roof: convex prisms per segment, so every piece stays closed.
        static void ArcBand(MeshData m, float z0, float z1, float lift, float thick, int segs, float shade)
        {
            for (var i = 0; i < segs; i++)
            {
                float xa = -RoofHalf + i * (2f * RoofHalf / segs), xb = xa + 2f * RoofHalf / segs;
                float oa = RoofY(xa) + lift, ob = RoofY(xb) + lift;
                float ia = oa - thick, ib = ob - thick;
                var c = new Pt((xa + xb) * 0.5f, (oa + ob + ia + ib) * 0.25f, (z0 + z1) * 0.5f);
                var s = shade + 0.2f * (1f - Math.Abs((xa + xb) * 0.5f) / RoofHalf);
                SolidShapes.Face(m, c, true, s, new Pt(xa, oa, z0), new Pt(xb, ob, z0), new Pt(xb, ob, z1), new Pt(xa, oa, z1));
                SolidShapes.Face(m, c, true, s * 0.6f, new Pt(xa, ia, z0), new Pt(xb, ib, z0), new Pt(xb, ib, z1), new Pt(xa, ia, z1));
                SolidShapes.Face(m, c, true, s * 0.9f, new Pt(xa, oa, z1), new Pt(xb, ob, z1), new Pt(xb, ib, z1), new Pt(xa, ia, z1));
                SolidShapes.Face(m, c, true, s * 0.8f, new Pt(xa, oa, z0), new Pt(xb, ob, z0), new Pt(xb, ib, z0), new Pt(xa, ia, z0));
                if (i == 0)
                {
                    SolidShapes.Face(m, c, true, s * 0.8f, new Pt(xa, oa, z0), new Pt(xa, oa, z1), new Pt(xa, ia, z1), new Pt(xa, ia, z0));
                }

                if (i == segs - 1)
                {
                    SolidShapes.Face(m, c, true, s * 0.8f, new Pt(xb, ob, z0), new Pt(xb, ob, z1), new Pt(xb, ib, z1), new Pt(xb, ib, z0));
                }
            }
        }

        static void Undercarriage(Dictionary<CaravanPart, MeshData> parts)
        {
            var metal = parts[CaravanPart.Metal];
            SolidShapes.Block(metal, 0f, 0.3f, 0.1f, 1.5f, 0.2f, 5.0f, 0.6f);
            foreach (var az in AxleZ)
            {
                SolidShapes.Block(metal, 0f, 0.38f, az, 2.9f, 0.08f, 0.08f, 0.65f);
                foreach (var side in new[] { -1f, 1f })
                {
                    Wheel(parts, side * WheelX, az, side);
                }
            }

            // Mudguards over each pair of wheels, with sloping ends.
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * WheelX;
                SolidShapes.Block(metal, x, 0.86f, 0f, 0.38f, 0.06f, 2.3f, 0.75f, false);
                foreach (var sz in new[] { -1f, 1f })
                {
                    SolidShapes.Beam(metal, new Pt(x, 0.89f, sz * 1.15f), new Pt(x, 0.62f, sz * 1.42f), 0.06f, 0.65f);
                }
            }

            // A-frame drawbar, coupler, gas bottle and jockey wheel.
            foreach (var sx in new[] { -1f, 1f })
            {
                SolidShapes.Beam(metal, new Pt(sx * 0.55f, 0.4f, 2.5f), new Pt(0f, 0.42f, 3.9f), 0.07f, 0.65f);
            }

            SolidShapes.Block(metal, 0f, 0.36f, 3.5f, 1.0f, 0.05f, 0.05f, 0.6f);
            SolidShapes.Block(metal, 0f, 0.35f, 3.95f, 0.2f, 0.14f, 0.26f, 0.7f);
            SolidShapes.Cylinder(parts[CaravanPart.PaintRed], 0f, 0.46f, 3.2f, 0.1f, 0.45f, 8, 0.85f);
            SolidShapes.Beam(metal, new Pt(0f, 0.5f, 3.0f), new Pt(0f, 0.16f, 3.0f), 0.06f, 0.7f);
            Disc(parts[CaravanPart.Tyre], 0f, 0.1f, 3.0f, 0.1f, 0.05f, 8);

            // Stabiliser jacks (shown only while parked).
            var jacks = parts[CaravanPart.Jacks];
            foreach (var sx in new[] { -0.95f, 0.95f })
            {
                foreach (var sz in new[] { -2.1f, 2.1f })
                {
                    SolidShapes.Beam(jacks, new Pt(sx, 0.52f, sz), new Pt(sx, 0.06f, sz), 0.07f, 0.7f);
                    SolidShapes.Block(jacks, sx, 0f, sz, 0.24f, 0.05f, 0.24f, 0.6f);
                }
            }
        }

        // A wheel disc with its axis along X, centred at (x, WheelRadius, z).
        static void Disc(MeshData dst, float x, float y, float z, float radius, float width, int segments)
        {
            var tmp = new MeshData();
            SolidShapes.Cylinder(tmp, 0f, 0f, 0f, radius, width, segments, 0.72f);
            tmp.RotateZ(90f);
            tmp.Translate(x + width * 0.5f, y, z);
            dst.Append(tmp);
        }

        static void Wheel(Dictionary<CaravanPart, MeshData> parts, float x, float z, float side)
        {
            Disc(parts[CaravanPart.Tyre], x, WheelRadius, z, WheelRadius, 0.22f, 14);
            // Rim and hub cap on the outer face.
            var rim = new MeshData();
            SolidShapes.Cylinder(rim, 0f, 0f, 0f, 0.27f, 0.03f, 10, 0.8f);
            SolidShapes.Cylinder(rim, 0f, 0.03f, 0f, 0.1f, 0.04f, 8, 0.95f);
            rim.RotateZ(90f);
            var outer = x + side * 0.11f;
            // After the quarter turn the rim spans x -0.07..0, so shift it to start at the tyre's outer face.
            rim.Translate(side > 0f ? outer + 0.07f : outer, WheelRadius, z);

            parts[CaravanPart.Metal].Append(rim);
        }

        static void Rear(Dictionary<CaravanPart, MeshData> parts, Random rng)
        {
            var f = s_Back;
            var trim = parts[CaravanPart.Trim];
            var wood = parts[CaravanPart.Wood];
            const float h = RearDoorHalf;
            // The doorway (#501): trim all round, a curtain tied back on one side, a threshold board and two steps up to the floor.
            SolidShapes.Box(trim, f, -h - 0.08f, -h, FloorTop, RearDoorTop + 0.08f, 0f, 0.04f, 0.9f, false);
            SolidShapes.Box(trim, f, h, h + 0.08f, FloorTop, RearDoorTop + 0.08f, 0f, 0.04f, 0.9f, false);
            SolidShapes.Box(trim, f, -h - 0.08f, h + 0.08f, RearDoorTop, RearDoorTop + 0.08f, 0f, 0.04f, 1f, false);
            SolidShapes.Box(parts[CaravanPart.Curtain], f, h - 0.16f, h, FloorTop + 0.1f, RearDoorTop, 0.01f, 0.05f, 0.8f, false);
            SolidShapes.Box(wood, f, -h, h, 0f, 0.2f, 0f, RearStepDepth, 0.75f, false);
            SolidShapes.Box(wood, f, -h + 0.03f, h - 0.02f, 0f, 0.4f, 0f, RearStepDepth * 0.55f, 0.82f, false);

            // The lamp over the door: a bracket and a small glass lantern; its glow at night is the factory entrance.
            SolidShapes.Block(parts[CaravanPart.Metal], 0f, 2.4f, -HalfLength - 0.06f, 0.05f, 0.05f, 0.12f, 0.7f);
            SolidShapes.Cylinder(parts[CaravanPart.Lamp], 0f, 2.27f, -HalfLength - 0.14f, 0.09f, 0.16f, 8, 0.95f);
            SolidShapes.Cone(parts[CaravanPart.Metal], 0f, 2.43f, -HalfLength - 0.14f, 0.11f, 0.07f, 8, 0.7f);

            SolidShapes.Box(parts[CaravanPart.PaintRed], f, 0.78f, 1.0f, 0.7f, 1.4f, 0f, 0.04f, 0.9f, false);
            SolidShapes.Box(parts[CaravanPart.PaintRed], f, -1.0f, -0.78f, 0.7f, 1.4f, 0f, 0.04f, 0.8f, false);

            // The star roundel, a bit off-centre, now on the front wall below the window (the rear has the doorway).
            const float rv = 0.95f, s = 0.7f;
            var ff = s_Front;
            Blob(parts[CaravanPart.PaintBlack], ff, 0.02f, rv, 0.58f * s, 0.56f * s, 0f, 0.012f, 0.9f, rng, 0.03f);
            Blob(parts[CaravanPart.PaintRed], ff, 0f, rv, 0.52f * s, 0.5f * s, 0f, 0.02f, 0.9f, rng, 0.03f);
            for (var i = 0; i < 5; i++)
            {
                float a0 = (90f + i * 72f - 36f) * (float)Math.PI / 180f, a1 = (90f + i * 72f) * (float)Math.PI / 180f, a2 = (90f + i * 72f + 36f) * (float)Math.PI / 180f;
                const float outer = 0.4f * s, inner = 0.17f * s;
                Flat(parts[CaravanPart.PaintYellow], ff, 0.028f, 0.95f, (0f, rv), (inner * (float)Math.Cos(a0), rv + inner * (float)Math.Sin(a0)),
                    (outer * (float)Math.Cos(a1), rv + outer * (float)Math.Sin(a1)), (inner * (float)Math.Cos(a2), rv + inner * (float)Math.Sin(a2)));
            }
        }

        // ---- the name and the clown, on the -X wall (the left frame's u runs along +Z, which is right to left for the viewer, so `Letters` reverses the text in its span) ----

        static void Lettering(Dictionary<CaravanPart, MeshData> parts)
        {
            const float height = 0.32f;
            const float baseW = 0.03f;
            Letters(parts[CaravanPart.PaintYellow], parts[CaravanPart.PaintBlue], s_Left, "Circul", 0.6f, 1.6f, height, baseW, 0.95f, 0.9f);
            var lazarWidth = CaravanLettering.Width("Lazar", height);
            Letters(parts[CaravanPart.PaintWhite], parts[CaravanPart.PaintBlue], s_Left, "Lazar", 0.6f + (CaravanLettering.Width("Circul", height) - lazarWidth) * 0.5f,
                1.08f, height, baseW, 0.95f, 0.9f);
            // A crooked brush underline.
            Stroke(parts[CaravanPart.PaintRed], s_Left, 0.62f, 0.9f, 2.4f, 0.96f, 0.05f, baseW, 0.9f);
        }

        // Long face, one eye bigger than the other, tiny pupils looking different ways, a grin stretched too wide, jagged teeth, blue
        // tear streaks, hair like wet string and a dented top hat. Each layer sits a few millimetres above the last.
        static void Clown(Dictionary<CaravanPart, MeshData> parts, Random rng)
        {
            var f = s_Left;
            const float cu = -0.55f, cv = 1.4f;
            var w = 0.03f;
            float Layer() => w += 0.004f;
            var grey = parts[CaravanPart.PaintGrey];
            var white = parts[CaravanPart.PaintWhite];
            var red = parts[CaravanPart.PaintRed];
            var blue = parts[CaravanPart.PaintBlue];
            var black = parts[CaravanPart.PaintBlack];
            var pink = parts[CaravanPart.PaintPink];
            var yellow = parts[CaravanPart.PaintYellow];

            // Hair.
            var lw = Layer();
            Blob(grey, f, cu - 0.55f, cv + 0.2f, 0.2f, 0.32f, 18f, lw, 0.8f, rng, 0.2f);
            Blob(grey, f, cu + 0.55f, cv + 0.16f, 0.2f, 0.3f, -22f, lw, 0.75f, rng, 0.2f);
            Blob(grey, f, cu - 0.6f, cv - 0.12f, 0.14f, 0.2f, 10f, lw, 0.7f, rng, 0.2f);
            Blob(grey, f, cu + 0.58f, cv - 0.16f, 0.13f, 0.22f, -8f, lw, 0.7f, rng, 0.2f);

            // Collar bow behind the face: yellow wings with pink dots.
            lw = Layer();
            const float bv = 0.78f;
            Flat(yellow, f, lw, 0.9f, (cu, bv), (cu - 0.6f, bv + 0.22f), (cu - 0.55f, bv - 0.2f));
            Flat(yellow, f, lw, 0.85f, (cu, bv), (cu + 0.5f, bv + 0.18f), (cu + 0.62f, bv - 0.16f));
            Blob(blue, f, cu, bv, 0.09f, 0.1f, 0f, Layer(), 0.85f, rng);
            lw = Layer();
            for (var i = 0; i < 6; i++)
            {
                var side = i % 2 == 0 ? -1f : 1f;
                Blob(pink, f, cu + side * (0.18f + 0.08f * (i / 2)), bv + (i % 3 - 1) * 0.07f, 0.04f, 0.04f, 0f, lw, 0.9f, rng);
            }

            // Face, chin paint and cheeks.
            Blob(white, f, cu, cv, 0.5f, 0.64f, 0f, Layer(), 0.95f, rng, 0.04f);
            lw = Layer();
            Blob(blue, f, cu, cv - 0.45f, 0.3f, 0.16f, 0f, lw, 0.85f, rng);
            Blob(pink, f, cu - 0.27f, cv - 0.1f, 0.16f, 0.14f, 0f, lw, 0.9f, rng);
            Blob(pink, f, cu + 0.29f, cv - 0.12f, 0.1f, 0.13f, 0f, lw, 0.9f, rng);

            // Eyes: black painted arches, white eyes of two sizes, tiny pupils, one brow raised and one pulled down.
            lw = Layer();
            Blob(white, f, cu - 0.2f, cv + 0.16f, 0.12f, 0.085f, 4f, lw, 1f, rng);
            Blob(white, f, cu + 0.2f, cv + 0.2f, 0.07f, 0.1f, 0f, lw, 1f, rng);
            lw = Layer();
            Blob(black, f, cu - 0.17f, cv + 0.17f, 0.022f, 0.022f, 0f, lw, 0.9f, rng);
            Blob(black, f, cu + 0.23f, cv + 0.15f, 0.018f, 0.018f, 0f, lw, 0.9f, rng);
            Stroke(black, f, cu - 0.34f, cv + 0.27f, cu - 0.24f, cv + 0.42f, 0.04f, lw, 0.9f);
            Stroke(black, f, cu - 0.24f, cv + 0.42f, cu - 0.09f, cv + 0.29f, 0.04f, lw, 0.9f);
            Stroke(black, f, cu + 0.08f, cv + 0.4f, cu + 0.32f, cv + 0.3f, 0.045f, lw, 0.9f);

            // Tear streaks and the nose.
            Stroke(blue, f, cu - 0.23f, cv + 0.1f, cu - 0.26f, cv - 0.16f, 0.03f, lw, 0.85f);
            Stroke(blue, f, cu + 0.2f, cv + 0.1f, cu + 0.22f, cv - 0.04f, 0.025f, lw, 0.85f);
            Blob(red, f, cu + 0.01f, cv - 0.1f, 0.1f, 0.095f, 0f, lw, 0.9f, rng);

            // Grin: a red strip from cheek to cheek, white jagged teeth hanging from the upper lip, black corner lines.
            lw = Layer();
            const int segs = 6;
            var up = new (float u, float v)[segs + 1];
            var lo = new (float u, float v)[segs + 1];
            for (var i = 0; i <= segs; i++)
            {
                var t = i / (float)segs;
                var x = cu - 0.42f + 0.86f * t;
                var sag = (2f * t - 1f) * (2f * t - 1f);
                up[i] = (x, cv - 0.32f + 0.12f * sag);
                lo[i] = (x, up[i].v - 0.05f - 0.13f * (float)Math.Sin(Math.PI * t));
            }

            for (var i = 0; i < segs; i++)
            {
                Flat(red, f, lw, 0.9f, up[i], up[i + 1], lo[i + 1], lo[i]);
            }

            lw = Layer();
            for (var i = 1; i < segs; i++)
            {
                var a = up[i];
                var b = up[i + 1 > segs ? segs : i + 1];
                var depth = 0.06f + 0.05f * Hash(i + 40);
                Flat(white, f, lw, 1f, (a.u, a.v), (b.u, b.v), ((a.u + b.u) * 0.5f, a.v - depth));
            }

            Stroke(black, f, up[0].u, up[0].v, up[0].u - 0.08f, up[0].v + 0.06f, 0.025f, lw, 0.9f);
            Stroke(black, f, up[segs].u, up[segs].v, up[segs].u + 0.09f, up[segs].v + 0.1f, 0.025f, lw, 0.9f);

            // Dented top hat, tipped over one ear.
            lw = Layer();
            Rect(black, f, cu + 0.22f, cv + 0.7f, 0.2f, 0.17f, -14f, lw, 0.75f);
            Rect(black, f, cu + 0.2f, cv + 0.58f, 0.34f, 0.04f, -14f, lw, 0.85f);
            Rect(red, f, cu + 0.215f, cv + 0.62f, 0.2f, 0.035f, -14f, Layer(), 0.9f);
        }

        // Chips, rust runs and soot over everything painted, and grime along the bottom of the wagon.
        static void Weathering(Dictionary<CaravanPart, MeshData> parts, Random rng)
        {
            var rust = parts[CaravanPart.Rust];
            // Paint chips on the clown wall, thicker round the edges and the lettering.
            for (var i = 0; i < 46; i++)
            {
                var u = -1.4f + (float)rng.NextDouble() * 3.9f;
                var v = 0.55f + (float)rng.NextDouble() * 1.8f;
                // Just above the top paint layer of whatever it chips (the clown stands higher than the lettering).
                Blob(rust, s_Left, u, v, 0.02f + (float)rng.NextDouble() * 0.07f, 0.015f + (float)rng.NextDouble() * 0.05f, (float)rng.NextDouble() * 180f,
                    (u < 0.3f ? 0.084f : 0.046f) + i * 0.0003f, 0.55f + 0.25f * (float)rng.NextDouble(), rng, 0.3f);
            }

            // Rust patches and runs on the door side, rear and roof rail.
            foreach (var f in new[] { s_Right, s_Back })
            {
                var half = f.Right.Z != 0f ? HalfLength : HalfWidth;
                for (var i = 0; i < 14; i++)
                {
                    var u = (float)(rng.NextDouble() * 2.0 - 1.0) * (half - 0.15f);
                    if (f.Out.Z < 0f && Math.Abs(u) < RearDoorHalf + 0.15f)
                    {
                        continue;
                    }

                    var v = FloorY + 0.1f + (float)rng.NextDouble() * 0.5f;
                    Blob(rust, f, u, v, 0.05f + (float)rng.NextDouble() * 0.12f, 0.03f + (float)rng.NextDouble() * 0.06f, 0f, 0.035f, 0.6f, rng, 0.3f);
                    Stroke(rust, f, u, v, u + 0.01f, v + 0.25f + (float)rng.NextDouble() * 0.5f, 0.025f, 0.034f, 0.5f);
                }
            }
        }

        static float Hash(int seed)
        {
            var h = Math.Abs(Math.Sin(seed * 12.9898) * 43758.5453);
            return (float)(h - Math.Floor(h));
        }
    }
}
