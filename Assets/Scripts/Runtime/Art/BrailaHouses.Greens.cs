using CircusGame.World;
using UnityEngine;

namespace CircusGame.Art
{
    public static partial class BrailaHouses
    {
        // Tints over the mud texture, like the meadow round the town (YardDressing), but greener so a park reads as grass (#529).
        static readonly Color k_Lawn = new Color(0.52f, 0.80f, 0.36f);
        static readonly Color k_HillGrass = new Color(0.56f, 0.82f, 0.38f);
        static readonly Color k_ParkLeaves = new Color(0.42f, 0.60f, 0.28f);

        // Lawns and hills join the houses' static batch; the park trees are already one combined mesh per patch, so they live outside it.
        static void BuildGreens(Transform parent, TownGreenContent greens, ArtLibrary art, CityPalette palette)
        {
            var group = new GameObject("Town greens").transform;
            group.SetParent(parent, false);
            foreach (var lawn in greens.Lawns)
            {
                var part = Part(group, "Lawn", new Vector3((lawn.MinX + lawn.MaxX) * 0.5f, 0.012f, (lawn.MinZ + lawn.MaxZ) * 0.5f),
                    new Vector3(lawn.MaxX - lawn.MinX, 0.02f, lawn.MaxZ - lawn.MinZ), k_Lawn * palette.Dust, false);
                Grass(part, art, k_Lawn * palette.Dust);
            }

            foreach (var hill in greens.Hills)
            {
                var go = new GameObject("Park hill", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                go.transform.SetParent(group, false);
                go.transform.localPosition = new Vector3(hill.X, -0.02f, hill.Z); // the foot tucks under the lawn
                go.transform.localScale = new Vector3(hill.Radius, hill.Height, hill.Radius);
                go.GetComponent<MeshFilter>().sharedMesh = FarBackdropMeshes.Mound;
                go.GetComponent<MeshCollider>().sharedMesh = FarBackdropMeshes.Mound;
                Skin(go, k_HillGrass * palette.Dust);
                Grass(go, art, k_HillGrass * palette.Dust);
            }

            var trees = new GameObject("Braila park trees").transform;
            var leaves = s_Base != null ? new Material(s_Base) { name = "Park leaves" } : null;
            if (leaves != null && leaves.HasProperty(k_BaseColor))
            {
                leaves.SetColor(k_BaseColor, k_ParkLeaves * palette.Dust);
            }

            for (var i = 0; i < greens.Trees.Count; i++)
            {
                CountrysideLevel.BuildPatch(trees, greens.Trees[i], "Park trees " + i, leaves, true);
            }
        }

        // The textured grey-box material (the vertex-shade one has no texture slot), so a lawn is grass and not a flat painted sheet.
        static void Grass(GameObject go, ArtLibrary art, Color tint)
        {
            var renderer = go.GetComponent<Renderer>();
            if (art == null || art.DryMud == null || s_Base == null || renderer == null)
            {
                return;
            }

            renderer.sharedMaterial = s_Base;
            SurfaceSkin.Apply(renderer, art.DryMud, tint, 6f);
        }
    }
}
