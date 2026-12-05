using CircusGame.Art;
using CircusGame.Show;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Police
{
    /// <summary>
    /// Builds the grey-box police station (#409) on Strada Mare with the police cell (#53) inside it, where caught
    /// players are teleported and held. Every machine builds it locally; the server decides who is inside. The window in the
    /// north wall has bars and looks back towards the yard.
    /// </summary>
    public static class PoliceCellLevel
    {
        /// <summary>Centre of the cell, inside the police station (#409).</summary>
        public static readonly Vector3 Center = new Vector3(PoliceTuning.CellCentre.X, 0f, PoliceTuning.CellCentre.Z);

        /// <summary>Where a caught player stands inside the cell.</summary>
        public static readonly Vector3 CellSpawn = Center + new Vector3(0f, 0.1f, 0f);

        /// <summary>Where a released player is put: on the street in front of the station door.</summary>
        public static readonly Vector3 ReleaseSpot = new Vector3(PoliceTuning.StationDoor.X, 0.1f, PoliceTuning.StationDoor.Z);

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
            var station = BuildStation(baseMaterial);
            var root = new GameObject("Police cell");
            root.transform.SetParent(station.transform, false);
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

            return station;
        }

        static readonly Color k_StationWall = new Color(0.55f, 0.58f, 0.62f);
        static readonly Color k_Blue = new Color(0.15f, 0.3f, 0.75f);

        /// <summary>The outer shell: four solid walls and a roof around the cell, a painted door, a sign and the blue lamp, all on the street side (south).</summary>
        static GameObject BuildStation(Material baseMaterial)
        {
            var width = PoliceTuning.StationMaxX - PoliceTuning.StationMinX;
            var depth = PoliceTuning.StationMaxZ - PoliceTuning.StationMinZ;
            var centre = new Vector3((PoliceTuning.StationMinX + PoliceTuning.StationMaxX) * 0.5f, 0f, (PoliceTuning.StationMinZ + PoliceTuning.StationMaxZ) * 0.5f);
            const float height = 4.2f;
            var station = new GameObject("Police station");
            station.transform.position = centre;
            var wall = GreyboxShapes.Tinted(baseMaterial, k_StationWall, "Station wall");
            var blue = GreyboxShapes.Tinted(baseMaterial, k_Blue, "Station blue");
            var lampMaterial = GreyboxShapes.Tinted(baseMaterial, new Color(0.4f, 0.6f, 1f), "Station lamp");

            Solid(station, "Wall South", new Vector3(0f, height * 0.5f, -depth * 0.5f), new Vector3(width, height, k_Thickness), wall);
            Solid(station, "Wall North", new Vector3(0f, height * 0.5f, depth * 0.5f), new Vector3(width, height, k_Thickness), wall);
            Solid(station, "Wall West", new Vector3(-width * 0.5f, height * 0.5f, 0f), new Vector3(k_Thickness, height, depth), wall);
            Solid(station, "Wall East", new Vector3(width * 0.5f, height * 0.5f, 0f), new Vector3(k_Thickness, height, depth), wall);
            Solid(station, "Roof", new Vector3(0f, height + 0.2f, 0f), new Vector3(width + 0.6f, 0.4f, depth + 0.6f), blue);

            var front = Facade(station, baseMaterial, width, depth) - 0.03f;

            // The door is painted on, with no collider: nobody walks in, the cell is entered by being caught.
            var doorX = PoliceTuning.StationDoor.X - centre.x;
            GreyboxShapes.Part(PrimitiveType.Cube, "Door", station.transform, new Vector3(doorX, 1.1f, front), new Vector3(1.6f, 2.2f, 0.05f), blue, keepCollider: false);
            GreyboxShapes.Part(PrimitiveType.Cube, "Sign", station.transform, new Vector3(doorX, 3.3f, front), new Vector3(5f, 0.8f, 0.1f), blue, keepCollider: false);

            var lamp = GreyboxShapes.Part(PrimitiveType.Sphere, "Blue lamp", station.transform, new Vector3(doorX + 1.6f, 2.8f, front - 0.2f), new Vector3(0.4f, 0.4f, 0.4f), lampMaterial, keepCollider: false);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.3f, 0.5f, 1f);
            light.range = 10f;
            light.intensity = 1.5f;
            return station;
        }

        static readonly Color k_FacadeWall = new Color(0.86f, 0.82f, 0.72f);
        static readonly Color k_FacadeRoof = new Color(0.30f, 0.33f, 0.38f);
        static readonly Color k_FacadeTrim = new Color(0.95f, 0.93f, 0.88f);

        // The grey-box shell was a bare white box among the painted houses (photo tour 5). A town building's mesh (two storeys, front to the
        // south) now wraps it a little wider than the solid walls, which stay for the colliders and as the cell's inside. Returns the local z of
        // the facade's front face.
        static float Facade(GameObject station, Material baseMaterial, float width, float depth)
        {
            var outer = new TownBuilding(BuildingKind.Row, 0f, 0f, width + k_Thickness + 0.2f, depth + k_Thickness + 0.2f, 6.4f, RoofKind.Pitched, 180f, 3, false,
                TownDistrict.OldTown);
            var q = BuildingFacade.Quantized(outer);
            var pivot = new GameObject("Station facade").transform;
            pivot.SetParent(station.transform, false);
            pivot.localRotation = Quaternion.Euler(0f, outer.Yaw, 0f);
            pivot.localScale = new Vector3(outer.Width / q.Width, outer.Height / q.Height, outer.Depth / q.Depth);
            var parts = BuildingMeshes.Build(outer);
            var key = "police|" + BuildingMeshes.Key(outer);
            Part(pivot, "Walls", GeneratedMeshes.Get(key + "|walls", () => parts.Walls), GeneratedMeshes.Shaded(baseMaterial, k_FacadeWall, "Station facade wall"));
            Part(pivot, "Roof", GeneratedMeshes.Get(key + "|roof", () => parts.Roof), GeneratedMeshes.Shaded(baseMaterial, k_FacadeRoof, "Station facade roof"));
            Part(pivot, "Trim", GeneratedMeshes.Get(key + "|trim", () => parts.Trim), GeneratedMeshes.Shaded(baseMaterial, k_FacadeTrim, "Station facade trim"));
            return -outer.Depth * 0.5f;
        }

        static void Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static void Solid(GameObject root, string name, Vector3 position, Vector3 size, Material material) =>
            GreyboxShapes.Part(PrimitiveType.Cube, name, root.transform, position, size, material, keepCollider: true);
    }
}
