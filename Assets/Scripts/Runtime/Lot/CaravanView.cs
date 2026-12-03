using System.Collections.Generic;
using CircusGame.Character;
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

        static readonly Color k_Window = new Color(0.55f, 0.72f, 0.82f);
        static readonly Color k_Lamplight = new Color(1f, 0.78f, 0.45f);
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int k_Smoothness = Shader.PropertyToID("_Smoothness");

        // One shared vertex-shade material per part and colour (#453); the shapes are in the engine-free CaravanMeshes.
        static readonly Dictionary<CaravanPart, Material> s_Materials = new Dictionary<CaravanPart, Material>();

        static readonly Dictionary<CaravanPart, Color> s_Colours = new Dictionary<CaravanPart, Color>
        {
            [CaravanPart.Body] = new Color(0.66f, 0.24f, 0.18f), [CaravanPart.Trim] = new Color(0.86f, 0.78f, 0.55f),
            [CaravanPart.Roof] = new Color(0.62f, 0.6f, 0.52f), [CaravanPart.Rust] = new Color(0.4f, 0.22f, 0.12f),
            [CaravanPart.Wood] = new Color(0.42f, 0.28f, 0.17f), [CaravanPart.Metal] = new Color(0.28f, 0.28f, 0.3f),
            [CaravanPart.Tyre] = new Color(0.1f, 0.1f, 0.1f), [CaravanPart.Curtain] = new Color(0.75f, 0.5f, 0.25f),
            [CaravanPart.Jacks] = new Color(0.35f, 0.35f, 0.37f), [CaravanPart.PaintWhite] = new Color(0.9f, 0.88f, 0.8f),
            [CaravanPart.PaintRed] = new Color(0.75f, 0.15f, 0.12f), [CaravanPart.PaintBlue] = new Color(0.12f, 0.25f, 0.6f),
            [CaravanPart.PaintYellow] = new Color(0.92f, 0.75f, 0.2f), [CaravanPart.PaintPink] = new Color(0.88f, 0.5f, 0.55f),
            [CaravanPart.PaintBlack] = new Color(0.07f, 0.06f, 0.07f), [CaravanPart.PaintGrey] = new Color(0.68f, 0.68f, 0.66f),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Materials.Clear();
        }

        Transform m_Root;
        GameObject m_Jacks;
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
                m_Jacks.SetActive(false);
            }
            else
            {
                m_Root.SetPositionAndRotation(ParkedSpot, Quaternion.Euler(0f, k_ParkedYaw, 0f));
                m_Jacks.SetActive(true); // the stabiliser legs are only down once it stands unhitched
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
            m_Root = new GameObject("Caravan").transform;
            // Windows and the door lamp are unlit, so they glow at night instead of going dark with the yard.
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            m_Glow = unlit != null ? new Material(unlit) : null;
            foreach (var pair in CaravanMeshes.Build())
            {
                var part = pair.Key;
                var data = pair.Value;
                var piece = new GameObject(part.ToString(), typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(m_Root, false);
                piece.GetComponent<MeshFilter>().sharedMesh = CharacterMeshCache.Get("Caravan:" + part, () => data);
                var glows = part == CaravanPart.Glass || part == CaravanPart.Lamp;
                var material = glows && m_Glow != null ? m_Glow : MaterialFor(part);
                if (material != null)
                {
                    piece.GetComponent<MeshRenderer>().sharedMaterial = material;
                }

                if (part == CaravanPart.Jacks)
                {
                    m_Jacks = piece;
                }
            }

            m_DoorLight = new GameObject("Door light").AddComponent<Light>();
            m_DoorLight.transform.SetParent(m_Root, false);
            m_DoorLight.transform.localPosition = new Vector3(1.9f, 2.2f, -1.6f);
            m_DoorLight.type = LightType.Point;
            m_DoorLight.color = k_Lamplight;
            m_DoorLight.range = 8f;
            m_DoorLight.intensity = 1.6f;
            m_DoorLight.shadows = LightShadows.None;
            m_DoorLight.enabled = false;
        }

        static Material MaterialFor(CaravanPart part)
        {
            if (s_Materials.TryGetValue(part, out var material) && material != null)
            {
                return material;
            }

            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            var source = renderer != null ? renderer.sharedMaterial : null; // a bare primitive material has no URP shader in a player build
            if (source == null)
            {
                return null;
            }

            material = new Material(source) { name = "Caravan " + part };
            var shaded = CharacterRig.VertexShadeShader;
            if (shaded != null)
            {
                material.shader = shaded; // multiplies the mesh's vertex shade in: panels, grime, creases
            }

            if (material.HasProperty(k_BaseColor))
            {
                material.SetColor(k_BaseColor, s_Colours[part]);
            }

            if (material.HasProperty(k_Smoothness))
            {
                material.SetFloat(k_Smoothness, 0.1f);
            }

            s_Materials[part] = material;
            return material;
        }
    }
}
