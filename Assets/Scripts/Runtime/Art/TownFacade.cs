using CircusGame.World;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Wraps a grey-box building in a town building's generated mesh (walls, roof, trim), so special buildings (police station, easter-egg
    /// houses) look like their neighbours. The grey-box boxes stay inside for colliders; the wrap has none.
    /// </summary>
    public static class TownFacade
    {
        /// <summary>
        /// Adds the wrap under <paramref name="owner"/>, centred on it. <paramref name="width"/> runs along the front, which faces local +z turned
        /// by <paramref name="yaw"/>. Returns the distance from the centre to the front face.
        /// </summary>
        public static float Wrap(Transform owner, Material baseMaterial, BuildingKind kind, float width, float depth, float height, float yaw, int style,
            Color wall, Color roof, Color trim)
        {
            var outer = new TownBuilding(kind, 0f, 0f, width, depth, height, RoofKind.Pitched, yaw, style, false, TownDistrict.OldTown);
            var q = BuildingFacade.Quantized(outer);
            var pivot = new GameObject("Facade").transform;
            pivot.SetParent(owner, false);
            pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
            pivot.localScale = new Vector3(outer.Width / q.Width, outer.Height / q.Height, outer.Depth / q.Depth);
            var parts = BuildingMeshes.Build(outer);
            var key = "facade|" + BuildingMeshes.Key(outer);
            Part(pivot, "Walls", GeneratedMeshes.Get(key + "|walls", () => parts.Walls), GeneratedMeshes.Shaded(baseMaterial, wall, "Facade wall"));
            Part(pivot, "Roof", GeneratedMeshes.Get(key + "|roof", () => parts.Roof), GeneratedMeshes.Shaded(baseMaterial, roof, "Facade roof"));
            Part(pivot, "Trim", GeneratedMeshes.Get(key + "|trim", () => parts.Trim), GeneratedMeshes.Shaded(baseMaterial, trim, "Facade trim"));
            return outer.Depth * 0.5f;
        }

        static void Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
