using System.Collections.Generic;
using CircusGame.Art;
using CircusGame.Character;
using CircusGame.DayNight;
using CircusGame.Night;
using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>
    /// The caravan that is the first back room (CH-14, LOT-7, #501). While the lot is being set up it hangs on the back of
    /// the truck; once the lot is done it stands unhitched west of the back room, and its rear doorway leads into the room
    /// where the crew blends and rolls (<see cref="CaravanLayout"/> puts the stations inside). Local only: every machine reads
    /// the synced <see cref="LotSetup"/> and the truck's transform, so nothing is sent. The walls, floor, steps and ceiling have
    /// colliders only while it stands parked.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CaravanView : MonoBehaviour
    {
        /// <summary>
        /// Where the caravan stands once it is unhitched (#476, #501): west of the back room, clear of the big top's canopy,
        /// with the rear doorway and its lamp facing east. The numbers are in the engine-free <see cref="CaravanInterior"/>.
        /// </summary>
        public static readonly Vector3 ParkedSpot = new Vector3(CaravanInterior.ParkedX, 0f, CaravanInterior.ParkedZ);

        const float k_ParkedYaw = CaravanInterior.ParkedYaw;

        /// <summary>True while the caravan stands unhitched at <see cref="ParkedSpot"/>, so its inside is the working room.</summary>
        public static bool IsParked { get; private set; }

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
            [CaravanPart.Inner] = new Color(0.62f, 0.48f, 0.34f), [CaravanPart.Glass] = k_Window, [CaravanPart.Lamp] = k_Lamplight,
        };

        static readonly Color k_Fallback = new Color(0.5f, 0.5f, 0.5f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Materials.Clear();
            IsParked = false;
        }

        Transform m_Root;
        GameObject m_Jacks;
        Material m_Glow;
        Light m_DoorLight;
        readonly List<Collider> m_Colliders = new List<Collider>();
        bool? m_Night;
        bool m_BuildFailed;

        void Update()
        {
            var network = LotSetupNetwork.Current;
            if (network == null || !network.IsOnline)
            {
                SetVisible(false);
                IsParked = false;
                return;
            }

            if (m_Root == null && !m_BuildFailed)
            {
                Build();
            }

            if (m_Root == null)
            {
                return;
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
                SetParked(false);
            }
            else
            {
                m_Root.SetPositionAndRotation(ParkedSpot, Quaternion.Euler(0f, k_ParkedYaw, 0f));
                SetParked(true);
            }
        }

        void SetParked(bool parked)
        {
            if (m_Jacks != null)
            {
                m_Jacks.SetActive(parked); // the stabiliser legs are only down once it stands unhitched
            }

            if (IsParked == parked)
            {
                return;
            }

            IsParked = parked;
            foreach (var c in m_Colliders)
            {
                c.enabled = parked; // solid walls only where it stands; hitched, it must not catch the truck or the crew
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
            if (m_DoorLight != null)
            {
                m_DoorLight.enabled = night;
            }

            if (m_Glow != null && m_Glow.HasProperty(k_BaseColor))
            {
                m_Glow.SetColor(k_BaseColor, night ? k_Lamplight : k_Window);
            }
        }

        void OnDestroy()
        {
            IsParked = false;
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
            // Never leave a half-built caravan (#491): a missing shader or a bad part is logged once and skipped.
            var root = new GameObject("Caravan").transform;
            try
            {
                BuildInto(root);
                m_Root = root;
            }
            catch (System.Exception e)
            {
                m_BuildFailed = true;
                Debug.LogError("CaravanView could not be built: " + e);
                Destroy(root.gameObject);
                m_Colliders.Clear();
            }
        }

        void BuildInto(Transform root)
        {
            var lit = new GameObject("Door light");
            m_DoorLight = lit.AddComponent<Light>();
            lit.transform.SetParent(root, false);
            lit.transform.localPosition = new Vector3(0f, 2.4f, -CaravanMeshes.HalfLength - 0.5f);
            m_DoorLight.type = LightType.Point;
            m_DoorLight.color = k_Lamplight;
            m_DoorLight.range = 8f;
            m_DoorLight.intensity = 1.6f;
            m_DoorLight.shadows = LightShadows.None;
            m_DoorLight.enabled = false;

            // Windows and the door lamp glow at night. URP/Unlit is not in a player build unless something references it, so fall back
            // to the vertex-shade shader the characters use, then to the plain lit material.
            var shader = MaterialGuard.UsableOrNull(Shader.Find("Universal Render Pipeline/Unlit")) ?? MaterialGuard.UsableOrNull(CharacterRig.VertexShadeShader);
            m_Glow = shader != null ? new Material(shader) { name = "Caravan glass" } : null;
            if (m_Glow != null && m_Glow.HasProperty(k_BaseColor))
            {
                m_Glow.SetColor(k_BaseColor, k_Window);
            }

            foreach (var pair in CaravanMeshes.Build())
            {
                var part = pair.Key;
                var data = pair.Value;
                var piece = new GameObject(part.ToString(), typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(root, false);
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

            BuildInterior(root);
        }

        // Colliders for the walls, floor, ceiling and rear steps, and the lights inside (#501). Off while hitched.
        void BuildInterior(Transform root)
        {
            const float t = CaravanMeshes.WallThick + CaravanMeshes.SkinThick;
            const float hw = CaravanMeshes.HalfWidth, hl = CaravanMeshes.HalfLength, floor = CaravanMeshes.FloorY, eave = CaravanMeshes.EaveY;
            const float door = CaravanMeshes.RearDoorHalf, doorTop = CaravanMeshes.RearDoorTop;
            var wallH = eave - floor;
            Solid(root, "Chassis", 0f, 0f, 0f, 2f * hw, floor, 2f * hl);
            Solid(root, "Floor", 0f, floor, 0f, 2f * hw, CaravanMeshes.FloorTop - floor, 2f * hl);
            Solid(root, "Wall -X", -(hw - t * 0.5f), floor, 0f, t, wallH, 2f * hl);
            Solid(root, "Wall +X", hw - t * 0.5f, floor, 0f, t, wallH, 2f * hl);
            Solid(root, "Wall front", 0f, floor, hl - t * 0.5f, 2f * hw, wallH, t);
            foreach (var sx in new[] { -1f, 1f })
            {
                Solid(root, "Rear pillar", sx * (door + (hw - door) * 0.5f), floor, -hl + t * 0.5f, hw - door, wallH, t);
            }

            Solid(root, "Rear header", 0f, doorTop, -hl + t * 0.5f, 2f * door, eave - doorTop, t);
            Solid(root, "Ceiling", 0f, eave - t, 0f, 2f * hw, t, 2f * hl);
            Solid(root, "Step 1", 0f, 0f, -hl - CaravanMeshes.RearStepDepth * 0.5f, 2f * door, 0.2f, CaravanMeshes.RearStepDepth);
            Solid(root, "Step 2", 0f, 0f, -hl - CaravanMeshes.RearStepDepth * 0.275f, 2f * door - 0.05f, 0.4f, CaravanMeshes.RearStepDepth * 0.55f);

            foreach (var z in new[] { -1.3f, 1.3f })
            {
                var lamp = new GameObject("Inside light").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = new Vector3(0f, eave - 0.45f, z);
                lamp.type = LightType.Point;
                lamp.color = k_Lamplight;
                lamp.range = 5f;
                lamp.intensity = 1.1f;
                lamp.shadows = LightShadows.None;
            }

            foreach (var c in m_Colliders)
            {
                c.enabled = false; // SetParked turns them on
            }
        }

        void Solid(Transform root, string name, float cx, float y0, float cz, float sx, float sy, float sz)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(cx, y0 + sy * 0.5f, cz);
            box.size = new Vector3(sx, sy, sz);
            m_Colliders.Add(box);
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
                material.SetColor(k_BaseColor, s_Colours.TryGetValue(part, out var colour) ? colour : k_Fallback);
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
