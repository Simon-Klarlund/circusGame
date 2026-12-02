using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Police
{
    /// <summary>
    /// Builds the grey-box police cell (#53): a small barred room far outside the yard, where caught players are
    /// teleported and held. Every machine builds it locally; the server decides who is inside. The window in the
    /// north wall has bars and looks back towards the yard.
    /// </summary>
    public static class PoliceCellLevel
    {
        /// <summary>Centre of the cell. Far outside the fence and the street of houses, so nobody walks in by accident.</summary>
        public static readonly Vector3 Center = new Vector3(-400f, 0f, 400f); // out of sight of the town and the road in (CH-4c) until the police station exists (#409)

        /// <summary>Where a caught player stands inside the cell.</summary>
        public static readonly Vector3 CellSpawn = Center + new Vector3(0f, 0.1f, 0f);

        /// <summary>Where a released player is put: outside the yard's south gate, next to the spawn area.</summary>
        public static readonly Vector3 ReleaseSpot = new Vector3(0f, 0.1f, -12f);

        /// <summary>Where a cellmate (#55) stands, on the cell floor. The spots are in <see cref="CellmateTuning"/>.</summary>
        public static Vector3 CellmateSpot(Cellmate cellmate)
        {
            var spot = CellmateRules.SpotOf(cellmate);
            return Center + new Vector3(spot.X, 0f, spot.Z);
        }

        /// <summary>A position relative to the cell's centre on the ground plane, for <see cref="CellmateRules"/>.</summary>
        public static PlanePoint ToCell(Vector3 position) => new PlanePoint(position.x - Center.x, position.z - Center.z);

        const float k_HalfWidth = 2.5f;
        const float k_HalfDepth = 2.5f;
        const float k_Height = 3f;
        const float k_Thickness = 0.3f;

        static readonly Color k_Wall = new Color(0.34f, 0.34f, 0.37f);
        static readonly Color k_Floor = new Color(0.25f, 0.25f, 0.26f);
        static readonly Color k_Bars = new Color(0.12f, 0.12f, 0.13f);
        static readonly Color k_Bunk = new Color(0.45f, 0.36f, 0.28f);
        static readonly Color k_Lamp = new Color(1f, 0.78f, 0.5f);

        public static GameObject Build(Material baseMaterial)
        {
            var root = new GameObject("Police cell");
            root.transform.position = Center;

            var wall = GreyboxShapes.Tinted(baseMaterial, k_Wall, "Cell wall");
            var floor = GreyboxShapes.Tinted(baseMaterial, k_Floor, "Cell floor");
            var bars = GreyboxShapes.Tinted(baseMaterial, k_Bars, "Cell bars");
            var bunk = GreyboxShapes.Tinted(baseMaterial, k_Bunk, "Cell bunk");

            Solid(root, "Floor", new Vector3(0f, -0.15f, 0f), new Vector3(k_HalfWidth * 2f + 1f, 0.3f, k_HalfDepth * 2f + 1f), floor);
            Solid(root, "Ceiling", new Vector3(0f, k_Height + 0.15f, 0f), new Vector3(k_HalfWidth * 2f + 1f, 0.3f, k_HalfDepth * 2f + 1f), wall);
            Solid(root, "Wall South", new Vector3(0f, k_Height * 0.5f, -k_HalfDepth), new Vector3(k_HalfWidth * 2f, k_Height, k_Thickness), wall);
            Solid(root, "Wall West", new Vector3(-k_HalfWidth, k_Height * 0.5f, 0f), new Vector3(k_Thickness, k_Height, k_HalfDepth * 2f), wall);
            Solid(root, "Wall East", new Vector3(k_HalfWidth, k_Height * 0.5f, 0f), new Vector3(k_Thickness, k_Height, k_HalfDepth * 2f), wall);

            // North wall: a solid lower part and top, and a barred window between them.
            Solid(root, "Wall North (low)", new Vector3(0f, 0.5f, k_HalfDepth), new Vector3(k_HalfWidth * 2f, 1f, k_Thickness), wall);
            Solid(root, "Wall North (high)", new Vector3(0f, 2.75f, k_HalfDepth), new Vector3(k_HalfWidth * 2f, 0.5f, k_Thickness), wall);
            for (var i = 0; i < 7; i++)
            {
                var x = -k_HalfWidth + 0.35f + i * ((k_HalfWidth * 2f - 0.7f) / 6f);
                Solid(root, $"Bar {i}", new Vector3(x, 1.875f, k_HalfDepth), new Vector3(0.08f, 1.75f, 0.08f), bars);
            }

            Solid(root, "Bunk", new Vector3(-1.6f, 0.4f, -1.2f), new Vector3(1f, 0.8f, 2.2f), bunk);

            var lamp = new GameObject("Cell lamp");
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = k_Lamp;
            light.range = 8f;
            light.intensity = 1.6f;

            return root;
        }

        static void Solid(GameObject root, string name, Vector3 position, Vector3 size, Material material) =>
            GreyboxShapes.Part(PrimitiveType.Cube, name, root.transform, position, size, material, keepCollider: true);
    }
}
