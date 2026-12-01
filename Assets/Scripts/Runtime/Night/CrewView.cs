using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Intro;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Shows the crew (#33) as coloured capsules with faces (GFX-17): resting at the bunks along the west wall, standing at their post, or
    /// walking a step behind the player they follow. Each capsule carries the crew member's
    /// <see cref="FactoryTargetMarker"/>, so players call, dismiss and take them off a post with the interact key.
    /// Purely visual and local; where each one is comes from the factory state <see cref="BackRoomNetwork"/> syncs.
    /// Crew teleport between places instead of walking, which is good enough for the grey box. Tired crew droop and
    /// sleeping crew slump over their station (#34).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrewView : MonoBehaviour
    {
        static readonly Vector3 k_CapsuleScale = new Vector3(0.55f, 0.9f, 0.55f);
        static readonly Vector3 k_FollowOffset = new Vector3(-0.7f, 0f, -1.4f);
        // At the west end of the blending table, facing the bowl, not between the bowl and the players: standing in
        // front of it made E on the bowl hit the crew member and call them off their post (QA #6).
        static readonly Vector3 k_BowlSpot = new Vector3(-6.5f, 0f, 20.65f);
        const float k_BowlYaw = 90f;
        static readonly Vector3 k_MachineSpot = new Vector3(-1.2f, 0f, 22.1f);
        static readonly Vector3 k_RollingSpot = new Vector3(1f, 0f, 22.1f);
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        static readonly Color[] k_Colors =
        {
            new Color(0.55f, 0.20f, 0.25f), // Stefan: deep red dress
            new Color(0.58f, 0.55f, 0.50f), // the mouse: grey
            new Color(0.30f, 0.38f, 0.55f), // the blind man: faded blue
            new Color(0.30f, 0.50f, 0.32f), // the snake man: scaly green
        };

        readonly List<Transform> m_Bodies = new List<Transform>();
        readonly List<Collider> m_Colliders = new List<Collider>();
        readonly List<CharacterController> m_IgnoredFor = new List<CharacterController>();

        public void Initialize(Material baseMaterial)
        {
            var root = new GameObject("Crew (night factory)").transform;
            var block = new MaterialPropertyBlock();
            for (var i = 0; i < CrewDefinition.All.Count; i++)
            {
                var definition = CrewDefinition.All[i];
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = $"Crew: {definition.Name}";
                body.transform.SetParent(root, false);
                body.transform.localScale = k_CapsuleScale;
                body.AddComponent<FactoryTargetMarker>().Initialize(definition.Target);

                var renderer = body.GetComponent<Renderer>();
                if (baseMaterial != null)
                {
                    renderer.sharedMaterial = baseMaterial;
                }

                block.SetColor(k_BaseColorId, k_Colors[i % k_Colors.Length]);
                renderer.SetPropertyBlock(block);

                NpcFace.Build(body.transform, new Vector3(0f, 0.95f, 0f), 0.26f, baseMaterial, StyleFor(i), true);

                m_Bodies.Add(body.transform);
                m_Colliders.Add(body.GetComponent<Collider>());
                m_IgnoredFor.Add(null);
                body.transform.position = BunkSpot(i);
            }
        }

        /// <summary>A fixed face per crew member (GFX-17), so they can be told apart at a glance in the back room.</summary>
        static NpcFaceStyle StyleFor(int index)
        {
            switch (index)
            {
                case 0: // Stefan Lazar, the bearded lady
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.SkinTone(1), Hair = CharacterPalette.HairColor(1), HasHair = true,
                        Hat = NpcHat.None, Mouth = new Color(0.75f, 0.12f, 0.16f), Moustache = true, BrowTilt = -8f,
                    };
                case 1: // the mouse
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.SkinTone(5), Hair = CharacterPalette.HairColor(4), HasHair = true,
                        Hat = NpcHat.FlatCap, HatColor = new Color(0.45f, 0.43f, 0.40f), Mouth = new Color(0.10f, 0.08f, 0.08f), BrowTilt = -12f,
                    };
                case 2: // the blind man
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.SkinTone(2), Hair = CharacterPalette.HairColor(5), HasHair = true,
                        Hat = NpcHat.Bowler, HatColor = new Color(0.12f, 0.10f, 0.09f), Mouth = new Color(0.10f, 0.08f, 0.08f),
                        Moustache = true, BrowTilt = 4f,
                    };
                default: // the snake man
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.SkinTone(6), Hair = CharacterPalette.HairColor(0), HasHair = false,
                        Hat = NpcHat.Fez, HatColor = new Color(0.70f, 0.14f, 0.12f), Mouth = new Color(0.10f, 0.08f, 0.08f), BrowTilt = 14f,
                    };
            }
        }

        void LateUpdate()
        {
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            for (var i = 0; i < m_Bodies.Count; i++)
            {
                var body = m_Bodies[i];
                if (body == null)
                {
                    continue;
                }

                var definition = CrewDefinition.All[i];
                var crew = factory != null && i < factory.Crew.Count ? factory.Crew[i] : null;

                // Not hired yet (CR-1): not there at all, and no collider to bump into.
                var hired = factory != null && factory.Roster.IsHired(definition.Id);
                if (body.gameObject.activeSelf != hired)
                {
                    body.gameObject.SetActive(hired);
                }

                if (!hired)
                {
                    continue;
                }

                var leader = crew != null && crew.IsFollowing ? FirstPersonPlayer.ForClient(crew.Following) : null;
                IgnoreCollisionsWith(i, leader);

                if (leader != null)
                {
                    var leaderTransform = leader.transform;
                    body.SetPositionAndRotation(leaderTransform.TransformPoint(k_FollowOffset) + Vector3.up * k_CapsuleScale.y,
                        leaderTransform.rotation);
                }
                else if (crew != null && (crew.Post == FactoryTarget.BlendBowl || crew.Post == FactoryTarget.RollingTable || crew.Post == FactoryTarget.RollingMachine))
                {
                    var spot = crew.Post == FactoryTarget.BlendBowl ? k_BowlSpot : crew.Post == FactoryTarget.RollingMachine ? k_MachineSpot : k_RollingSpot;
                    var yaw = crew.Post == FactoryTarget.BlendBowl ? k_BowlYaw : 180f;
                    body.SetPositionAndRotation(spot + Vector3.up * k_CapsuleScale.y,
                        Quaternion.Euler(0f, yaw, 0f) * Slump(crew));
                }
                else if (definition.Id == CrewId.Stefan && IntroSpot(out var introSpot, out var introYaw))
                {
                    // Temporary intro position (near her truck, later in the back room); no second Stefan (IN-2).
                    body.SetPositionAndRotation(introSpot + Vector3.up * k_CapsuleScale.y, Quaternion.Euler(0f, introYaw, 0f));
                }
                else
                {
                    body.SetPositionAndRotation(BunkSpot(i), Quaternion.Euler(0f, 90f, 0f));
                }
            }
        }

        static bool IntroSpot(out Vector3 position, out float yaw)
        {
            var intro = IntroNetwork.Current;
            if (intro != null)
            {
                return intro.TryGetStefanSpot(out position, out yaw);
            }

            position = default;
            yaw = 0f;
            return false;
        }

        /// <summary>
        /// Tiredness has to show (#34): a tired crew member droops forward and an exhausted one slumps over the table
        /// asleep, so players see it without reading a number.
        /// </summary>
        static Quaternion Slump(CrewMemberState crew)
        {
            if (crew.IsAsleep)
            {
                return Quaternion.Euler(55f, 0f, 0f);
            }

            return CrewFatigue.IsTired(crew.FatigueLevel) ? Quaternion.Euler(15f, 0f, 0f) : Quaternion.identity;
        }

        /// <summary>A follower walks right behind the leader: its collider must not push the leader around.</summary>
        void IgnoreCollisionsWith(int index, FirstPersonPlayer leader)
        {
            var controller = leader != null ? leader.GetComponent<CharacterController>() : null;
            var previous = m_IgnoredFor[index];
            if (previous == controller)
            {
                return;
            }

            var collider = m_Colliders[index];
            if (previous != null && collider != null)
            {
                Physics.IgnoreCollision(collider, previous, false);
            }

            if (controller != null && collider != null)
            {
                Physics.IgnoreCollision(collider, controller, true);
            }

            m_IgnoredFor[index] = controller;
        }

        /// <summary>The bunks: a row along the west wall of the back room.</summary>
        static Vector3 BunkSpot(int index) =>
            new Vector3(-7.1f, k_CapsuleScale.y, 23f + index * 1.4f);
    }
}
