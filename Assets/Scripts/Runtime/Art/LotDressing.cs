using CircusGame.DayNight;
using CircusGame.Lot;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Makes the empty lot look abandoned but moody (POL-25): weed tufts at the fence, puddles on the open ground and a
    /// lone lamp. The fence is the yard's corrugated-iron wall (<see cref="YardDressing"/>) and the "LOT FOR RENT" board is
    /// <c>HireView</c>'s. Grey-box primitives, no colliders, local only; positions are in <see cref="LotDressingSpots"/>.
    /// </summary>
    public static class LotDressing
    {
        static readonly Color k_Weed = new Color(0.36f, 0.42f, 0.16f);
        static readonly Color k_DryWeed = new Color(0.58f, 0.5f, 0.24f);
        static readonly Color k_Puddle = new Color(0.16f, 0.2f, 0.24f);
        static readonly Color k_Metal = new Color(0.22f, 0.2f, 0.19f);
        static readonly Color k_Bulb = new Color(1f, 0.82f, 0.55f);

        static Material s_Material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Material = null;

        public static GameObject Build()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                return null;
            }

            s_Material = new Material(shader);
            var root = new GameObject("Lot dressing").transform;
            for (var i = 0; i < LotDressingSpots.Weeds.Length; i++)
            {
                Weeds(root, LotDressingSpots.Weeds[i], i);
            }

            foreach (var puddle in LotDressingSpots.Puddles)
            {
                var d = puddle.Radius * 2f;
                Piece(root, PrimitiveType.Cylinder, "Puddle", new Vector3(puddle.X, 0.012f, puddle.Z), new Vector3(d, 0.005f, d * 0.7f), k_Puddle, 0.95f);
            }

            Lamp(root, LotDressingSpots.Lamp);
            return root.gameObject;
        }

        static void Weeds(Transform root, LotDressingSpots.Spot spot, int seed)
        {
            var random = new System.Random(seed * 31 + 7);
            for (var i = 0; i < 7; i++)
            {
                var angle = (float)(random.NextDouble() * Mathf.PI * 2f);
                var reach = (float)random.NextDouble() * spot.Radius;
                var height = 0.35f + (float)random.NextDouble() * 0.45f;
                var blade = Piece(root, PrimitiveType.Cube, "Weed",
                    new Vector3(spot.X + Mathf.Cos(angle) * reach, height * 0.5f, spot.Z + Mathf.Sin(angle) * reach),
                    new Vector3(0.04f, height, 0.02f), i % 3 == 0 ? k_DryWeed : k_Weed, 0.1f);
                blade.localRotation = Quaternion.Euler((float)(random.NextDouble() - 0.5) * 30f, (float)random.NextDouble() * 360f, (float)(random.NextDouble() - 0.5) * 30f);
            }
        }

        static void Lamp(Transform root, LotDressingSpots.Spot spot)
        {
            var lamp = new GameObject("Lot lamp").transform;
            lamp.SetParent(root, false);
            lamp.position = new Vector3(spot.X, 0f, spot.Z);
            Piece(lamp, PrimitiveType.Cylinder, "Pole", new Vector3(0f, 2.2f, 0f), new Vector3(0.14f, 2.2f, 0.14f), k_Metal, 0.2f);
            Piece(lamp, PrimitiveType.Cube, "Arm", new Vector3(0.35f, 4.35f, 0f), new Vector3(0.8f, 0.08f, 0.08f), k_Metal, 0.2f);
            Piece(lamp, PrimitiveType.Cube, "Shade", new Vector3(0.7f, 4.4f, 0f), new Vector3(0.5f, 0.1f, 0.5f), k_Metal, 0.2f);
            var bulb = Piece(lamp, PrimitiveType.Sphere, "Bulb", new Vector3(0.7f, 4.25f, 0f), Vector3.one * 0.28f, k_Bulb * 0.8f, 0.1f);
            // Unlit, so the bulb glows: lit, it was a dark ball on a dark post at night (night tour 29).
            var glow = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            if (glow != null)
            {
                var renderer = bulb.GetComponent<Renderer>();
                renderer.SetPropertyBlock(null);
                renderer.sharedMaterial = new Material(glow) { name = "Lot lamp bulb", color = new Color(1f, 0.85f, 0.55f) };
            }

            var light = new GameObject("Lamp light").AddComponent<Light>();
            light.transform.SetParent(lamp, false);
            light.transform.localPosition = new Vector3(0.7f, 3.4f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.5f);
            light.range = 14f;
            light.intensity = 2.5f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            lamp.gameObject.AddComponent<LampAtNight>().Light = light;
        }

        /// <summary>Switches the lamp on at night, like the other night lights.</summary>
        sealed class LampAtNight : MonoBehaviour
        {
            public Light Light;

            void Update()
            {
                var cycle = DayNightCycle.Current;
                Light.enabled = cycle != null && cycle.HasLook && cycle.LookState.IsNight;
            }
        }

        // Pieces never get colliders, so nothing here can block a player or the truck.
        static Transform Piece(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color, float smoothness)
        {
            var piece = GameObject.CreatePrimitive(type);
            piece.name = name;
            Object.Destroy(piece.GetComponent<Collider>());
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            var renderer = piece.GetComponent<Renderer>();
            renderer.sharedMaterial = s_Material;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetFloat("_Smoothness", smoothness);
            renderer.SetPropertyBlock(block);
            return piece.transform;
        }
    }
}
