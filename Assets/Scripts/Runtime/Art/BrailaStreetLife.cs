using CircusGame.DayNight;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// The street between the yard fence and the houses (POL-24/25, "the lot sits in a living town"): a cobbled road ring
    /// with kerbs, lamp posts whose bulbs glow (and a few real lights) at dusk, bunting strung between them, market
    /// stalls with striped awnings, shop signs, barrels and a bench. Pure decoration with no colliders, built from tinted
    /// grey-box primitives in the style lock's palette; a fixed seed makes it identical on every machine.
    /// </summary>
    public sealed partial class BrailaStreetLife : MonoBehaviour
    {
        const float k_StreetCentre = 33.5f;
        const float k_StreetHalfWidth = 2.6f;
        const float k_LampSpacing = 20f;
        const int k_Seed = 2024;

        static readonly Color k_Cobble = new Color(0.42f, 0.38f, 0.34f);
        static readonly Color k_Kerb = new Color(0.62f, 0.58f, 0.52f);
        static readonly Color k_Metal = new Color(0.20f, 0.20f, 0.22f);
        static readonly Color k_Wood = new Color(0.50f, 0.36f, 0.24f);
        static readonly Color k_Red = new Color(0.70f, 0.15f, 0.13f);
        static readonly Color k_Cream = new Color(0.93f, 0.86f, 0.72f);
        static readonly Color k_Gold = new Color(0.95f, 0.72f, 0.22f);
        static readonly Color k_Blue = new Color(0.30f, 0.45f, 0.58f);
        static readonly Color k_Bulb = new Color(1f, 0.82f, 0.55f);

        static readonly string[] k_ShopNames = { "FARMACIE", "PANIFICATIE", "CRAMA", "FRIZERIE", "MACELARIE", "CEASORNICAR" };

        readonly System.Collections.Generic.List<Light> m_NightLights = new System.Collections.Generic.List<Light>();
        Material m_Base;
        Material m_BulbMaterial;
        bool? m_Night;

        public void Initialize()
        {
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            m_Base = renderer != null ? renderer.sharedMaterial : null;
            if (m_Base == null)
            {
                return;
            }

            var bulb = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            m_BulbMaterial = bulb != null ? new Material(bulb) { name = "Street bulb", color = k_Bulb * 1.8f } : null;

            var random = new System.Random(k_Seed);
            var root = new GameObject("Braila street life").transform;
            root.SetParent(transform, false);

            for (var side = 0; side < 4; side++)
            {
                var ring = new GameObject("Street side " + side).transform;
                ring.SetParent(root, false);
                ring.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                BuildSide(ring, random, side);
                ClearGateLane(ring);
                ClearBigTopBunting(ring);
            }

            SetNight(false);
        }

        // The road in crosses the south street through the lot's gate (CH-4c), and north and east of the lot the town's own
        // streets (#405) replace the ring, whose houses BrailaBackdrop no longer builds there.
        static void ClearGateLane(Transform ring)
        {
            var doomed = new System.Collections.Generic.List<GameObject>();
            foreach (Transform child in ring)
            {
                var position = ring.localRotation * child.localPosition;
                if (World.GreyboxLevel.InGateLane(position, 1f) || World.BrailaTownLayout.IsWalkable(position.x, position.z))
                {
                    doomed.Add(child.gameObject);
                }
            }

            doomed.ForEach(Destroy);
        }

        // #370: bunting is strung lamp to lamp, so a span must never pass through the big top's volume (canvas radius 14.4 plus a margin).
        static void ClearBigTopBunting(Transform ring)
        {
            var centre = new Vector2(ShowArena.RingCenter.x, ShowArena.RingCenter.z);
            var doomed = new System.Collections.Generic.List<GameObject>();
            foreach (Transform child in ring)
            {
                if (child.name != "Pennant" && child.name != "String")
                {
                    continue;
                }

                var world = ring.localRotation * child.localPosition;
                var half = child.name == "String" ? child.localScale.x * 0.5f : 0f;
                // A string's centre can be outside while its end is inside: test the nearest point along the span (it runs along local X).
                var along = ring.localRotation * Vector3.right;
                var nearest = Mathf.Clamp(Vector2.Dot(centre - new Vector2(world.x, world.z), new Vector2(along.x, along.z)), -half, half);
                var point = new Vector2(world.x + along.x * nearest, world.z + along.z * nearest);
                if ((point - centre).magnitude < 15.5f)
                {
                    doomed.Add(child.gameObject);
                }
            }

            doomed.ForEach(Destroy);
        }

        void Update()
        {
            var cycle = DayNightCycle.Current;
            SetNight(cycle != null && cycle.HasLook && cycle.LookState.IsNight);
        }

        void SetNight(bool night)
        {
            if (m_Night == night)
            {
                return;
            }

            m_Night = night;
            foreach (var light in m_NightLights)
            {
                if (light != null)
                {
                    light.enabled = night;
                }
            }
        }

        // Each side is built in its own local space: the street runs along local X at local z = -distance, and the
        // yard is towards local +Z, so everything faces +Z and labels are turned 180 degrees to read from the yard.
        void BuildSide(Transform side, System.Random random, int index)
        {
            const float length = 130f;
            Box(side, "Cobbles", new Vector3(0f, 0.02f, -k_StreetCentre), new Vector3(length, 0.04f, k_StreetHalfWidth * 2f), k_Cobble);
            Box(side, "Kerb", new Vector3(0f, 0.08f, -k_StreetCentre + k_StreetHalfWidth + 0.15f), new Vector3(length, 0.16f, 0.3f), k_Kerb);
            Box(side, "Kerb", new Vector3(0f, 0.08f, -k_StreetCentre - k_StreetHalfWidth - 0.15f), new Vector3(length, 0.16f, 0.3f), k_Kerb);
            // A dashed centre line of worn paint.
            for (var x = -length * 0.5f + 4f; x < length * 0.5f; x += 8f)
            {
                Box(side, "Dash", new Vector3(x, 0.045f, -k_StreetCentre), new Vector3(3f, 0.02f, 0.18f), k_Cream * 0.8f);
            }

            // Lamp posts along the yard-side kerb, with bunting strung from one to the next.
            var lampZ = -k_StreetCentre + k_StreetHalfWidth - 0.1f;
            var lamps = 0;
            for (var x = -length * 0.5f + 10f; x <= length * 0.5f - 10f; x += k_LampSpacing)
            {
                Lamp(side, new Vector3(x, 0f, lampZ), lamps % 2 == 0);
                if (x + k_LampSpacing <= length * 0.5f - 10f)
                {
                    Bunting(side, new Vector3(x, 5.2f, lampZ), new Vector3(x + k_LampSpacing, 5.2f, lampZ), random);
                }

                lamps++;
            }

            // Market stalls and shop signs on the house side of the street.
            var stallZ = -k_StreetCentre - 1.0f;
            var name = index;
            for (var x = -length * 0.5f + 18f; x < length * 0.5f - 14f; x += 26f + (float)random.NextDouble() * 6f)
            {
                if (random.NextDouble() < 0.6)
                {
                    Stall(side, new Vector3(x, 0f, stallZ), random);
                }
                else
                {
                    ShopSign(side, new Vector3(x, 0f, stallZ - 0.9f), k_ShopNames[(name++) % k_ShopNames.Length], random);
                }
            }

            Bench(side, new Vector3(-20f + index * 7f, 0f, -k_StreetCentre + 1.3f));
            StreetDetails(side, random, index, length);
        }

        void Lamp(Transform parent, Vector3 position, bool withLight)
        {
            var lamp = Group(parent, "Street lamp", position);
            Shape(PrimitiveType.Cylinder, lamp, "Pole", new Vector3(0f, 2.6f, 0f), new Vector3(0.16f, 2.6f, 0.16f), k_Metal);
            Box(lamp, "Arm", new Vector3(0f, 5.2f, 0.4f), new Vector3(0.1f, 0.1f, 0.9f), k_Metal);
            Box(lamp, "Shade", new Vector3(0f, 5.3f, 0.85f), new Vector3(0.5f, 0.12f, 0.5f), k_Metal);
            var glass = Shape(PrimitiveType.Sphere, lamp, "Bulb", new Vector3(0f, 5.1f, 0.85f), Vector3.one * 0.34f, k_Bulb);
            if (m_BulbMaterial != null)
            {
                glass.GetComponent<Renderer>().sharedMaterial = m_BulbMaterial;
            }

            if (withLight)
            {
                var light = new GameObject("Lamp light").AddComponent<Light>();
                light.transform.SetParent(lamp, false);
                light.transform.localPosition = new Vector3(0f, 5f, 0.85f);
                light.type = LightType.Point;
                light.color = new Color(1f, 0.78f, 0.5f);
                light.range = 16f;
                light.intensity = 2.2f;
                light.shadows = LightShadows.None;
                light.enabled = false;
                m_NightLights.Add(light);
            }
        }

        void Bunting(Transform parent, Vector3 from, Vector3 to, System.Random random)
        {
            var colors = new[] { k_Red, k_Cream, k_Gold, k_Blue };
            const int flags = 11;
            for (var i = 1; i < flags; i++)
            {
                var t = i / (float)flags;
                var sag = Mathf.Sin(t * Mathf.PI) * 0.9f;
                var position = Vector3.Lerp(from, to, t) + Vector3.down * sag;
                var flag = Box(parent, "Pennant", position + Vector3.down * 0.18f, new Vector3(0.38f, 0.38f, 0.04f), colors[(i + random.Next(2)) % colors.Length]);
                flag.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            var wire = Box(parent, "String", (from + to) * 0.5f + Vector3.down * 0.45f, new Vector3(Vector3.Distance(from, to), 0.03f, 0.03f), k_Metal);
            wire.localScale = new Vector3(Vector3.Distance(from, to), 0.03f, 0.03f);
        }

        void Stall(Transform parent, Vector3 position, System.Random random)
        {
            var stall = Group(parent, "Market stall", position);
            Box(stall, "Counter", new Vector3(0f, 0.55f, 0f), new Vector3(3.2f, 1.1f, 1.2f), k_Wood);
            foreach (var px in new[] { -1.5f, 1.5f })
            {
                Box(stall, "Post", new Vector3(px, 1.35f, 0.5f), new Vector3(0.1f, 2.7f, 0.1f), k_Wood * 0.8f);
                Box(stall, "Post", new Vector3(px, 1.35f, -0.5f), new Vector3(0.1f, 2.7f, 0.1f), k_Wood * 0.8f);
            }

            // Striped awning, tilted towards the yard.
            for (var i = 0; i < 6; i++)
            {
                var stripe = Box(stall, "Awning", new Vector3(-1.4f + i * 0.56f, 2.75f, 0.1f), new Vector3(0.56f, 0.08f, 1.9f), i % 2 == 0 ? k_Red : k_Cream);
                stripe.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            }

            // Goods: crates of apples/lemons and a basket.
            var goods = new[] { k_Red, k_Gold, new Color(0.45f, 0.62f, 0.30f) };
            for (var i = 0; i < 4; i++)
            {
                Box(stall, "Goods", new Vector3(-1.2f + i * 0.8f, 1.2f, 0.05f), new Vector3(0.55f, 0.25f, 0.5f), goods[random.Next(goods.Length)]);
            }

            Shape(PrimitiveType.Cylinder, stall, "Barrel", new Vector3(2.2f, 0.45f, 0.2f), new Vector3(0.7f, 0.45f, 0.7f), k_Wood * 0.7f);
            CashModels.BuildCashTin(Group(stall, "Cash tin", new Vector3(1.1f, 1.1f, 0.3f)), m_Base);
        }

        void ShopSign(Transform parent, Vector3 position, string text, System.Random random)
        {
            var sign = Group(parent, text, position);
            var board = random.NextDouble() < 0.5 ? k_Blue : k_Red;
            Box(sign, "Post", new Vector3(0f, 1.6f, 0f), new Vector3(0.14f, 3.2f, 0.14f), k_Metal);
            Box(sign, "Board", new Vector3(0f, 3.1f, 0f), new Vector3(2.8f, 0.8f, 0.1f), board);
            Box(sign, "Trim", new Vector3(0f, 3.1f, 0.06f), new Vector3(2.9f, 0.9f, 0.04f), k_Cream);
            Box(sign, "Face", new Vector3(0f, 3.1f, 0.09f), new Vector3(2.6f, 0.65f, 0.03f), board);
            var label = ShowArena.Label(sign.gameObject, text, new Vector3(0f, 3.1f, 0.12f), 0.045f, Quaternion.Euler(0f, 180f, 0f));
            label.color = k_Cream;
            Shape(PrimitiveType.Cylinder, sign, "Barrel", new Vector3(1.4f, 0.45f, 0.1f), new Vector3(0.7f, 0.45f, 0.7f), k_Wood * 0.7f);
        }

        void Bench(Transform parent, Vector3 position)
        {
            var bench = Group(parent, "Bench", position);
            Box(bench, "Seat", new Vector3(0f, 0.5f, 0f), new Vector3(1.8f, 0.1f, 0.5f), k_Wood);
            Box(bench, "Back", new Vector3(0f, 0.9f, -0.22f), new Vector3(1.8f, 0.45f, 0.08f), k_Wood);
            Box(bench, "Leg", new Vector3(-0.8f, 0.25f, 0f), new Vector3(0.1f, 0.5f, 0.4f), k_Metal);
            Box(bench, "Leg", new Vector3(0.8f, 0.25f, 0f), new Vector3(0.1f, 0.5f, 0.4f), k_Metal);
        }

        Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Color color) =>
            Shape(PrimitiveType.Cube, parent, name, position, size, color);

        Transform Shape(PrimitiveType type, Transform parent, string name, Vector3 position, Vector3 size, Color color)
        {
            var material = GreyboxShapes.Tinted(m_Base, color, "Street " + ColorUtility.ToHtmlStringRGB(color));
            return GreyboxShapes.Part(type, name, parent, position, size, material).transform;
        }
    }
}
