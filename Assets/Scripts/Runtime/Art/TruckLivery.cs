using CircusGame.Show;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// The truck's circus paint job (GFX-24, after Peter's inspo board: a rounded truck pulling a painted wagon with big
    /// lettering): a marquee board with bulbs on the cab roof that reads "CIRCUS" from the front and the back, and a
    /// red and cream scalloped valance along both sides of the bed. It is a child of the truck named "Livery", looks
    /// only (no colliders, no shadows), and sits clear of the seats, the cab and the bed deck where players ride and
    /// load gear. The shop's paint, sign and string lights (<c>TruckStyleView</c>) still come on top.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckLivery : MonoBehaviour
    {
        const float k_RoofHeight = TruckSkin.ModelHeight;
        const float k_BedLength = 5.2f;
        const float k_BedFrontZ = 1.4f;
        const int k_Flaps = 13;

        static readonly Color k_Red = new Color(0.70f, 0.15f, 0.13f);
        static readonly Color k_Cream = new Color(0.93f, 0.86f, 0.72f);
        static readonly Color k_Gold = new Color(0.95f, 0.72f, 0.22f);
        static readonly Color k_Post = new Color(0.30f, 0.22f, 0.16f);

        void Start()
        {
            if (transform.Find("Livery") != null)
            {
                return;
            }

            var renderer = GetComponentInChildren<MeshRenderer>();
            if (renderer == null || renderer.sharedMaterial == null)
            {
                return;
            }

            var root = new GameObject("Livery").transform;
            root.SetParent(transform, false);
            var template = renderer.sharedMaterial;
            BuildMarquee(root, template);
            BuildValance(root, template);
        }

        static void BuildMarquee(Transform root, Material template)
        {
            const float z = 2.3f;
            var y = k_RoofHeight + 0.55f;
            Part(PrimitiveType.Cube, "Marquee post L", root, template, new Vector3(-0.8f, k_RoofHeight + 0.15f, z), new Vector3(0.08f, 0.3f, 0.08f), k_Post);
            Part(PrimitiveType.Cube, "Marquee post R", root, template, new Vector3(0.8f, k_RoofHeight + 0.15f, z), new Vector3(0.08f, 0.3f, 0.08f), k_Post);
            Part(PrimitiveType.Cube, "Marquee board", root, template, new Vector3(0f, y, z), new Vector3(2.0f, 0.62f, 0.12f), k_Red);
            Part(PrimitiveType.Cube, "Marquee panel", root, template, new Vector3(0f, y, z), new Vector3(1.8f, 0.46f, 0.125f), k_Cream);

            // Lettering on both faces. A TextMesh reads from its -z side, so the front (+z) face is turned round.
            Letters(root, "CIRCUS", new Vector3(0f, y, z + 0.075f), Quaternion.Euler(0f, 180f, 0f));
            Letters(root, "CIRCUS", new Vector3(0f, y, z - 0.075f), Quaternion.identity);

            // Gold bulbs round the board's top edge.
            for (var i = 0; i < 7; i++)
            {
                var x = Mathf.Lerp(-0.9f, 0.9f, i / 6f);
                Part(PrimitiveType.Sphere, "Marquee bulb", root, template, new Vector3(x, y + 0.34f, z), new Vector3(0.09f, 0.09f, 0.09f), k_Gold);
            }
        }

        static void BuildValance(Transform root, Material template)
        {
            var step = k_BedLength / k_Flaps;
            for (var side = -1; side <= 1; side += 2)
            {
                for (var i = 0; i < k_Flaps; i++)
                {
                    var z = k_BedFrontZ - step * (i + 0.5f);
                    var colour = i % 2 == 0 ? k_Red : k_Cream;
                    var flap = Part(PrimitiveType.Cube, "Valance", root, template, new Vector3(side * 1.275f, 1.4f, z), new Vector3(0.03f, 0.22f, step), colour);
                    var lobe = Part(PrimitiveType.Sphere, "Valance lobe", flap, template, new Vector3(0f, -0.5f, 0f), new Vector3(1f, 0.7f, 0.9f), colour);
                    lobe.localScale = new Vector3(1.4f, 0.4f, 0.95f);
                }
            }
        }

        static void Letters(Transform root, string text, Vector3 position, Quaternion rotation)
        {
            var label = ShowArena.Label(root.gameObject, text, position, 0.085f, rotation);
            if (label != null)
            {
                label.color = k_Red;
                label.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static Transform Part(PrimitiveType type, string name, Transform parent, Material template, Vector3 position, Vector3 scale, Color colour)
        {
            var part = GreyboxShapes.Part(type, name, parent, position, scale, GreyboxShapes.Tinted(template, colour, name));
            part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }
    }
}
