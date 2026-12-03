using CircusGame.Player;
using CircusGame.Show;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Character
{
    /// <summary>
    /// First-person hands for the local player (#69): two big low-poly hands (the avatar's hand mesh) with short sleeves at the bottom
    /// of the view. They take the skin colour from the local look, sickness included (so yellow fingers show where
    /// players look most), and the sleeve colour from the costume. They sway gently while walking and dip a little
    /// when jumping. Purely local and visual: nothing is synced, and other players keep seeing the full avatar.
    /// The numbers here are the art direction's starting point.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstPersonHands : MonoBehaviour
    {
        // Positions are in camera space: x right, y up, z forward. Kept close so they fit inside the near plane's view.
        static readonly Vector3 k_LeftHome = new Vector3(-0.26f, -0.27f, 0.48f);
        static readonly Vector3 k_RightHome = new Vector3(0.26f, -0.27f, 0.48f);
        static readonly Vector3 k_SleeveScale = new Vector3(0.075f, 0.09f, 0.075f);
        // The hands grip the truck's own steering wheel (TruckBody), a little above the rim so they never sink into it.
        static readonly Vector3 k_GripLift = new Vector3(0f, 0.03f, 0f);
        const float k_WheelGrip = CircusGame.Art.CabInteriorMeshes.WheelRadius - 0.01f; // on the cab's thin rim (#452)
        static readonly Color k_EverydaySleeve = new Color(0.36f, 0.27f, 0.2f);

        const float k_BobSpeed = 9f;
        const float k_BobHeight = 0.012f;
        const float k_BobSide = 0.008f;
        const float k_WalkSpeedForFullBob = 4f;
        const float k_AirDip = 0.03f;
        const float k_Smoothing = 10f;

        Transform m_Root;
        Transform m_Left;
        Transform m_Right;
        Material m_Skin;
        Material m_Sleeve;
        FirstPersonPlayer m_Player;
        Vector3 m_LastPosition;
        float m_BobPhase;
        float m_BobWeight;
        float m_AirOffset;
        float m_Smoke;
        float m_Wheel;
        float m_Seated;
        Transform m_LeftSleeve;
        Transform m_RightSleeve;
        float m_Reach;
        float m_Steer;
        Color m_SkinColor;
        Color m_SleeveColor;

        /// <summary>The hands in the running scene, or null.</summary>
        public static FirstPersonHands Current { get; private set; }

        /// <summary>
        /// Other systems that put something big in front of the camera (a held pack, a cutscene) can hide the hands
        /// for a moment by setting this every frame or toggling it. Reset when the scene reloads.
        /// </summary>
        public bool Hidden { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }

            if (m_Root != null)
            {
                Destroy(m_Root.gameObject);
            }

            if (m_Skin != null)
            {
                Destroy(m_Skin);
            }

            if (m_Sleeve != null)
            {
                Destroy(m_Sleeve);
            }
        }

        void LateUpdate()
        {
            var player = FirstPersonPlayer.Local;
            var camera = player != null ? player.ViewCamera : null;

            // Only while the camera really sits in the local player's head: cutscenes and replays move it away.
            var visible = !Hidden && !CircusGame.UI.UiMenus.LobbyOpen && camera != null && camera.isActiveAndEnabled && camera.transform.IsChildOf(player.transform);
            if (!visible)
            {
                if (m_Root != null && m_Root.gameObject.activeSelf)
                {
                    m_Root.gameObject.SetActive(false);
                }

                m_Player = null;
                return;
            }

            EnsureBuilt();
            if (m_Root.parent != camera.transform)
            {
                m_Root.SetParent(camera.transform, false);
            }

            if (!m_Root.gameObject.activeSelf)
            {
                m_Root.gameObject.SetActive(true);
            }

            if (m_Player != player)
            {
                m_Player = player;
                m_LastPosition = player.transform.position;
            }

            UpdateColors();
            UpdateSway(player);
        }

        void UpdateSway(FirstPersonPlayer player)
        {
            var deltaTime = Time.deltaTime;
            var position = player.transform.position;
            var moved = position - m_LastPosition;
            m_LastPosition = position;
            moved.y = 0f;
            var speed = deltaTime > 0f ? moved.magnitude / deltaTime : 0f;

            var blend = 1f - Mathf.Exp(-k_Smoothing * deltaTime);
            var grounded = player.IsGrounded;
            var targetWeight = grounded ? Mathf.Clamp01(speed / k_WalkSpeedForFullBob) : 0f;
            m_BobWeight = Mathf.Lerp(m_BobWeight, targetWeight, blend);
            m_AirOffset = Mathf.Lerp(m_AirOffset, grounded ? 0f : k_AirDip, blend);
            m_BobPhase = (m_BobPhase + deltaTime * k_BobSpeed * Mathf.Max(0.3f, m_BobWeight)) % (Mathf.PI * 2f);

            var up = Mathf.Abs(Mathf.Sin(m_BobPhase)) * k_BobHeight * m_BobWeight;
            var side = Mathf.Cos(m_BobPhase) * k_BobSide * m_BobWeight;

            // The hands swing against each other, like arms when walking.
            m_Left.localPosition = k_LeftHome + new Vector3(side, up - m_AirOffset, 0f);
            m_Right.localPosition = k_RightHome + new Vector3(side, -up - m_AirOffset + k_BobHeight * m_BobWeight, 0f);
            ApplyActions(player, deltaTime);
        }

        /// <summary>
        /// Hand animations on top of the walk sway: the right hand lifts a cigarette to the mouth while inhaling, both hands
        /// grip the wheel while seated (turning with A/D) and the right hand reaches out when E is tapped.
        /// </summary>
        void ApplyActions(FirstPersonPlayer player, float deltaTime)
        {
            var blend = 1f - Mathf.Exp(-12f * deltaTime);
            var participant = ShowParticipant.Local;
            var smoking = participant != null && participant.InhaleProgress > 0f;
            m_Smoke = Mathf.Lerp(m_Smoke, smoking ? 1f : 0f, blend);
            // Only the driver holds the wheel (#352); passengers and bed riders keep their hands resting low with short sleeves.
            var truck = CircusGame.Vehicles.TruckController.Current;
            var driving = player.IsSeated && truck != null && truck.IsDriver(player.OwnerClientId);
            m_Wheel = Mathf.Lerp(m_Wheel, driving ? 1f : 0f, blend);
            m_Seated = Mathf.Lerp(m_Seated, player.IsSeated ? 1f : 0f, blend);
            var sleeveLength = Mathf.Lerp(1f, 0.25f, m_Seated);
            m_LeftSleeve.localScale = m_RightSleeve.localScale = new Vector3(k_SleeveScale.x, k_SleeveScale.y * sleeveLength, k_SleeveScale.z);

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                m_Reach = 1f;
            }

            m_Reach = Mathf.MoveTowards(m_Reach, 0f, deltaTime * 4f);
            var steer = keyboard != null ? (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f) : 0f;
            m_Steer = Mathf.Lerp(m_Steer, steer, blend);

            // A quick out-and-back arc for the reach.
            var reach = Mathf.Sin(m_Reach * Mathf.PI);
            m_Right.localPosition += new Vector3(-0.05f, 0.1f, 0.06f) * reach;

            // Cigarette to the lips: up, in towards the centre and tipped back.
            m_Right.localPosition += new Vector3(-0.12f, 0.2f, -0.05f) * m_Smoke;

            // Hands on the rim of the truck's wheel, which turns with the steering on the driver's own screen only.
            var wheel = truck != null ? truck.SteeringWheel : null;
            if (wheel == null)
            {
                return;
            }

            if (driving)
            {
                wheel.localRotation = CircusGame.Vehicles.TruckBody.SteeringWheelTilt * Quaternion.Euler(0f, m_Steer * 35f, 0f);
            }

            m_Left.localPosition = Vector3.Lerp(m_Left.localPosition, m_Root.InverseTransformPoint(wheel.TransformPoint(new Vector3(-k_WheelGrip, 0f, 0f) + k_GripLift)), m_Wheel);
            m_Right.localPosition = Vector3.Lerp(m_Right.localPosition, m_Root.InverseTransformPoint(wheel.TransformPoint(new Vector3(k_WheelGrip, 0f, 0f) + k_GripLift)), m_Wheel);
        }

        void UpdateColors()
        {
            var network = CharacterAppearanceNetwork.Current;
            var appearance = network != null ? network.LocalAppearance : CharacterAppearance.Default;
            var manager = NetworkManager.Singleton;
            var sickness = network != null && manager != null && manager.IsListening
                ? network.GetSickness(manager.LocalClientId)
                : SicknessState.Healthy;
            var look = CharacterLook.Resolve(appearance, sickness);
            var sleeve = look.Costume == Costume.Everyday ? k_EverydaySleeve : look.CostumeColor;

            // The hands take the nicotine stain (GF-1..) on top of the skin colour.
            if (look.HandSkin != m_SkinColor)
            {
                m_SkinColor = look.HandSkin;
                SetColor(m_Skin, m_SkinColor);
            }

            if (sleeve != m_SleeveColor)
            {
                m_SleeveColor = sleeve;
                SetColor(m_Sleeve, m_SleeveColor);
            }
        }

        void EnsureBuilt()
        {
            if (m_Root != null)
            {
                return;
            }

            m_Skin = CreateMaterial("Skin");
            m_Sleeve = CreateMaterial("Sleeve");
            m_SkinColor = Color.clear;
            m_SleeveColor = Color.clear;

            m_Root = new GameObject("First Person Hands").transform;
            m_Left = BuildHand("Left Hand", -1f);
            m_Right = BuildHand("Right Hand", 1f);
            m_LeftSleeve = m_Left.Find("Sleeve");
            m_RightSleeve = m_Right.Find("Sleeve");
        }

        Transform BuildHand(string name, float side)
        {
            var hand = new GameObject(name).transform;
            hand.SetParent(m_Root, false);
            hand.localPosition = side < 0f ? k_LeftHome : k_RightHome;

            // Slightly turned in and tipped forward, as if resting ready to grab something.
            hand.localRotation = Quaternion.Euler(18f, -12f * side, 8f * side);

            // The same big low-poly hand as the avatar's (BodyMeshes.Hand: fingers down -Y, thumb forward), turned so the fingers
            // point away from the camera with the thumb up.
            var mesh = Part(hand, "Hand", PrimitiveType.Cube, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f), Vector3.one, m_Skin);
            mesh.GetComponent<MeshFilter>().sharedMesh = CharacterMeshCache.Hand(side);
            Part(hand, "Sleeve", PrimitiveType.Cylinder, new Vector3(0f, -0.005f, -0.1f), Quaternion.Euler(90f, 0f, 0f),
                k_SleeveScale, m_Sleeve);
            return hand;
        }

        static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 position, Quaternion rotation, Vector3 scale,
            Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            var soft = CharacterMeshCache.Primitive(type);
            if (soft != null)
            {
                part.GetComponent<MeshFilter>().sharedMesh = soft;
            }

            part.name = name;
            var collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                // The hands must never block the interact raycasts or push the player.
                Destroy(collider);
            }

            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = rotation;
            part.transform.localScale = scale;

            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part;
        }

        static Material CreateMaterial(string name)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            var material = new Material(shader) { name = $"First Person {name} (instance)" };
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.25f);
            }

            return material;
        }

        static void SetColor(Material material, Color color)
        {
            if (material == null)
            {
                return;
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
        }
    }
}
