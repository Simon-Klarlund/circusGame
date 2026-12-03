using CircusGame.Character;
using CircusGame.World;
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

            // Generated low-poly tower (#437, LandmarkMeshes.ClockTower): bevelled base and shaft, round clock faces, gallery with
            // pinnacles and a green spire. One mesh per tint, drawn with the same vertex-shade material as the characters.
            var parts = LandmarkMeshes.ClockTower();
            MeshPart("Stone", "clock-stone", parts.Stone, tower, rust * palette.Dust);
            MeshPart("Shaft", "clock-cream", parts.Cream, tower, cream * palette.Dust);
            MeshPart("Clock storey", "clock-yellow", parts.Yellow, tower, yellow * palette.Dust);
            MeshPart("Spire", "clock-patina", parts.Patina, tower, patina);
            MeshPart("Clock faces", "clock-face", parts.Face, tower, new Color(0.96f, 0.94f, 0.88f));

            return root;
        }

        static void MeshPart(string name, string key, MeshData data, GameObject parent, Color colour)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = CharacterMeshCache.Get(key, () => data);
            // Same shader switch as the houses: the vertex shade (creases, glass, clock hands) multiplies into the tint.
            if (s_Base != null)
            {
                var material = new Material(s_Base) { name = "Landmark vertex shade" };
                var shader = CharacterRig.VertexShadeShader;
                if (shader != null)
                {
                    material.shader = shader;
                    material.SetColor("_BaseColor", Color.white);
                }

                go.GetComponent<Renderer>().sharedMaterial = material;
            }

            ModelPlacer.Tint(go, colour);
        }

        internal static Material FindGreyboxMaterial()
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
