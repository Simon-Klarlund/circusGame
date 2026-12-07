using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Intro;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Shows the crew (#33): resting at the bunks along the west wall, standing at their post, or walking a step behind the player
    /// they follow. The people are full character rigs with fixed looks from <see cref="CrewLooks"/> (#443), built the first time they are
    /// hired, and the freakshow artists' props (#67, FA-1) are added on top. The bear, the tiger and the smallest horse (#62 to #65, CA-1)
    /// stay primitive bodies with the characters' soft meshes and shading. Each crew member's body is an invisible capsule that carries
    /// the <see cref="FactoryTargetMarker"/>, so players call, dismiss and take them off a post with the interact key.
    /// Purely visual and local; where each one is comes from the factory state <see cref="BackRoomNetwork"/> syncs.
    /// Crew teleport between places instead of walking (the rig's legs only walk when the body really moves). Tired crew droop and
    /// sleeping crew slump over their station (#34). The hired crew take the bunks in id order, two rows of four, so any six of them fit.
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

        static Color AnimalColor(CrewId id)
        {
            switch (id)
            {
                case CrewId.Bear: return new Color(0.40f, 0.27f, 0.15f); // brown fur
                case CrewId.Tiger: return new Color(0.90f, 0.50f, 0.12f); // orange
                default: return new Color(0.55f, 0.38f, 0.22f); // the smallest horse: chestnut
            }
        }

        static readonly Color k_Dark = new Color(0.12f, 0.10f, 0.08f);
        static readonly Color k_White = new Color(0.90f, 0.88f, 0.84f);
        static readonly Color k_Steel = new Color(0.62f, 0.64f, 0.68f);
        static readonly Color k_Gold = new Color(0.85f, 0.68f, 0.25f);
        static readonly Color k_Flame = new Color(1.00f, 0.55f, 0.10f);
        static readonly Color k_Glass = new Color(0.65f, 0.85f, 0.95f);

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
                case CrewId.TwoHeadedMan:
                    return new Vector3(0.7f, 0.9f, 0.6f);
                case CrewId.GlassStrongman:
                    return new Vector3(0.75f, 0.95f, 0.6f);
                case CrewId.SmallestHorse:
                    return new Vector3(0.28f, 0.3f, 0.28f);
                case CrewId.TattooedGrandmother:
                    return new Vector3(0.55f, 0.8f, 0.55f);
                default:
                    return k_CapsuleScale;
            }
        }

        readonly List<Transform> m_Bodies = new List<Transform>();
        readonly Dictionary<int, CharacterAvatar> m_Avatars = new Dictionary<int, CharacterAvatar>();
        readonly List<Collider> m_Colliders = new List<Collider>();
        readonly List<CharacterController> m_IgnoredFor = new List<CharacterController>();
        readonly List<bool> m_HasFigure = new List<bool>();

        public void Initialize(Material baseMaterial)
        {
            var root = new GameObject("Crew (night factory)").transform;
            for (var i = 0; i < CrewDefinition.All.Count; i++)
            {
                var definition = CrewDefinition.All[i];
                var scale = BodyScale(definition.Id);

                // The body is only the collider the players interact with, centred like the old capsule; the figure stands in it.
                var body = new GameObject($"Crew: {definition.Name}");
                body.transform.SetParent(root, false);
                body.AddComponent<FactoryTargetMarker>().Initialize(definition.Target);
                var capsule = body.AddComponent<CapsuleCollider>();
                capsule.radius = 0.5f * Mathf.Max(scale.x, scale.z);
                capsule.height = 2f * scale.y;

                // The animals (the bear, the tiger and the smallest horse) stay primitive bodies with soft meshes and the characters'
                // shading; the people get the full character rig the first time they are hired.
                var human = CrewLooks.IsHuman(definition.Id);
                if (!human)
                {
                    var shell = GreyboxShapes.Part(PrimitiveType.Capsule, "Body", body.transform, Vector3.zero, scale,
                        GreyboxShapes.Tinted(baseMaterial, AnimalColor(definition.Id), $"Crew {definition.Id}"));
                    Decorate(shell.transform, definition.Id, baseMaterial);
                    NpcParts.Soften(shell.transform);
                }

                m_Bodies.Add(body.transform);
                m_Colliders.Add(capsule);
                m_IgnoredFor.Add(null);
                m_HasFigure.Add(!human);
                body.transform.position = BunkSpot(i, definition.Id);
            }
        }

        /// <summary>The rig of a person: built on the first hire, because 21 rigs at once would be a lot of parts nobody sees.</summary>
        void EnsureFigure(int index)
        {
            if (m_HasFigure[index])
            {
                return;
            }

            m_HasFigure[index] = true;
            var id = CrewDefinition.All[index].Id;
            var figure = NpcFigure.Spawn(m_Bodies[index], "Figure", CrewLooks.For(id));
            m_Avatars[index] = figure;
            figure.transform.localPosition = new Vector3(0f, -HalfHeight(id), 0f);
            DecorateHuman(figure.transform, id);
        }

        void LateUpdate()
        {
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            var bunk = 0;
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

                EnsureFigure(i);
                body.localScale = Vector3.one; // a show move may have stretched it (SP-7)

                // The hired crew take the bunks in id order (#67): at most six are hired, so two rows of four do.
                var slot = bunk++;

                var leader = crew != null && crew.IsFollowing ? FirstPersonPlayer.ForClient(crew.Following) : null;
                IgnoreCollisionsWith(i, leader);

                if (leader != null)
                {
                    var leaderTransform = leader.transform;
                    body.SetPositionAndRotation(leaderTransform.TransformPoint(k_FollowOffset) + Vector3.up * HalfHeight(definition.Id),
                        leaderTransform.rotation);
                }
                else if (CircusGame.Show.ShowPlanNetwork.TryGetRingSpot(definition.Id, out var ringSpot, out var ringYaw))
                {
                    // SP-1, SP-7: the freaks on the show's paper act their cards out in the ring.
                    var half = HalfHeight(definition.Id);
                    var acting = CircusGame.Show.ShowPlanNetwork.TryGetMotion(definition.Id, out var motion, out var pose);
                    CircusGame.Show.ActProps.Apply(body, ringSpot + Vector3.up * half, ringYaw, pose);
                    m_Avatars.TryGetValue(i, out var avatar);
                    if (acting)
                    {
                        CircusGame.Show.ActProps.Draw(definition.Id, motion, pose, ringSpot, ringYaw, body.position, body.rotation, half);
                        avatar?.SetArms(pose.ArmLeft, pose.ArmRight);
                    }
                    else
                    {
                        avatar?.ReleaseArms();
                    }
                }
                else if (crew != null && (crew.Post == FactoryTarget.BlendBowl || crew.Post == FactoryTarget.RollingTable || crew.Post == FactoryTarget.RollingMachine))
                {
                    var bigSpot = crew.Post == FactoryTarget.BlendBowl ? k_BowlSpot : crew.Post == FactoryTarget.RollingMachine ? k_MachineSpot : k_RollingSpot;
                    var bigYaw = crew.Post == FactoryTarget.BlendBowl ? k_BowlYaw : 180f;
                    var spot = CaravanLayout.CrewSpot(crew.Post, bigSpot, bigYaw, out var yaw);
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
                    body.SetPositionAndRotation(BunkSpot(slot, definition.Id), Quaternion.Euler(0f, 90f, 0f));
                }
            }
        }

        static bool IntroSpot(out Vector3 position, out float yaw)
        {
            var hire = CircusGame.Hire.HireNetwork.Current;
            if (hire != null && hire.TryGetStefanSpot(out position, out yaw))
            {
                return true;
            }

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
        /// The bunks: a row of four along the west wall of the back room and a second row a step further in. The hired
        /// crew fill them in id order (<paramref name="slot"/>), so Stefan always has the first bunk.
        /// </summary>
        /// <summary>Where Stefan ends up when the hire scene is over (her bunk, on the ground), so she can walk there (#473).</summary>
        internal static Vector3 StefanRestSpot()
        {
            var spot = BunkSpot(0, CrewId.Stefan);
            spot.y = 0f;
            return spot;
        }

        static Vector3 BunkSpot(int slot, CrewId id)
        {
            var row = slot / 4;
            var column = slot % 4;
            var bigSpot = new Vector3(-7.1f + row * 1.3f, HalfHeight(id), 23f + column * 1.4f);
            // In the caravan there is no room for the bunks (#501): the crew waits beside the caravan (LOT-7).
            return CaravanLayout.BunkSpot(slot, HalfHeight(id), bigSpot);
        }

        /// <summary>Half the capsule's height: how far above the floor its centre stands.</summary>
        static float HalfHeight(CrewId id) => BodyScale(id).y;

        /// <summary>The grey-box extras of the animals, as children without colliders.</summary>
        static void Decorate(Transform body, CrewId id, Material baseMaterial)
        {
            var scale = BodyScale(id);
            var dark = GreyboxShapes.Tinted(baseMaterial, k_Dark, "Crew dark");
            switch (id)
            {
                case CrewId.Bear:
                    var fur = GreyboxShapes.Tinted(baseMaterial, AnimalColor(CrewId.Bear), "Crew bear fur");
                    Part(body, scale, PrimitiveType.Sphere, "Ear L", new Vector3(-0.25f, 0.98f, 0f), Vector3.one * 0.24f, fur);
                    Part(body, scale, PrimitiveType.Sphere, "Ear R", new Vector3(0.25f, 0.98f, 0f), Vector3.one * 0.24f, fur);
                    Part(body, scale, PrimitiveType.Sphere, "Snout", new Vector3(0f, 0.72f, 0.38f), new Vector3(0.28f, 0.22f, 0.3f), dark);
                    break;

                case CrewId.Tiger:
                    var orange = GreyboxShapes.Tinted(baseMaterial, AnimalColor(CrewId.Tiger), "Crew tiger");
                    // A long body on all fours behind the upright capsule (the chest and head).
                    Part(body, scale, PrimitiveType.Cube, "Body", new Vector3(0f, -0.15f, -0.55f), new Vector3(0.5f, 0.42f, 1.2f), orange);
                    for (var i = 0; i < 3; i++)
                    {
                        Part(body, scale, PrimitiveType.Cube, $"Stripe {i + 1}", new Vector3(0f, -0.15f, -0.25f - i * 0.3f),
                            new Vector3(0.52f, 0.44f, 0.07f), dark);
                    }

                    Part(body, scale, PrimitiveType.Cube, "Tail", new Vector3(0f, 0.05f, -1.35f), new Vector3(0.08f, 0.08f, 0.55f), dark);
                    Part(body, scale, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.45f, 0.2f), Vector3.one * 0.42f, orange);
                    break;

                case CrewId.SmallestHorse:
                    // A tiny horse on four legs; the capsule is its chest, like the tiger's.
                    var coat = GreyboxShapes.Tinted(baseMaterial, AnimalColor(CrewId.SmallestHorse), "Crew horse");
                    Part(body, scale, PrimitiveType.Cube, "Body", new Vector3(0f, 0f, -0.22f), new Vector3(0.24f, 0.22f, 0.45f), coat);
                    for (var i = 0; i < 4; i++)
                    {
                        Part(body, scale, PrimitiveType.Cube, $"Leg {i + 1}", new Vector3(i % 2 == 0 ? -0.08f : 0.08f, -0.2f, i < 2 ? 0f : -0.4f),
                            new Vector3(0.06f, 0.2f, 0.06f), coat);
                    }

                    Part(body, scale, PrimitiveType.Cube, "Head", new Vector3(0f, 0.28f, 0.15f), new Vector3(0.12f, 0.14f, 0.24f), coat);
                    Part(body, scale, PrimitiveType.Cube, "Mane", new Vector3(0f, 0.3f, 0.02f), new Vector3(0.04f, 0.12f, 0.2f), dark);
                    Part(body, scale, PrimitiveType.Cube, "Tail", new Vector3(0f, 0f, -0.5f), new Vector3(0.04f, 0.16f, 0.04f), dark);
                    break;
            }
        }

        /// <summary>
        /// The props of the freakshow artists that the character look has no slot for (#67, FA-1), in metres on the figure (feet at the
        /// origin, head at 1.6 m, the figure's scale applies): knives, a second head, a helmet, a torch, a turban, cigarettes, a barbell,
        /// a crystal ball, a headscarf and a pocket watch. Hats, glasses and costumes come from the look itself.
        /// </summary>
        static void DecorateHuman(Transform figure, CrewId id)
        {
            switch (id)
            {
                case CrewId.KnifeThrower:
                    for (var i = 0; i < 3; i++)
                    {
                        Prop(figure, PrimitiveType.Cube, $"Knife {i + 1}", new Vector3(-0.12f + i * 0.12f, 0.85f, 0.2f), new Vector3(0.03f, 0.22f, 0.015f), k_Steel);
                    }

                    break;

                case CrewId.TwoHeadedMan:
                    var skin = CharacterPalette.SkinTone(CrewLooks.For(id).Skin);
                    Prop(figure, PrimitiveType.Sphere, "Second head", new Vector3(0.24f, 1.55f, 0.02f), Vector3.one * 0.22f, skin);
                    Prop(figure, PrimitiveType.Sphere, "Second head eye L", new Vector3(0.20f, 1.58f, 0.12f), Vector3.one * 0.035f, k_Dark);
                    Prop(figure, PrimitiveType.Sphere, "Second head eye R", new Vector3(0.28f, 1.58f, 0.12f), Vector3.one * 0.035f, k_Dark);
                    break;

                case CrewId.CannonballMan:
                    Prop(figure, PrimitiveType.Sphere, "Helmet", new Vector3(0f, 1.7f, -0.01f), new Vector3(0.34f, 0.24f, 0.34f), k_Steel);
                    Prop(figure, PrimitiveType.Cube, "Goggles", new Vector3(0f, 1.635f, 0.125f), new Vector3(0.26f, 0.05f, 0.03f), k_Glass);
                    break;

                case CrewId.FireEater:
                    Prop(figure, PrimitiveType.Cylinder, "Torch", new Vector3(0.36f, 0.85f, 0.25f), new Vector3(0.05f, 0.15f, 0.05f), new Color(0.40f, 0.26f, 0.12f));
                    Prop(figure, PrimitiveType.Sphere, "Flame", new Vector3(0.36f, 1.05f, 0.25f), Vector3.one * 0.1f, k_Flame);
                    break;

                case CrewId.Fakir:
                    Prop(figure, PrimitiveType.Sphere, "Turban", new Vector3(0f, 1.74f, -0.01f), new Vector3(0.34f, 0.22f, 0.34f), k_White);
                    for (var i = 0; i < 4; i++)
                    {
                        Prop(figure, PrimitiveType.Cube, $"Nail {i + 1}", new Vector3(-0.15f + i * 0.1f, 1.0f, 0.2f), new Vector3(0.02f, 0.12f, 0.02f), k_Steel);
                    }

                    break;

                case CrewId.CigaretteWoman:
                    for (var i = 0; i < 5; i++)
                    {
                        Prop(figure, PrimitiveType.Cube, $"Cigarette {i + 1}", new Vector3(-0.12f + i * 0.06f, 1.0f, 0.24f), new Vector3(0.02f, 0.02f, 0.14f), k_White);
                    }

                    break;

                case CrewId.GlassStrongman:
                    Prop(figure, PrimitiveType.Cube, "Barbell bar", new Vector3(0f, 0.95f, 0.35f), new Vector3(0.9f, 0.04f, 0.04f), k_Dark);
                    Prop(figure, PrimitiveType.Sphere, "Barbell L", new Vector3(-0.45f, 0.95f, 0.35f), Vector3.one * 0.2f, k_Dark);
                    Prop(figure, PrimitiveType.Sphere, "Barbell R", new Vector3(0.45f, 0.95f, 0.35f), Vector3.one * 0.2f, k_Dark);
                    Prop(figure, PrimitiveType.Cube, "Plaster", new Vector3(0.08f, 1.68f, 0.125f), new Vector3(0.1f, 0.03f, 0.02f), k_White);
                    break;

                case CrewId.FortuneTeller:
                    Prop(figure, PrimitiveType.Sphere, "Crystal ball", new Vector3(0f, 1.0f, 0.38f), Vector3.one * 0.22f, k_Glass);
                    Prop(figure, PrimitiveType.Sphere, "Headscarf", new Vector3(0f, 1.73f, -0.01f), new Vector3(0.33f, 0.17f, 0.33f), k_Gold);
                    break;

                case CrewId.Hypnotist:
                    Prop(figure, PrimitiveType.Sphere, "Pocket watch", new Vector3(0.13f, 1.0f, 0.22f), new Vector3(0.08f, 0.08f, 0.02f), k_Gold);
                    break;

                case CrewId.Clown:
                    Prop(figure, PrimitiveType.Sphere, "Red nose", new Vector3(0f, 1.598f, 0.18f), Vector3.one * 0.09f, CharacterPalette.NoseRed);
                    Prop(figure, PrimitiveType.Cylinder, "Ruff", new Vector3(0f, 1.38f, 0f), new Vector3(0.3f, 0.015f, 0.3f), k_White);
                    break;
            }
        }

        static void Prop(Transform figure, PrimitiveType type, string name, Vector3 position, Vector3 size, Color color) =>
            NpcParts.Prop(figure, type, name, position, size, color);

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
