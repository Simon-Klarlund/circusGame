using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Intro;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Shows the crew (#33) as coloured capsules with faces (GFX-17): resting at the bunks along the west wall, standing at their post, or
    /// walking a step behind the player they follow. Each capsule carries the crew member's
    /// <see cref="FactoryTargetMarker"/>, so players call, dismiss and take them off a post with the interact key.
    /// Purely visual and local; where each one is comes from the factory state <see cref="BackRoomNetwork"/> syncs.
    /// Crew teleport between places instead of walking, which is good enough for the grey box. Tired crew droop and
    /// sleeping crew slump over their station (#34). The later artists (#62 to #65, AR-1) get their own grey-box look from
    /// primitives: a big bear with ears and a snout, a tiger on all fours with stripes, a short dwarf with a hat and beard,
    /// and a wide fat man with a belly. Their bunks are a second row next to the first.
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
            new Color(0.40f, 0.27f, 0.15f), // the bear: brown fur
            new Color(0.90f, 0.50f, 0.12f), // the tiger: orange
            new Color(0.45f, 0.35f, 0.55f), // the dwarf: plum coat
            new Color(0.85f, 0.65f, 0.55f), // the fat man: pink shirt
        };

        static readonly Color k_Dark = new Color(0.12f, 0.10f, 0.08f);
        static readonly Color k_White = new Color(0.90f, 0.88f, 0.84f);

        /// <summary>The body capsule's scale per crew member: the later artists differ in size.</summary>
        static Vector3 BodyScale(CrewId id)
        {
            switch (id)
            {
                case CrewId.Bear:
                    return new Vector3(0.8f, 1.05f, 0.8f);
                case CrewId.Tiger:
                    return new Vector3(0.55f, 0.55f, 0.55f);
                case CrewId.Dwarf:
                    return new Vector3(0.5f, 0.55f, 0.5f);
                case CrewId.FatMan:
                    return new Vector3(1.1f, 0.95f, 1.1f);
                default:
                    return k_CapsuleScale;
            }
        }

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
                body.transform.localScale = BodyScale(definition.Id);
                body.AddComponent<FactoryTargetMarker>().Initialize(definition.Target);

                var renderer = body.GetComponent<Renderer>();
                if (baseMaterial != null)
                {
                    renderer.sharedMaterial = baseMaterial;
                }

                block.SetColor(k_BaseColorId, k_Colors[i % k_Colors.Length]);
                renderer.SetPropertyBlock(block);

                // People get a face (GFX-17); the bear and the tiger are animals built from primitives instead (AR-1).
                if (HasFace(definition.Id))
                {
                    NpcFace.Build(body.transform, new Vector3(0f, 0.95f, 0f), 0.26f, baseMaterial, StyleFor(i), true);
                }

                Decorate(body.transform, definition.Id, baseMaterial);
                m_Bodies.Add(body.transform);
                m_Colliders.Add(body.GetComponent<Collider>());
                m_IgnoredFor.Add(null);
                body.transform.position = BunkSpot(i);
            }
        }

        /// <summary>False for the animals among the later artists (the bear and the tiger), which have no human face.</summary>
        static bool HasFace(CrewId id) => id != CrewId.Bear && id != CrewId.Tiger;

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
                case 6: // the dwarf: a red cap
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.SkinTone(3), Hair = CharacterPalette.HairColor(2), HasHair = true,
                        Hat = NpcHat.Fez, HatColor = new Color(0.75f, 0.15f, 0.12f), Mouth = new Color(0.10f, 0.08f, 0.08f), BrowTilt = -6f,
                    };
                case 7: // the very fat man: round and cheerful
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.SkinTone(1), Hair = CharacterPalette.HairColor(3), HasHair = false,
                        Hat = NpcHat.None, Mouth = new Color(0.75f, 0.30f, 0.30f), Moustache = true, BrowTilt = 6f,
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
                    body.SetPositionAndRotation(leaderTransform.TransformPoint(k_FollowOffset) + Vector3.up * HalfHeight(definition.Id),
                        leaderTransform.rotation);
                }
                else if (crew != null && (crew.Post == FactoryTarget.BlendBowl || crew.Post == FactoryTarget.RollingTable || crew.Post == FactoryTarget.RollingMachine))
                {
                    var spot = crew.Post == FactoryTarget.BlendBowl ? k_BowlSpot : crew.Post == FactoryTarget.RollingMachine ? k_MachineSpot : k_RollingSpot;
                    var yaw = crew.Post == FactoryTarget.BlendBowl ? k_BowlYaw : 180f;
                    body.SetPositionAndRotation(spot + Vector3.up * HalfHeight(definition.Id),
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

        /// <summary>
        /// The bunks: a row along the west wall of the back room for the demo crew, and a second row a step further in
        /// for the later artists, so all eight fit inside the room.
        /// </summary>
        static Vector3 BunkSpot(int index)
        {
            var row = index / 4;
            var column = index % 4;
            return new Vector3(-7.1f + row * 1.3f, HalfHeight((CrewId)index), 23f + column * 1.4f);
        }

        /// <summary>Half the capsule's height: how far above the floor its centre stands.</summary>
        static float HalfHeight(CrewId id) => BodyScale(id).y;

        /// <summary>The grey-box extras of the later artists, as children without colliders.</summary>
        static void Decorate(Transform body, CrewId id, Material baseMaterial)
        {
            var scale = BodyScale(id);
            switch (id)
            {
                case CrewId.Bear:
                    var fur = GreyboxShapes.Tinted(baseMaterial, k_Colors[(int)CrewId.Bear], "Crew bear fur");
                    Part(body, scale, PrimitiveType.Sphere, "Ear L", new Vector3(-0.25f, 0.98f, 0f), Vector3.one * 0.24f, fur);
                    Part(body, scale, PrimitiveType.Sphere, "Ear R", new Vector3(0.25f, 0.98f, 0f), Vector3.one * 0.24f, fur);
                    Part(body, scale, PrimitiveType.Sphere, "Snout", new Vector3(0f, 0.72f, 0.38f), new Vector3(0.28f, 0.22f, 0.3f),
                        GreyboxShapes.Tinted(baseMaterial, k_Dark, "Crew dark"));
                    break;

                case CrewId.Tiger:
                    var orange = GreyboxShapes.Tinted(baseMaterial, k_Colors[(int)CrewId.Tiger], "Crew tiger");
                    var stripe = GreyboxShapes.Tinted(baseMaterial, k_Dark, "Crew dark");
                    // A long body on all fours behind the upright capsule (the chest and head).
                    Part(body, scale, PrimitiveType.Cube, "Body", new Vector3(0f, -0.15f, -0.55f), new Vector3(0.5f, 0.42f, 1.2f), orange);
                    for (var i = 0; i < 3; i++)
                    {
                        Part(body, scale, PrimitiveType.Cube, $"Stripe {i + 1}", new Vector3(0f, -0.15f, -0.25f - i * 0.3f),
                            new Vector3(0.52f, 0.44f, 0.07f), stripe);
                    }

                    Part(body, scale, PrimitiveType.Cube, "Tail", new Vector3(0f, 0.05f, -1.35f), new Vector3(0.08f, 0.08f, 0.55f), stripe);
                    Part(body, scale, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.45f, 0.2f), Vector3.one * 0.42f, orange);
                    break;

                case CrewId.Dwarf:
                    // The cap comes with his face; the long white beard hangs below it.
                    Part(body, scale, PrimitiveType.Cube, "Beard", new Vector3(0f, 0.22f, 0.27f), new Vector3(0.3f, 0.32f, 0.08f),
                        GreyboxShapes.Tinted(baseMaterial, k_White, "Crew white"));
                    break;

                case CrewId.FatMan:
                    Part(body, scale, PrimitiveType.Sphere, "Belly", new Vector3(0f, -0.15f, 0.3f), new Vector3(1.0f, 0.95f, 0.85f),
                        GreyboxShapes.Tinted(baseMaterial, k_Colors[(int)CrewId.FatMan], "Crew fat man"));
                    break;
            }
        }

        /// <summary>
        /// A part placed in metres around the body's centre: the body's non-uniform scale is divided out, so the parts keep
        /// their shape. Parts are not rotated, so the parent's scale doesn't shear them.
        /// </summary>
        static void Part(Transform body, Vector3 bodyScale, PrimitiveType type, string name, Vector3 offset, Vector3 size,
            Material material)
        {
            GreyboxShapes.Part(type, name, body, Divide(offset, bodyScale), Divide(size, bodyScale), material);
        }

        static Vector3 Divide(Vector3 value, Vector3 scale) =>
            new Vector3(value.x / scale.x, value.y / scale.y, value.z / scale.z);
    }
}
