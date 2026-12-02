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

        public static PortPropParts Build(PortPropKind kind)
        {
            switch (kind)
            {
                case PortPropKind.Crane: return Crane();
                case PortPropKind.Boat: return Boat();
                case PortPropKind.Pontoon: return Pontoon();
                case PortPropKind.Lamp: return Lamp();
                default: return Bridge();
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

        // A street lamp: a thin pole and a lantern with a little cap.
        static PortPropParts Lamp()
        {
            var p = new PortPropParts();
            SolidShapes.Cylinder(p.Main, 0f, 0f, 0f, 0.12f, 4.5f, 6, 0.8f);
            SolidShapes.ChamferBox(p.Accent, 0f, 4.5f, 0f, 0.5f, 0.45f, 0.5f, 0.06f, 1f);
            SolidShapes.Pyramid(p.Accent, 0f, 4.95f, 0f, 0.7f, 0.7f, 0.35f, 0.9f);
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
                    SolidShapes.Beam(p.Accent, new Pt(side * BridgeHalfSpan, BridgeTowerTop, z), new Pt(side * 95f, BridgeDeckTop, z), 0.5f, 0.85f);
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
