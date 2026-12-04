using CircusGame.World;
using UnityEngine;

namespace CircusGame.Art
{
    public static partial class BrailaHouses
    {
        static readonly Color k_Lawn = new Color(0.42f, 0.56f, 0.30f);
        static readonly Color k_HillGrass = new Color(0.46f, 0.60f, 0.32f);
        static readonly Color k_ParkLeaves = new Color(0.32f, 0.46f, 0.24f);

        // Lawns and hills join the houses' static batch; the park trees are already one combined mesh per patch, so they live outside it.
        static void BuildGreens(Transform parent, TownGreenContent greens, CityPalette palette)
        {
            var group = new GameObject("Town greens").transform;
            group.SetParent(parent, false);
            foreach (var lawn in greens.Lawns)
            {
                Part(group, "Lawn", new Vector3((lawn.MinX + lawn.MaxX) * 0.5f, 0.012f, (lawn.MinZ + lawn.MaxZ) * 0.5f),
                    new Vector3(lawn.MaxX - lawn.MinX, 0.02f, lawn.MaxZ - lawn.MinZ), k_Lawn * palette.Dust, false);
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
    }
}
