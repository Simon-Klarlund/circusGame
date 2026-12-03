using System.Collections.Generic;
using CircusGame.Economy;
using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Draws the truck's bought cosmetics (#79) on every machine: paint (the body's paint plus trim bands), a hand-painted
    /// sign on both sides and string lights along the bed. It reads the crew's items, which the server already syncs to
    /// everyone, so there is no extra message. Looks only: no colliders, nothing for driving or the police.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckStyleView : MonoBehaviour
    {
        const float k_PollSeconds = 0.25f;

        static readonly int s_BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int s_EmissionColorId = Shader.PropertyToID("_EmissionColor");

        readonly List<Material> m_Materials = new List<Material>();
        TruckController m_Truck;
        Transform m_Root;
        Material m_BaseMaterial;
        TruckStyle m_Applied;
        bool m_HasApplied;
        float m_NextPoll;

        /// <summary>The style the crew has bought, worked out from the shop's items. Plain truck if there is no shop.</summary>
        public static TruckStyle CurrentStyle
        {
            get
            {
                var shop = PhoneShopNetwork.Current;
                return shop != null ? TruckStyle.Resolve(shop.Items) : TruckStyle.Default;
            }
        }

        public void Initialize(TruckController truck)
        {
            m_Truck = truck;
        }

        void Update()
        {
            if (m_Truck == null || Time.unscaledTime < m_NextPoll)
            {
                return;
            }

            m_NextPoll = Time.unscaledTime + k_PollSeconds;
            var style = CurrentStyle;
            if (m_HasApplied && style == m_Applied)
            {
                return;
            }

            Apply(style);
        }

        void OnDestroy()
        {
            ClearMaterials();
        }

        void Apply(TruckStyle style)
        {
            m_HasApplied = true;
            m_Applied = style;

            if (m_Root != null)
            {
                Destroy(m_Root.gameObject);
            }

            ClearMaterials();
            var body = transform.Find("Body");
            if (body == null)
            {
                return;
            }

            m_BaseMaterial = FindBaseMaterial(body);
            m_Root = new GameObject("Style").transform;
            m_Root.SetParent(transform, false);

            TruckStyleTuning.PaintColor(style.Paint, out var r, out var g, out var b);
            var paint = new Color(r, g, b);
            m_Truck.SetPaintOverride(style.Paint != TruckPaint.Original, paint);
            if (style.Paint != TruckPaint.Original)
            {
                BuildPaintBands(paint);
            }

            if (style.HasSign)
            {
                BuildSign();
            }

            if (style.HasLights)
            {
                BuildLights();
            }
        }

        // Thin bands on the outside of the bed and doors, so the new colour shows even when the model hides the body paint.
        void BuildPaintBands(Color paint)
        {
            var material = MakeMaterial(paint, false);
            for (var side = -1; side <= 1; side += 2)
            {
                Box("Paint Band Bed", new Vector3(side * 1.22f, 1.0f, -1.2f), new Vector3(0.05f, 0.22f, 5.6f), material);
                Box("Paint Band Cab", new Vector3(side * 1.22f, 0.95f, 3.1f), new Vector3(0.05f, 0.22f, 2.1f), material);
            }
        }

        // A cream board with the circus name and a blue stripe, a bit crooked like it was painted by hand.
        void BuildSign()
        {
            var board = MakeMaterial(new Color(0.93f, 0.86f, 0.68f), false);
            var blue = MakeMaterial(new Color(0.15f, 0.25f, 0.55f), false);
            for (var side = -1; side <= 1; side += 2)
            {
                var x = side * 1.24f;
                Box("Sign Board", new Vector3(x, 1.25f, -1.4f), new Vector3(0.04f, 0.5f, 2.0f), board, 3f * side);
                Box("Sign Stripe", new Vector3(x + side * 0.02f, 1.08f, -1.4f), new Vector3(0.03f, 0.08f, 1.8f), blue, 3f * side);
                BuildSignLettering(side, x);
            }
        }

        // The crew's circus name between two stars, a generated mesh (#450) that sits on the board and tilts with it.
        void BuildSignLettering(int side, float x)
        {
            var material = CircusGame.Art.GeneratedMeshes.Shaded(m_BaseMaterial, Color.white, "Vehicle vertex shade");
            if (material == null)
            {
                return;
            }

            var mesh = CircusGame.Art.GeneratedMeshes.Get($"truck sign {side}", () => CircusGame.Art.TruckMeshes.CircusSign(side));
            var lettering = CircusGame.Art.GeneratedMeshes.Part("Sign Lettering", m_Root, mesh, material, false).transform;
            lettering.localPosition = new Vector3(x, 1.25f, -1.4f);
            lettering.localRotation = Quaternion.Euler(0f, 3f * side, 0f);
        }

        // Small warm bulbs along the top of both bed sides and the front of the bed, glowing so they read at night.
        void BuildLights()
        {
            var bulb = MakeMaterial(new Color(1f, 0.82f, 0.4f), true);
            const int perSide = 9;
            for (var i = 0; i < perSide; i++)
            {
                var z = Mathf.Lerp(-3.8f, 1.4f, i / (float)(perSide - 1));
                var dip = Mathf.Sin(i * Mathf.PI / (perSide - 1)) * -0.08f;
                Bulb(new Vector3(-1.15f, 1.55f + dip, z), bulb);
                Bulb(new Vector3(1.15f, 1.55f + dip, z), bulb);
            }

            for (var i = 1; i < 4; i++)
            {
                Bulb(new Vector3(Mathf.Lerp(-1.15f, 1.15f, i / 4f), 1.55f, 1.5f), bulb);
            }
        }

        void Bulb(Vector3 position, Material material)
        {
            Box("Bulb", position, new Vector3(0.12f, 0.12f, 0.12f), material);
        }

        Transform Box(string name, Vector3 localPosition, Vector3 size, Material material, float yaw = 0f)
        {
            var box = CircusGame.Show.GreyboxShapes.Part(PrimitiveType.Cube, name, m_Root, localPosition, size, material).transform;
            box.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return box;
        }

        Material MakeMaterial(Color color, bool glow)
        {
            if (m_BaseMaterial == null)
            {
                return null;
            }

            var material = new Material(m_BaseMaterial) { name = "Truck style (instance)" };
            if (material.HasProperty(s_BaseColorId))
            {
                material.SetColor(s_BaseColorId, color);
            }
            else
            {
                material.color = color;
            }

            if (glow && material.HasProperty(s_EmissionColorId))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor(s_EmissionColorId, color * 1.6f);
            }

            m_Materials.Add(material);
            return material;
        }

        // The grey-box body uses a URP Lit material; borrow it so the cosmetics render with the same shader.
        static Material FindBaseMaterial(Transform body)
        {
            // The driver seat keeps the plain grey-box material (TruckSkin only retextures other parts).
            var seat = body.Find("Driver Seat");
            if (seat != null && seat.TryGetComponent<Renderer>(out var seatRenderer) && seatRenderer.sharedMaterial != null)
            {
                return seatRenderer.sharedMaterial;
            }

            foreach (var renderer in body.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterial != null)
                {
                    return renderer.sharedMaterial;
                }
            }

            return null;
        }

        void ClearMaterials()
        {
            foreach (var material in m_Materials)
            {
                if (material != null)
                {
                    Destroy(material);
                }
            }

            m_Materials.Clear();
        }
    }
}
