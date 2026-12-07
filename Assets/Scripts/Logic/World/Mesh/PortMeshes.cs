using System;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>A prop as two meshes in prop-local coordinates (origin on the ground, or on the water for boats): the main body and the accent parts, each drawn with its own tint.</summary>
    public sealed class PortPropParts
    {
        public readonly MeshData Main = new MeshData();
        public readonly MeshData Accent = new MeshData();

        public int TriangleCount => Main.TriangleCount + Accent.TriangleCount;
    }

    /// <summary>
    /// The waterfront and street props of the 2 km world (#442) as flat-shaded meshes: the port crane that straddles the quay, a moored
    /// boat, a pontoon, a street lamp and the far suspension bridge. Same building blocks and vertex shade as the houses.
    /// </summary>
    public static class PortMeshes
    {
        /// <summary>Soft upper limit for one prop, the bridge being the biggest.</summary>
        public const int PropTriangles = 1500;

        /// <summary>Half the span between the bridge's towers, and the towers' top.</summary>
        public const float BridgeHalfSpan = 58f;
        public const float BridgeTowerTop = 45f;
        public const float BridgeDeckTop = 20.8f;

        public static PortPropParts Build(PortPropKind kind, int variant = 0)
        {
            switch (kind)
            {
                case PortPropKind.Crane: return Crane();
                case PortPropKind.Boat: return Boat();
                case PortPropKind.Pontoon: return Pontoon();
                case PortPropKind.Lamp: return Lamp();
                case PortPropKind.Roundabout: return Roundabout();
                case PortPropKind.FlowerBed: return FlowerBed();
                case PortPropKind.FlowerPot: return FlowerPot();
                case PortPropKind.Bench: return Bench();
                case PortPropKind.SuspensionBridge: return Bridge();
                default: return TownLifeMeshes.Build(kind, variant);
            }
        }

        /// <summary>Leg centres of the crane, local x and z; the level gives each a box collider.</summary>
        public static readonly float[][] CraneLegs = { new[] { -4f, -5f }, new[] { -4f, 5f }, new[] { 4f, -5f }, new[] { 4f, 5f } };

        public const float CraneLegSize = 1.2f;
        public const float CraneLegHeight = 14f;

        // A portal crane on rails along the quay: four legs, a frame, a tower, a cab, a boom over the water and a counterweight.
        static PortPropParts Crane()
        {
            var p = new PortPropParts();
            foreach (var leg in CraneLegs)
            {
                SolidShapes.Block(p.Main, leg[0], 0f, leg[1], CraneLegSize, CraneLegHeight, CraneLegSize, 0.85f);
            }

            foreach (var x in new[] { -4f, 4f })
            {
                SolidShapes.Block(p.Main, x, CraneLegHeight, 0f, 1.2f, 1.2f, 11.2f, 0.9f);
            }

            foreach (var z in new[] { -5f, 5f })
            {
                SolidShapes.Block(p.Main, 0f, CraneLegHeight, z, 9.2f, 1.2f, 1.2f, 0.9f);
            }

            SolidShapes.Block(p.Main, 0f, CraneLegHeight + 1.2f, 0f, 3.2f, 8.8f, 3.2f, 0.8f);
            SolidShapes.Block(p.Accent, 2.2f, 21f, 0f, 3f, 3f, 3f, 0.9f);
            SolidShapes.Beam(p.Main, new Pt(0f, 23f, 0f), new Pt(30f, 31f, 0f), 1.4f, 0.95f);
            SolidShapes.Beam(p.Main, new Pt(0f, 23f, 0f), new Pt(-9f, 22f, 0f), 1.2f, 0.9f);
            SolidShapes.Block(p.Accent, -9.5f, 19.5f, 0f, 4f, 3f, 3f, 0.7f);
            SolidShapes.Beam(p.Accent, new Pt(30f, 31f, 0f), new Pt(30f, 10f, 0f), 0.15f, 0.6f);
            SolidShapes.Block(p.Accent, 30f, 8.5f, 0f, 1f, 1.5f, 1f, 0.7f);
            return p;
        }

        // A small steamer or tug lying along z, waterline at y = 0: hull, cabin and a funnel.
        static PortPropParts Boat()
        {
            var p = new PortPropParts();
            SolidShapes.ChamferBox(p.Main, 0f, -0.5f, 0f, 3f, 1.4f, 9f, 0.3f, 0.8f);
            SolidShapes.Pyramid(p.Main, 0f, 0.9f, 4.3f, 1.2f, 1.2f, 0.4f, 0.85f);
            SolidShapes.ChamferBox(p.Accent, 0f, 0.9f, -1f, 2.2f, 1.6f, 3.5f, 0.15f, 0.95f);
            SolidShapes.Cylinder(p.Accent, 0f, 2.5f, -2.2f, 0.3f, 1.2f, 8, 0.6f);
            return p;
        }

        // A floating landing stage, 3 x 14 m, deck 0.6 m high on the water, with bollards and a gangway to the quay on its west side.
        static PortPropParts Pontoon()
        {
            var p = new PortPropParts();
            SolidShapes.Block(p.Main, 0f, 0f, 0f, 3f, 0.6f, 14f, 0.8f);
            SolidShapes.Block(p.Accent, -2.7f, 0.3f, 0f, 2.4f, 0.15f, 1.2f, 0.75f);
            foreach (var z in new[] { -6f, -2f, 2f, 6f })
            {
                SolidShapes.Block(p.Accent, 1.1f, 0.6f, z, 0.3f, 0.5f, 0.3f, 0.7f);
            }

            return p;
        }

        /// <summary>Where a lamp's lantern glows (height above the ground), for the night glow.</summary>
        public const float LampLanternHeight = 4.65f;

        /// <summary>Radius of the roundabout's painted paving, and of its flower bed with the monument.</summary>
        public const float RoundaboutRadius = 9f;

        public const float RoundaboutBedRadius = 3.45f;

        // A cast-iron street lamp (#449): stepped base, shaft with collars, two scroll arms with small side lanterns, a big lantern and a finial.
        static PortPropParts Lamp()
        {
            var p = new PortPropParts();
            SolidShapes.Cylinder(p.Main, 0f, 0f, 0f, 0.28f, 0.22f, 8, 0.7f);
            SolidShapes.Cylinder(p.Main, 0f, 0.22f, 0f, 0.2f, 0.7f, 8, 0.8f);
            SolidShapes.Cylinder(p.Main, 0f, 0.92f, 0f, 0.24f, 0.12f, 8, 0.9f);
            SolidShapes.Cylinder(p.Main, 0f, 1.04f, 0f, 0.11f, 2.9f, 8, 0.85f);
            SolidShapes.Cylinder(p.Main, 0f, 3.94f, 0f, 0.17f, 0.12f, 8, 0.95f);
            SolidShapes.Cylinder(p.Main, 0f, 4.06f, 0f, 0.09f, 0.34f, 8, 0.85f);
            foreach (var side in new[] { -1f, 1f })
            {
                SolidShapes.Beam(p.Main, new Pt(0f, 4.15f, 0f), new Pt(side * 0.5f, 4.5f, 0f), 0.07f, 0.85f);
                SolidShapes.Beam(p.Main, new Pt(side * 0.5f, 4.5f, 0f), new Pt(side * 0.78f, 4.25f, 0f), 0.06f, 0.85f);
                SolidShapes.ChamferBox(p.Accent, side * 0.78f, 3.95f, 0f, 0.24f, 0.3f, 0.24f, 0.04f, 1f);
            }

            SolidShapes.ChamferBox(p.Accent, 0f, 4.4f, 0f, 0.5f, 0.55f, 0.5f, 0.07f, 1f);
            SolidShapes.Pyramid(p.Accent, 0f, 4.95f, 0f, 0.7f, 0.7f, 0.32f, 0.9f);
            SolidShapes.Cylinder(p.Main, 0f, 5.2f, 0f, 0.04f, 0.28f, 5, 0.9f);
            return p;
        }

        // A roundabout in the pedestrian boulevard (#449): painted concentric paving rings in a checker of two shades (the radial plan of the old
        // port), a curbed flower bed with tufts (flat top), and an obelisk in the middle. Main = paving, curb and obelisk, Accent = the flowers.
        static PortPropParts Roundabout()
        {
            var p = new PortPropParts();
            const int segments = 24;
            var radii = new[] { 3.6f, 4.9f, 6.2f, 7.5f, 8.8f, RoundaboutRadius };
            var below = new Pt(0f, -1f, 0f);
            for (var ring = 0; ring < radii.Length - 1; ring++)
            {
                for (var i = 0; i < segments; i++)
                {
                    float a0 = i * 2f * (float)Math.PI / segments, a1 = (i + 1) * 2f * (float)Math.PI / segments;
                    var shade = (ring + i) % 2 == 0 ? 1f : 0.74f;
                    SolidShapes.Face(p.Main, below, true, shade, new Pt(radii[ring] * (float)Math.Cos(a0), 0.13f, radii[ring] * (float)Math.Sin(a0)),
                        new Pt(radii[ring + 1] * (float)Math.Cos(a0), 0.13f, radii[ring + 1] * (float)Math.Sin(a0)),
                        new Pt(radii[ring + 1] * (float)Math.Cos(a1), 0.13f, radii[ring + 1] * (float)Math.Sin(a1)),
                        new Pt(radii[ring] * (float)Math.Cos(a1), 0.13f, radii[ring] * (float)Math.Sin(a1)));
                }
            }

            FacadeDetail.Lathe(p.Main, 0f, 0f, 0f, new[] { (RoundaboutBedRadius, 0.1f), (RoundaboutBedRadius, 0.5f), (3.05f, 0.5f), (0f, 0.5f) }, segments, 0.9f);
            SolidShapes.ChamferBox(p.Main, 0f, 0.5f, 0f, 2f, 0.6f, 2f, 0.08f, 0.85f);
            SolidShapes.Block(p.Main, 0f, 1.1f, 0f, 0.9f, 3.3f, 0.9f, 0.95f, false);
            SolidShapes.Pyramid(p.Main, 0f, 4.4f, 0f, 1.1f, 1.1f, 0.9f, 1f);
            foreach (var (radius, count) in new[] { (1.5f, 8), (2.1f, 12), (2.75f, 16) })
            {
                for (var i = 0; i < count; i++)
                {
                    var a = (i + radius) * 2f * (float)Math.PI / count;
                    SolidShapes.Cone(p.Accent, radius * (float)Math.Cos(a), 0.5f, radius * (float)Math.Sin(a), 0.2f, 0.42f, 5, 0.95f);
                }
            }

            return p;
        }

        // A raised flower bed 4 x 1.2 m along x: four low walls round soil, two rows of tufts. Main = walls and soil, Accent = the flowers.
        static PortPropParts FlowerBed()
        {
            var p = new PortPropParts();
            SolidShapes.Block(p.Main, 0f, 0f, -0.51f, 4f, 0.32f, 0.18f, 0.9f);
            SolidShapes.Block(p.Main, 0f, 0f, 0.51f, 4f, 0.32f, 0.18f, 0.9f);
            SolidShapes.Block(p.Main, -1.91f, 0f, 0f, 0.18f, 0.32f, 0.84f, 0.85f);
            SolidShapes.Block(p.Main, 1.91f, 0f, 0f, 0.18f, 0.32f, 0.84f, 0.85f);
            SolidShapes.Block(p.Main, 0f, 0f, 0f, 3.64f, 0.26f, 0.84f, 0.6f);
            for (var row = 0; row < 2; row++)
            {
                for (var i = 0; i < 7; i++)
                {
                    SolidShapes.Cone(p.Accent, -1.5f + i * 0.5f + row * 0.25f, 0.26f, -0.2f + row * 0.4f, 0.2f, 0.45f, 5, 0.95f);
                }
            }

            return p;
        }

        // A clay pot by a door, 0.5 m across: tapered pot and soil rim (Main), a mound of leaves and five flower heads (Accent).
        static PortPropParts FlowerPot()
        {
            var p = new PortPropParts();
            SolidShapes.Cone(p.Main, 0f, 0f, 0f, 0.2f, 0.12f, 8, 0.75f);
            SolidShapes.Cylinder(p.Main, 0f, 0.08f, 0f, 0.24f, 0.36f, 8, 0.9f);
            SolidShapes.Cylinder(p.Main, 0f, 0.42f, 0f, 0.27f, 0.06f, 8, 0.95f);
            // Green leaves and pink-red heads in the vertex tint (the accent material is white): one accent colour made pot and flowers the same red.
            SolidShapes.Cone(p.Accent.SetTint(0.36f, 0.58f, 0.26f), 0f, 0.44f, 0f, 0.26f, 0.32f, 7, 0.7f);
            p.Accent.SetTint(0.95f, 0.28f, 0.42f);
            for (var i = 0; i < 5; i++)
            {
                var a = i * Math.PI * 2.0 / 5.0;
                SolidShapes.Cone(p.Accent, (float)Math.Cos(a) * 0.14f, 0.6f, (float)Math.Sin(a) * 0.14f, 0.08f, 0.14f, 5, 1f);
            }

            return p;
        }

        // A park bench 1.8 m long along x, facing +z: iron legs and armrests (Accent), wooden seat slats and back slats (Main).
        static PortPropParts Bench()
        {
            var p = new PortPropParts();
            foreach (var x in new[] { -0.8f, 0.8f })
            {
                SolidShapes.Block(p.Accent, x, 0f, 0f, 0.08f, 0.42f, 0.45f, 0.6f);
                SolidShapes.Block(p.Accent, x, 0.42f, -0.2f, 0.08f, 0.45f, 0.06f, 0.6f);
                SolidShapes.Block(p.Accent, x, 0.6f, 0.02f, 0.08f, 0.05f, 0.42f, 0.65f);
            }

            for (var i = 0; i < 3; i++)
            {
                SolidShapes.Block(p.Main, 0f, 0.42f, -0.14f + i * 0.15f, 1.8f, 0.04f, 0.12f, 0.9f - i * 0.04f);
            }

            for (var i = 0; i < 2; i++)
            {
                SolidShapes.Block(p.Main, 0f, 0.58f + i * 0.17f, -0.22f, 1.8f, 0.11f, 0.04f, 0.85f);
            }

            return p;
        }

        /// <summary>The main cable's height at x along the span (a parabola, towers at the top).</summary>
        public static float CableHeight(float x)
        {
            var t = x / BridgeHalfSpan;
            return BridgeDeckTop + 0.7f + (BridgeTowerTop - BridgeDeckTop - 0.7f) * t * t;
        }

        // A suspension bridge along x, 180 m of deck at 19 to 21 m, two towers, parabolic cables and hangers, abutments on both banks.
        static PortPropParts Bridge()
        {
            var p = new PortPropParts();
            SolidShapes.Block(p.Main, 0f, 19.2f, 0f, 180f, 1.6f, 14f, 0.8f);
            foreach (var side in new[] { -1f, 1f })
            {
                SolidShapes.Block(p.Main, side * 89f, -1f, 0f, 4f, 20.2f, 14f, 0.7f);
                var tx = side * BridgeHalfSpan;
                foreach (var tz in new[] { -6f, 6f })
                {
                    SolidShapes.Block(p.Main, tx, -4f, tz, 3.2f, BridgeTowerTop + 4f, 3.2f, 0.85f);
                }

                SolidShapes.Block(p.Main, tx, 36f, 0f, 2.4f, 2f, 14.4f, 0.9f);
                SolidShapes.Block(p.Main, tx, 22f, 0f, 2.4f, 1.6f, 14.4f, 0.9f);
            }

            foreach (var z in new[] { -7.2f, 7.2f })
            {
                const int segments = 12;
                for (var i = 0; i < segments; i++)
                {
                    float x0 = -BridgeHalfSpan + 2f * BridgeHalfSpan * i / segments, x1 = -BridgeHalfSpan + 2f * BridgeHalfSpan * (i + 1) / segments;
                    SolidShapes.Beam(p.Accent, new Pt(x0, CableHeight(x0), z), new Pt(x1, CableHeight(x1), z), 0.5f, 0.9f);
                }

                foreach (var side in new[] { -1f, 1f })
                {
                    SolidShapes.Beam(p.Accent, new Pt(side * BridgeHalfSpan, BridgeTowerTop, z), new Pt(side * 90f, BridgeDeckTop, z), 0.5f, 0.85f); // ends on the deck's end, not in the air (#494)
                }

                for (var x = -48f; x <= 48f; x += 8f)
                {
                    SolidShapes.Beam(p.Accent, new Pt(x, CableHeight(x), z), new Pt(x, BridgeDeckTop, z), 0.18f, 0.8f);
                }
            }

            return p;
        }
    }
}
