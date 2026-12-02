using CircusGame.DayNight;
using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>
    /// The caravan that is the first back room (CH-14, LOT-7). While the lot is being set up it hangs on the back of
    /// the truck; once the lot is done it stands unhitched in the back yard beside the back room, which stays the
    /// working room for now. Local only: every machine reads the synced <see cref="LotSetup"/> and the truck's
    /// transform, so nothing is sent. Grey-box primitives with no colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CaravanView : MonoBehaviour
    {
        /// <summary>
        /// Where the caravan stands once it is unhitched (#378): just outside the back room's east door (x 8, z 22.5 to 25),
        /// turned so its door and lamp face the gap, because the caravan stations are the strip inside that room.
        /// </summary>
        public static readonly Vector3 ParkedSpot = new Vector3(10f, 0f, 22.15f);

        const float k_ParkedYaw = 180f;

        const float k_HitchedBehind = 8f;
        const float k_Follow = 8f;

        static readonly Color k_Body = new Color(0.86f, 0.80f, 0.66f);
        static readonly Color k_Stripe = new Color(0.78f, 0.30f, 0.26f);
        static readonly Color k_Window = new Color(0.55f, 0.72f, 0.82f);
        static readonly Color k_Tyre = new Color(0.12f, 0.12f, 0.12f);
        static readonly Color k_Door = new Color(0.32f, 0.2f, 0.12f);
        static readonly Color k_Lamplight = new Color(1f, 0.78f, 0.45f);

        Transform m_Root;
        Material m_Material;
        Material m_Glow;
        Light m_DoorLight;
        bool? m_Night;

        void Update()
        {
            var network = LotSetupNetwork.Current;
            if (network == null || !network.IsOnline)
            {
                SetVisible(false);
                return;
            }

            if (m_Root == null)
            {
                Build();
            }

            SetVisible(true);
            UpdateNight();
            var truck = TruckController.Current;
            if (network.Setup.IsActive && truck != null)
            {
                var target = truck.transform.TransformPoint(new Vector3(0f, 0f, -k_HitchedBehind));
                target.y = 0f;
                var yaw = truck.transform.eulerAngles.y;
                // Snap when the truck is teleported (the drive into town) instead of gliding across the map.
                var far = (m_Root.position - target).sqrMagnitude > 400f;
                m_Root.SetPositionAndRotation(
                    far ? target : Vector3.Lerp(m_Root.position, target, Mathf.Clamp01(Time.deltaTime * k_Follow)),
                    Quaternion.Euler(0f, yaw, 0f));
            }
            else
            {
                m_Root.SetPositionAndRotation(ParkedSpot, Quaternion.Euler(0f, k_ParkedYaw, 0f));
            }
        }

        /// <summary>At night the windows glow and the door lamp burns, so the factory is easy to find (#374).</summary>
        void UpdateNight()
        {
            var cycle = DayNightCycle.Current;
            var night = cycle != null && cycle.HasLook && cycle.LookState.IsNight;
            if (m_Night == night)
            {
                return;
            }

            m_Night = night;
            m_DoorLight.enabled = night;
            if (m_Glow != null)
            {
                m_Glow.SetColor("_BaseColor", night ? k_Lamplight : k_Window);
            }
        }

        void OnDestroy()
        {
            if (m_Root != null)
            {
                Destroy(m_Root.gameObject);
            }

            if (m_Glow != null)
            {
                Destroy(m_Glow);
            }
        }

        void SetVisible(bool visible)
        {
            if (m_Root != null && m_Root.gameObject.activeSelf != visible)
            {
                m_Root.gameObject.SetActive(visible);
            }
        }

        void Build()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            m_Material = shader != null ? new Material(shader) : null;
            m_Root = new GameObject("Caravan").transform;
            Piece("Body", PrimitiveType.Cube, new Vector3(0f, 1.5f, 0f), new Vector3(2.4f, 2.2f, 5.2f), k_Body);
            Piece("Stripe", PrimitiveType.Cube, new Vector3(0f, 1.2f, 0f), new Vector3(2.44f, 0.3f, 5.24f), k_Stripe);
            Piece("Roof", PrimitiveType.Cube, new Vector3(0f, 2.7f, 0f), new Vector3(2.2f, 0.25f, 5f), k_Stripe);
            // Windows and the door lamp are unlit, so they glow at night instead of going dark with the yard.
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            m_Glow = unlit != null ? new Material(unlit) : null;
            Piece("Window", PrimitiveType.Cube, new Vector3(1.22f, 1.8f, 0.4f), new Vector3(0.05f, 0.7f, 1.2f), k_Window, null, m_Glow);
            Piece("Window", PrimitiveType.Cube, new Vector3(-1.22f, 1.8f, 0.4f), new Vector3(0.05f, 0.7f, 1.2f), k_Window, null, m_Glow);
            // The door faces east (local), which is the back room once parked, with a lamp over it.
            Piece("Door", PrimitiveType.Cube, new Vector3(1.22f, 1.4f, -1.6f), new Vector3(0.06f, 1.8f, 0.85f), k_Door);
            Piece("Door lamp", PrimitiveType.Sphere, new Vector3(1.32f, 2.45f, -1.6f), Vector3.one * 0.2f, k_Lamplight, null, m_Glow);
            m_DoorLight = new GameObject("Door light").AddComponent<Light>();
            m_DoorLight.transform.SetParent(m_Root, false);
            m_DoorLight.transform.localPosition = new Vector3(1.9f, 2.2f, -1.6f);
            m_DoorLight.type = LightType.Point;
            m_DoorLight.color = k_Lamplight;
            m_DoorLight.range = 8f;
            m_DoorLight.intensity = 1.6f;
            m_DoorLight.shadows = LightShadows.None;
            m_DoorLight.enabled = false;
            Piece("Drawbar", PrimitiveType.Cube, new Vector3(0f, 0.55f, 3.2f), new Vector3(0.15f, 0.15f, 1.4f), k_Tyre);
            Piece("Wheel", PrimitiveType.Cylinder, new Vector3(1.25f, 0.5f, -0.5f), new Vector3(1f, 0.12f, 1f), k_Tyre, Quaternion.Euler(0f, 0f, 90f));
            Piece("Wheel", PrimitiveType.Cylinder, new Vector3(-1.25f, 0.5f, -0.5f), new Vector3(1f, 0.12f, 1f), k_Tyre, Quaternion.Euler(0f, 0f, 90f));
        }

        void Piece(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Quaternion? rotation = null, Material material = null)
        {
            var piece = GameObject.CreatePrimitive(type);
            piece.name = name;
            Destroy(piece.GetComponent<Collider>());
            piece.transform.SetParent(m_Root, false);
            piece.transform.localPosition = position;
            piece.transform.localRotation = rotation ?? Quaternion.identity;
            piece.transform.localScale = scale;
            var renderer = piece.GetComponent<Renderer>();
            if ((material ?? m_Material) != null)
            {
                renderer.sharedMaterial = material ?? m_Material;
            }

            if (material != null)
            {
                return; // shared glow material: its colour switches with the night, so no per-piece block
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
        }
    }
}
