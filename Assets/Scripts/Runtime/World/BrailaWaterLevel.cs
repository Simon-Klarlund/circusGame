using UnityEngine;

namespace CircusGame.World
{
    /// <summary>
    /// The water round Braila's island (#442): the Danube along the east and round the north, the salt lake in the west and the south
    /// channel (<see cref="BrailaWater"/>, engine-free and tested). Draws the water planes (no colliders), puts an invisible
    /// deep-water wall into the water half a metre out from every shore, so nobody can wade out, and builds the causeway on piers that
    /// once carried the road in over the south channel (the drive in now starts in town, #496: the causeway keeps its own deck, a barrier
    /// at the far end, and the road block). The east shore's wall is the reed bank in <c>CountrysideLevel</c>. The safety net far below still catches anything that falls.
    /// </summary>
    static class BrailaWaterLevel
    {
        const float k_WaterY = -1.2f;
        const float k_WallHeight = 8f;
        const float k_WallThickness = 3f;
        const float k_ParapetHeight = 4f;
        const float k_PierSpacing = 20f;

        static readonly Color k_Water = new Color(0.22f, 0.36f, 0.44f);
        static readonly Color k_Concrete = new Color(0.58f, 0.57f, 0.54f);
        static readonly Color k_Rail = new Color(0.40f, 0.40f, 0.42f);

        public static void Build(GameObject root, GreyboxLevel.Palette palette)
        {
            var water = palette.Get(k_Water);
            foreach (var body in BrailaWater.Bodies)
            {
                var r = body.Rect;
                Visual(root, body.Name + " water", new Vector3((r.MinX + r.MaxX) * 0.5f, k_WaterY, (r.MinZ + r.MaxZ) * 0.5f),
                    new Vector3(r.MaxX - r.MinX, 0.1f, r.MaxZ - r.MinZ), water);
            }

            BuildShoreWalls(root);
            BuildCauseway(root, palette);
        }

        // Invisible walls in the water, just past the shore: west, north and south (with the causeway left open). Overlong so the corners close.
        static void BuildShoreWalls(GameObject root)
        {
            var inset = BrailaWater.WallInset + k_WallThickness * 0.5f;
            var spanZ = BrailaWater.LandMaxZ - BrailaWater.LandMinZ + 2f * k_WallThickness;
            var centreZ = (BrailaWater.LandMinZ + BrailaWater.LandMaxZ) * 0.5f;
            Blocker(root, "Shore wall west", new Vector3(BrailaWater.LandMinX - inset, 3f, centreZ), new Vector3(k_WallThickness, k_WallHeight, spanZ));

            var minX = BrailaWater.LandMinX - k_WallThickness;
            var maxX = BrailaWater.LandMaxX + k_WallThickness;
            Blocker(root, "Shore wall north", new Vector3((minX + maxX) * 0.5f, 3f, BrailaWater.LandMaxZ + inset), new Vector3(maxX - minX, k_WallHeight, k_WallThickness));

            // The south shore, in two pieces that end at the causeway's parapets.
            var z = BrailaWater.LandMinZ - inset;
            var gapMin = BrailaCountryside.RoadGapMinX - 0.4f;
            var gapMax = BrailaCountryside.RoadGapMaxX + 0.4f;
            Blocker(root, "Shore wall south (west)", new Vector3((minX + gapMin) * 0.5f, 3f, z), new Vector3(gapMin - minX, k_WallHeight, k_WallThickness));
            Blocker(root, "Shore wall south (east)", new Vector3((gapMax + maxX) * 0.5f, 3f, z), new Vector3(maxX - gapMax, k_WallHeight, k_WallThickness));
        }

        // Piers under the road in, and a parapet along each side: a low visible rail and a tall invisible collider, so neither a walker nor the truck leaves the deck.
        static void BuildCauseway(GameObject root, GreyboxLevel.Palette palette)
        {
            var parent = new GameObject("Causeway");
            parent.transform.SetParent(root.transform, false);
            var length = BrailaWater.CausewayMaxZ - BrailaWater.CausewayMinZ;
            var centreZ = (BrailaWater.CausewayMinZ + BrailaWater.CausewayMaxZ) * 0.5f;
            var concrete = palette.Get(k_Concrete);
            var rail = palette.Get(k_Rail);
            foreach (var sign in new[] { -1f, 1f })
            {
                var x = BrailaTownLayout.RoadInX + sign * (BrailaWater.CausewayHalfWidth + 0.2f);
                Blocker(parent, "Causeway parapet", new Vector3(x, k_ParapetHeight * 0.5f, centreZ), new Vector3(0.4f, k_ParapetHeight, length));
                Visual(parent, "Causeway rail", new Vector3(x, 1f, centreZ), new Vector3(0.12f, 0.12f, length), rail);
                for (var z = BrailaWater.CausewayMinZ + 3f; z < BrailaWater.CausewayMaxZ; z += 6f)
                {
                    Visual(parent, "Causeway post", new Vector3(x, 0.5f, z), new Vector3(0.15f, 1f, 0.15f), rail);
                }

                for (var z = BrailaWater.CausewayMinZ + k_PierSpacing * 0.5f; z < BrailaWater.CausewayMaxZ; z += k_PierSpacing)
                {
                    Visual(parent, "Causeway pier", new Vector3(BrailaTownLayout.RoadInX + sign * 5f, -3.4f, z), new Vector3(2.4f, 6f, 2.4f), concrete);
                }
            }

            // The deck and a barrier at the far end, where the mainland's road no longer runs on (#496).
            GreyboxLevel.Box(parent, "Causeway deck", new Vector3(BrailaTownLayout.RoadInX, -0.21f, centreZ), new Vector3(BrailaWater.CausewayHalfWidth * 2f, 0.5f, length), concrete);
            Blocker(parent, "Causeway end", new Vector3(BrailaTownLayout.RoadInX, k_ParapetHeight * 0.5f, BrailaWater.CausewayMinZ), new Vector3(BrailaWater.CausewayHalfWidth * 2f, k_ParapetHeight, 0.4f));
        }

        static void Blocker(GameObject root, string name, Vector3 position, Vector3 size)
        {
            var wall = new GameObject(name, typeof(BoxCollider)).transform;
            wall.SetParent(root.transform, false);
            wall.localPosition = position;
            wall.GetComponent<BoxCollider>().size = size;
        }

        static void Visual(GameObject root, string name, Vector3 position, Vector3 size, Material material)
        {
            var part = GreyboxLevel.Box(root, name, position, size, material);
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }
    }
}
