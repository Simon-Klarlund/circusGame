using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Dresses the grey-box truck (built by <c>TruckBody</c>) with the Kenney cab-over flatbed model: a dusty cab up
    /// front, the grey-box bed kept as a wooden deck with plank sides, and an extra pair of rear wheels under it.
    /// Only renderers change. Every collider, seat anchor and the hollow cab interior (dashboard, seat, steering wheel)
    /// stay exactly as <c>TruckLayout</c> expects, so driving and riding work as before.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckSkin : MonoBehaviour
    {
        /// <summary>The model's height, matching the grey-box cab roof (m).</summary>
        public const float ModelHeight = 2.45f;

        /// <summary>Where the front bumper ends, just ahead of the grey-box cab front (z = 4.15).</summary>
        public const float FrontZ = 4.2f;

        const float k_RearWheelZ = -2.9f;
        const float k_RearWheelX = 1.05f;
        const float k_WheelDiameter = 1.05f;

        static readonly Color k_Grime = new Color(0.92f, 0.80f, 0.66f);
        static readonly Color k_Deck = new Color(0.95f, 0.88f, 0.78f);
        static readonly Color k_Panel = new Color(0.75f, 0.55f, 0.42f);

        // The parts the model replaces. The cab's roof, pillars and windscreen frame stay: they sit just inside the model and
        // are what the driver sees, since the model's faces only render from outside.
        static readonly string[] k_Hidden =
        {
            "Wheel Front Left", "Wheel Front Right", "Wheel Rear Left", "Wheel Rear Right",
        };

        bool m_Dressed;

        /// <summary>True once the model is in place (false if the art or the grey-box body was missing).</summary>
        public bool Dressed => m_Dressed;

        void Start()
        {
            Dress(ArtLibrary.Load());
        }

        /// <summary>Applies the look. Safe to call again; it only dresses once.</summary>
        public void Dress(ArtLibrary art)
        {
            var body = transform.Find("Body");
            if (m_Dressed || art == null || body == null)
            {
                return;
            }

            m_Dressed = true;

            foreach (var part in k_Hidden)
            {
                var child = body.Find(part);
                if (child != null && child.TryGetComponent<Renderer>(out var renderer))
                {
                    renderer.enabled = false;
                }
            }

            // The bed is now a wooden deck on a rusty frame; the interior panels get painted metal.
            SurfaceSkin.ApplyByName(body, "Bed", art.WeatheredPlanks, k_Deck, 1.2f);
            SurfaceSkin.ApplyByName(body, "Side", art.WeatheredPlanks, k_Deck, 1.2f);
            SurfaceSkin.ApplyByName(body, "Tailgate", art.WeatheredPlanks, k_Deck, 1.2f);
            SurfaceSkin.ApplyByName(body, "Chassis", art.RustyMetal, Color.white, 1.5f, 0.25f);
            SurfaceSkin.ApplyByName(body, "Cab ", art.RustyPaint, k_Panel, 1f, 0.2f);
            SurfaceSkin.ApplyByName(body, "Dashboard", art.RustyPaint, k_Panel, 0.8f, 0.2f);

            // The generated Carpatica model (#450) replaces the imported one; the imported model is only the fallback if there is no material.
            if (TruckModel.Build(body, GetComponent<TruckController>()))
            {
                return;
            }

            var model = ModelPlacer.Place(art.Truck, body, "Truck model", Vector3.zero, 0f, ModelHeight, out var size);
            if (model != null)
            {
                model.transform.localPosition = new Vector3(0f, 0f, FrontZ - size.z * 0.5f);
                ModelPlacer.Tint(model, k_Grime, 0.2f);
            }

            for (var side = -1; side <= 1; side += 2)
            {
                var wheel = ModelPlacer.Place(art.TruckWheel, body, side < 0 ? "Wheel Rear 2 Left" : "Wheel Rear 2 Right",
                    new Vector3(side * k_RearWheelX, 0f, k_RearWheelZ), 0f, k_WheelDiameter);
                ModelPlacer.Tint(wheel, k_Grime, 0.2f);
            }
        }
    }
}
