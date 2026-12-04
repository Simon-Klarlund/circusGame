using UnityEngine;

namespace CircusGame.World
{
    /// <summary>
    /// The ground-level parts of Braila's growth (#442) that are not houses: the boulevard's painted pavement (flat coloured strips over the
    /// cobble, from <see cref="BrailaExpansion.BoulevardPaving"/>) and the rows of trees along the boulevard and the Danube promenade
    /// (<see cref="BrailaExpansion.TreeLines"/>, one combined mesh per patch with trunk colliders, culled far away like the groves). Houses,
    /// the mill, the port props and the lamps are drawn by <c>BrailaHouses</c>.
    /// </summary>
    static class BrailaExpansionLevel
    {
        static readonly Color[] k_Paving =
        {
            new Color(0.78f, 0.28f, 0.22f), // red
            new Color(0.88f, 0.72f, 0.28f), // yellow
            new Color(0.25f, 0.55f, 0.55f), // teal
            new Color(0.86f, 0.50f, 0.20f), // orange
            new Color(0.30f, 0.42f, 0.65f), // blue
            new Color(0.90f, 0.84f, 0.70f), // cream cross bands
        };

        static readonly Color k_Leaves = new Color(0.40f, 0.57f, 0.27f);

        public static void Build(GameObject root, GreyboxLevel.Palette palette)
        {
            var paving = new GameObject("Boulevard paving");
            paving.transform.SetParent(root.transform, false);
            var strips = BrailaExpansion.BoulevardPaving();
            for (var i = 0; i < strips.Count; i++)
            {
                var r = strips[i].Rect;
                var band = strips[i].Colour == BrailaExpansion.PavingColours - 1;
                var part = GreyboxLevel.Box(paving, "Paving " + i, new Vector3((r.MinX + r.MaxX) * 0.5f, band ? 0.105f : 0.09f, (r.MinZ + r.MaxZ) * 0.5f),
                    new Vector3(r.MaxX - r.MinX, 0.02f, r.MaxZ - r.MinZ), palette.Get(k_Paving[strips[i].Colour % k_Paving.Length]));
                Object.DestroyImmediate(part.GetComponent<Collider>());
            }

            var trees = new GameObject("Avenue trees").transform;
            trees.SetParent(root.transform, false);
            var leaves = palette.Get(k_Leaves);
            var lines = BrailaExpansion.TreeLines();
            for (var i = 0; i < lines.Count; i++)
            {
                CountrysideLevel.BuildPatch(trees, lines[i], "Avenue " + i, leaves, true);
            }
        }
    }
}
