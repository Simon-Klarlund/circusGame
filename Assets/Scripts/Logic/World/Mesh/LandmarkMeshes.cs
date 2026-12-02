using System;
using CircusGame.Character;

namespace CircusGame.World
{
    /// <summary>The clock tower as one mesh per tint (stone, cream, yellow, patina, clock face and hands), house-local, base on y = 0.</summary>
    public sealed class ClockTowerParts
    {
        public readonly MeshData Stone = new MeshData();
        public readonly MeshData Cream = new MeshData();
        public readonly MeshData Yellow = new MeshData();
        public readonly MeshData Patina = new MeshData();
        public readonly MeshData Face = new MeshData();

        public int TriangleCount => Stone.TriangleCount + Cream.TriangleCount + Yellow.TriangleCount + Patina.TriangleCount + Face.TriangleCount;
    }

    /// <summary>Turnul cu Ceas (#437): a bevelled base and shaft, a round clock on each side, a gallery with pinnacles and a green spire.</summary>
    public static class LandmarkMeshes
    {
        const float k_Glass = 0.14f;

        public static ClockTowerParts ClockTower()
        {
            var t = new ClockTowerParts();
            var sides = new[] { WallFrame.FrontWall(5f), WallFrame.BackWall(5f), WallFrame.LeftWall(5f), WallFrame.RightWall(5f) };

            // Base with a plinth step and a gallery with corner pinnacles.
            SolidShapes.ChamferBox(t.Stone, 0f, 0f, 0f, 6.6f, 0.6f, 6.6f, 0.15f, 0.7f);
            SolidShapes.ChamferBox(t.Stone, 0f, 0.6f, 0f, 6f, 3.4f, 6f, 0.25f, 0.9f);
            SolidShapes.ChamferBox(t.Stone, 0f, 25f, 0f, 5.8f, 0.6f, 5.8f, 0.12f, 0.95f);
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var sz in new[] { -1f, 1f })
                {
                    SolidShapes.Block(t.Stone, sx * 2.6f, 25.6f, sz * 2.6f, 0.45f, 0.9f, 0.45f, 0.95f, false);
                    SolidShapes.Pyramid(t.Stone, sx * 2.6f, 26.5f, sz * 2.6f, 0.55f, 0.55f, 0.8f, 1f);
                }
            }

            // Shaft with string courses and tall slits.
            SolidShapes.ChamferBox(t.Cream, 0f, 4f, 0f, 4.4f, 16f, 4.4f, 0.2f, 0.9f);
            SolidShapes.Block(t.Cream, 0f, 11.8f, 0f, 4.9f, 0.35f, 4.9f, 1f);
            SolidShapes.Block(t.Cream, 0f, 16.8f, 0f, 4.9f, 0.35f, 4.9f, 1f);
            foreach (var f in new[] { WallFrame.FrontWall(4.4f), WallFrame.BackWall(4.4f), WallFrame.LeftWall(4.4f), WallFrame.RightWall(4.4f) })
            {
                SolidShapes.ArchPane(t.Cream, f, 0f, 7f, 0.7f, 2.6f, 0.03f, k_Glass);
                SolidShapes.ArchPane(t.Cream, f, 0f, 13.2f, 0.7f, 2.6f, 0.03f, k_Glass);
            }

            // Clock storey, corbels and the lantern with its openings.
            SolidShapes.Block(t.Yellow, 0f, 19.6f, 0f, 5.5f, 0.4f, 5.5f, 0.85f);
            SolidShapes.ChamferBox(t.Yellow, 0f, 20f, 0f, 5f, 5f, 5f, 0.2f, 0.9f);
            SolidShapes.ChamferBox(t.Cream, 0f, 25.6f, 0f, 3.2f, 2.8f, 3.2f, 0.15f, 0.9f);
            foreach (var f in new[] { WallFrame.FrontWall(3.2f), WallFrame.BackWall(3.2f), WallFrame.LeftWall(3.2f), WallFrame.RightWall(3.2f) })
            {
                SolidShapes.ArchPane(t.Cream, f, 0f, 26.1f, 1.2f, 1.9f, 0.03f, k_Glass);
            }

            // A round face and two hands on each side of the clock storey.
            foreach (var f in sides)
            {
                SolidShapes.Disc(t.Face, f, 0f, 22.5f, 1.8f, 0.07f, 16, 0.55f);
                SolidShapes.Disc(t.Face, f, 0f, 22.5f, 1.55f, 0.1f, 16, 1f);
                SolidShapes.Box(t.Face, f, -0.09f, 0.09f, 22.5f, 23.85f, 0.1f, 0.16f, 0.1f, false, false);
                SolidShapes.Box(t.Face, f, 0f, 0.95f, 22.42f, 22.58f, 0.16f, 0.2f, 0.1f, false, false);
            }

            // Green spire on a skirt, with a finial.
            var spire = RoofMeshes.Hip(3.2f, 3.2f, 6f, 0.3f, 0.3f, 0f);
            spire.Translate(0f, 28.4f, 0f);
            t.Patina.Append(spire);
            SolidShapes.Pyramid(t.Patina, 0f, 34.3f, 0f, 0.35f, 0.35f, 1.8f, 1f);
            return t;
        }
    }
}
