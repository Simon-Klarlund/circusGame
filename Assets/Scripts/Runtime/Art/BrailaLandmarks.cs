using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Braila's landmark (RU-6): a grey-box copy of the old-town clock tower (Turnul cu Ceas) behind the north street,
    /// tall enough to rise over the town's houses, so players can tell which city they are in. Built
    /// from primitives tinted with the city palette. No colliders here (BrailaHouses adds one), nothing networked, same on every
    /// client. Each later city gets its own landmark the same way.
    /// </summary>
    public static class BrailaLandmarks
    {
        /// <summary>On the market square's north edge (plan, #406); <c>BrailaHouses</c> gives it a collider.</summary>
        public static readonly Vector3 ClockTowerPosition = new Vector3(100f, 0f, 128f);

        static Material s_Base;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Base = null;

        public static GameObject Build(CityPalette palette)
        {
            s_Base = FindGreyboxMaterial();
            var root = new GameObject("Braila landmarks");
            var tower = new GameObject("Clock tower (Turnul cu Ceas)");
            tower.transform.SetParent(root.transform, false);
            tower.transform.localPosition = ClockTowerPosition;

            var facades = palette.Facades;
            var cream = Pick(facades, 0, new Color(0.94f, 0.89f, 0.78f));
            var yellow = Pick(facades, 1, new Color(0.85f, 0.64f, 0.25f));
            var rust = Pick(facades, 2, new Color(0.64f, 0.31f, 0.16f));
            var patina = Pick(facades, 3, new Color(0.37f, 0.50f, 0.42f));

            // Base, shaft, the clock storey with a face on each side, a gallery and a green spire.
            Part(tower, "Base", new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 6f), rust * palette.Dust);
            Part(tower, "Shaft", new Vector3(0f, 12f, 0f), new Vector3(4.4f, 16f, 4.4f), cream * palette.Dust);
            Part(tower, "Clock storey", new Vector3(0f, 22.5f, 0f), new Vector3(5f, 5f, 5f), yellow * palette.Dust);
            for (var side = 0; side < 4; side++)
            {
                var face = Part(tower, $"Clock face {side}", Vector3.zero, new Vector3(3f, 3f, 0.1f), new Color(0.96f, 0.94f, 0.88f));
                face.transform.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                face.transform.localPosition = new Vector3(0f, 22.5f, 0f) + face.transform.localRotation * new Vector3(0f, 0f, 2.56f);
                var hand = Part(tower, $"Clock hand {side}", Vector3.zero, new Vector3(0.18f, 1.3f, 0.06f), new Color(0.12f, 0.11f, 0.10f));
                hand.transform.localRotation = face.transform.localRotation * Quaternion.Euler(0f, 0f, 35f);
                hand.transform.localPosition = face.transform.localPosition + face.transform.localRotation * new Vector3(0.2f, 0.3f, 0.08f);
            }

            Part(tower, "Gallery", new Vector3(0f, 25.3f, 0f), new Vector3(5.8f, 0.6f, 5.8f), rust * palette.Dust);
            Part(tower, "Lantern", new Vector3(0f, 27f, 0f), new Vector3(3.2f, 2.8f, 3.2f), cream * palette.Dust);
            var spire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Place(spire, tower, "Spire", new Vector3(0f, 31f, 0f), new Vector3(2.6f, 2.6f, 2.6f), patina);
            var tip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Place(tip, tower, "Spire tip", new Vector3(0f, 35f, 0f), new Vector3(0.5f, 1.6f, 0.5f), patina);

            return root;
        }

        static Material FindGreyboxMaterial()
        {
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            return renderer != null ? renderer.sharedMaterial : null;
        }

        static Color Pick(Color[] colors, int index, Color fallback) =>
            colors != null && colors.Length > index ? colors[index] : fallback;

        static GameObject Part(GameObject parent, string name, Vector3 localPosition, Vector3 size, Color color)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Place(box, parent, name, localPosition, size, color);
            return box;
        }

        static void Place(GameObject go, GameObject parent, string name, Vector3 localPosition, Vector3 scale, Color color)
        {
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            ModelPlacer.StripColliders(go);
            // A bare primitive's built-in default material has no URP shader in a player build and renders magenta
            // (the "purple tower", MM-1), so start from the grey-box URP material the level uses.
            if (s_Base != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = s_Base;
            }

            ModelPlacer.Tint(go, color);
        }
    }
}
