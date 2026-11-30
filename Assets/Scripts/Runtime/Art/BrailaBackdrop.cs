using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// A ring of low-poly houses and trees outside the yard fence, so the lot sits in a town instead of a void.
    /// The houses are tinted with the city's facade colours (AD2). It is pure decoration with no colliders: the fence
    /// keeps players in. A fixed seed gives every client the same street.
    /// </summary>
    public static class BrailaBackdrop
    {
        /// <summary>The fence is at ±30 m; the street starts a little outside it.</summary>
        public const float InnerDistance = 37f;

        const float k_Spacing = 12f;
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
