using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// A ring of low-poly houses and trees outside the yard fence, so the lot sits in a town instead of a void. Inside the
    /// walkable town (#405) the solid houses of <c>BrailaHouses</c> (#406) stand instead, so this ring only draws where the
    /// plan has fields (south and west).
    /// The houses are tinted with the city's facade colours (AD2). It is pure decoration with no colliders: the fence
    /// keeps players in. A fixed seed gives every client the same street.
    /// </summary>
    public static class BrailaBackdrop
    {
        /// <summary>The fence is at ±30 m; the street starts a little outside it.</summary>
        public const float InnerDistance = 37f;

        const float k_Spacing = 12f;
        const float k_OutskirtsSize = 2000f;
        const int k_Seed = 1859; // Braila's old town was rebuilt around then.

        public static GameObject Build(ArtLibrary art, CityPalette palette)
        {
            if (art == null || art.Buildings == null || art.Buildings.Length == 0)
            {
                return null;
            }

            var root = new GameObject("Braila backdrop");
            var random = new System.Random(k_Seed);
            var index = 0;

            // Flat land out to the far clip: from the arrival flyover the town otherwise floated on the sky photo's
            // own ground (a lagoon and a stone pier). A little below the yard's ground so the two never fight.
            var outskirts = GameObject.CreatePrimitive(PrimitiveType.Plane);
            outskirts.name = "Outskirts ground";
            Object.Destroy(outskirts.GetComponent<Collider>());
            outskirts.transform.SetParent(root.transform, false);
            outskirts.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            outskirts.transform.localScale = new Vector3(k_OutskirtsSize / 10f, 1f, k_OutskirtsSize / 10f);
            SurfaceSkin.Apply(outskirts.GetComponent<MeshRenderer>(), art.DryMud, palette.Dust, 0.5f); // tiling reads the scale; a plane is 10 m, so 5 m tiles

            // Four sides of a square street around the yard, houses facing in.
            for (var side = 0; side < 4; side++)
            {
                var yaw = side * 90f;
                var rotation = Quaternion.Euler(0f, yaw, 0f);
                for (var along = -InnerDistance - k_Spacing; along <= InnerDistance + k_Spacing; along += k_Spacing)
                {
                    var depth = InnerDistance + (float)random.NextDouble() * 6f;
                    var local = new Vector3(along + (float)(random.NextDouble() - 0.5) * 3f, 0f, -depth);
                    var position = rotation * local;
                    if (World.GreyboxLevel.InGateLane(position, 6f) || World.BrailaTownLayout.IsWalkable(position.x, position.z))
                    {
                        continue; // the road in comes through here (CH-4c), and the town's streets run inside the plan's bounds (#405)
                    }

                    var model = art.Buildings[random.Next(art.Buildings.Length)];
                    var height = 7f + (float)random.NextDouble() * 6f;

                    var house = ModelPlacer.Place(model, root.transform, $"House {index}", position, yaw, height);
                    var facade = palette.Facades.Length > 0 ? palette.Facades[index % palette.Facades.Length] : Color.white;
                    ModelPlacer.Tint(house, Color.Lerp(Color.white, facade, 0.55f) * palette.Dust);
                    index++;

                    // Now and then a tree in front of the houses, between them and the fence.
                    if (art.Trees != null && art.Trees.Length > 0 && random.NextDouble() < 0.45)
                    {
                        var treeLocal = new Vector3(along + k_Spacing * 0.5f, 0f, -(InnerDistance - 3.5f));
                        var tree = ModelPlacer.Place(art.Trees[random.Next(art.Trees.Length)], root.transform, $"Tree {index}",
                            rotation * treeLocal, (float)random.NextDouble() * 360f, 6f + (float)random.NextDouble() * 4f);
                        ModelPlacer.Tint(tree, palette.Dust);
                    }
                }
            }

            return root;
        }
    }
}
