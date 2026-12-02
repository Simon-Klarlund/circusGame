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
    /// sleeping crew slump over their station (#34). The later artists (#62 to #65, CA-1) get their own grey-box look from
    /// primitives: a big bear with ears and a snout, a tiger on all fours with stripes, a short dwarf with a hat and beard,
    /// and a wide fat man with a belly. The freakshow artists (#67, FA-1) are built the same way: a blindfold and knives, a
    /// second head, a cannonball helmet, a scarf and a torch, a turban, a fan of cigarettes, a barbell, a crystal ball, a
    /// top hat and a watch, a tiny horse on four legs, anchor tattoos, mime stripes and a clown's nose and ruff. The hired
    /// crew take the bunks in id order, two rows of four, so any six of them fit.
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
            new Color(0.35f, 0.18f, 0.15f), // the blind knife thrower: oxblood vest
            new Color(0.65f, 0.55f, 0.25f), // the two-headed man: mustard suit
            new Color(0.25f, 0.30f, 0.45f), // the cannonball man: navy flight suit
            new Color(0.75f, 0.28f, 0.10f), // the fire eater: flame orange
            new Color(0.85f, 0.82f, 0.72f), // the fakir: white cloth
            new Color(0.45f, 0.15f, 0.40f), // the woman with 40 cigarettes: plum dress
            new Color(0.70f, 0.20f, 0.20f), // the glass-boned strongman: red leotard
            new Color(0.25f, 0.20f, 0.50f), // the fortune teller: midnight shawl
            new Color(0.12f, 0.12f, 0.14f), // the hypnotist: black tailcoat
            new Color(0.55f, 0.38f, 0.22f), // the smallest horse: chestnut
            new Color(0.55f, 0.60f, 0.75f), // the tattooed grandmother: blue cardigan
            new Color(0.10f, 0.10f, 0.10f), // the mime: black, with white stripes
            new Color(0.95f, 0.78f, 0.20f), // the clown: yellow suit
        };

        static readonly Color k_Dark = new Color(0.12f, 0.10f, 0.08f);
        static readonly Color k_White = new Color(0.90f, 0.88f, 0.84f);
        static readonly Color k_Steel = new Color(0.62f, 0.64f, 0.68f);
        static readonly Color k_Gold = new Color(0.85f, 0.68f, 0.25f);
        static readonly Color k_Ink = new Color(0.12f, 0.18f, 0.40f);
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

                // People get a face (GFX-17); the bear and the tiger are animals built from primitives instead (CA-1).
                if (HasFace(definition.Id))
                {
                    NpcFace.Build(body.transform, new Vector3(0f, 0.95f, 0f), 0.26f, baseMaterial, StyleFor(i), true);
                }

                Decorate(body.transform, definition.Id, baseMaterial);
                m_Bodies.Add(body.transform);
                m_Colliders.Add(body.GetComponent<Collider>());
                m_IgnoredFor.Add(null);
                body.transform.position = BunkSpot(i, definition.Id);
            }
        }

        /// <summary>False for the animals (the bear, the tiger and the smallest horse), which have no human face.</summary>
        static bool HasFace(CrewId id) => id != CrewId.Bear && id != CrewId.Tiger && id != CrewId.SmallestHorse;

        /// <summary>A fixed face per crew member (GFX-17), so they can be told apart at a glance in the back room.</summary>
        static NpcFaceStyle StyleFor(int index)
        {
            switch (index)
            {
                case 0: // Stefan Lazar, the bearded lady
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.SkinTone(1), Hair = CharacterPalette.HairColor(1), HasHair = true,
                        Hat = NpcHat.None, Mouth = new Color(0.75f, 0.12f, 0.16f), Moustache = true, Beard = true, BrowTilt = -8f,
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
                case (int)CrewId.KnifeThrower: // the blindfold comes with Decorate
                    return Face(3, 0, true, NpcHat.None, default, true, 10f);
                case (int)CrewId.TwoHeadedMan:
                    return Face(2, 1, true, NpcHat.FlatCap, new Color(0.35f, 0.30f, 0.15f), false, -4f);
                case (int)CrewId.CannonballMan: // the helmet comes with Decorate
                    return Face(0, 3, false, NpcHat.None, default, true, 12f);
                case (int)CrewId.FireEater:
                    return Face(5, 2, true, NpcHat.None, default, false, -10f);
                case (int)CrewId.Fakir:
                    return Face(4, 0, false, NpcHat.Headscarf, k_White, true, 0f);
                case (int)CrewId.CigaretteWoman:
                    return Face(1, 0, true, NpcHat.Headscarf, new Color(0.75f, 0.20f, 0.30f), false, 6f);
                case (int)CrewId.GlassStrongman:
                    return Face(2, 0, false, NpcHat.None, default, true, -8f);
                case (int)CrewId.FortuneTeller:
                    return Face(6, 0, true, NpcHat.Headscarf, k_Gold, false, 4f);
                case (int)CrewId.Hypnotist: // the top hat comes with Decorate
                    return Face(0, 0, true, NpcHat.None, default, true, 18f);
                case (int)CrewId.TattooedGrandmother:
                    return Face(1, 4, true, NpcHat.None, default, false, -2f);
                case (int)CrewId.Mime:
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.PaintWhite, Hair = CharacterPalette.HairColor(0), HasHair = false,
                        Hat = NpcHat.FlatCap, HatColor = k_Dark, Mouth = new Color(0.75f, 0.10f, 0.12f), BrowTilt = -14f,
                    };
                case (int)CrewId.Clown: // the nose and ruff come with Decorate
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.PaintWhite, Hair = CharacterPalette.HairColor(2), HasHair = true,
                        Hat = NpcHat.None, Mouth = new Color(0.80f, 0.12f, 0.14f), BrowTilt = 18f,
                    };
                default: // the snake man
                    return new NpcFaceStyle
                    {
                        Skin = CharacterPalette.SkinTone(6), Hair = CharacterPalette.HairColor(0), HasHair = false,
                        Hat = NpcHat.Fez, HatColor = new Color(0.70f, 0.14f, 0.12f), Mouth = new Color(0.10f, 0.08f, 0.08f), BrowTilt = 14f,
                    };
            }
        }

        /// <summary>A face from palette indices, with a dark mouth (the freakshow artists, #67).</summary>
        static NpcFaceStyle Face(int skin, int hair, bool hasHair, NpcHat hat, Color hatColor, bool moustache, float browTilt) =>
            new NpcFaceStyle
            {
                Skin = CharacterPalette.SkinTone(skin), Hair = CharacterPalette.HairColor(hair), HasHair = hasHair, Hat = hat,
                HatColor = hatColor, Mouth = new Color(0.10f, 0.08f, 0.08f), Moustache = moustache, BrowTilt = browTilt,
            };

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
        static Vector3 BunkSpot(int slot, CrewId id)
        {
            var row = slot / 4;
            var column = slot % 4;
            var bigSpot = new Vector3(-7.1f + row * 1.3f, HalfHeight(id), 23f + column * 1.4f);
            // In the caravan there is no room for the bunks: the crew waits outside its door (LOT-7).
            return CaravanLayout.BunkSpot(slot, HalfHeight(id), bigSpot);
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

                default:
                    DecorateFreakshowArtist(body, id, baseMaterial, scale);
                    break;
            }
        }

        /// <summary>The grey-box extras of the freakshow artists (#67, FA-1). Face heights follow the face built above.</summary>
        static void DecorateFreakshowArtist(Transform body, CrewId id, Material baseMaterial, Vector3 scale)
        {
            var face = 0.95f * scale.y;
            var front = 0.26f * scale.z;
            var dark = GreyboxShapes.Tinted(baseMaterial, k_Dark, "Crew dark");
            var white = GreyboxShapes.Tinted(baseMaterial, k_White, "Crew white");
            switch (id)
            {
                case CrewId.KnifeThrower:
                    Part(body, scale, PrimitiveType.Cube, "Blindfold", new Vector3(0f, face + 0.04f, front), new Vector3(0.42f, 0.08f, 0.06f), dark);
                    var steel = GreyboxShapes.Tinted(baseMaterial, k_Steel, "Crew steel");
                    for (var i = 0; i < 3; i++)
                    {
                        Part(body, scale, PrimitiveType.Cube, $"Knife {i + 1}", new Vector3(-0.12f + i * 0.12f, -0.05f, 0.28f),
                            new Vector3(0.03f, 0.24f, 0.02f), steel);
                    }

                    break;

                case CrewId.TwoHeadedMan:
                    var skin = GreyboxShapes.Tinted(baseMaterial, CharacterPalette.SkinTone(2), "Crew skin 2");
                    Part(body, scale, PrimitiveType.Sphere, "Second head", new Vector3(0.36f, face - 0.02f, 0f), Vector3.one * 0.4f, skin);
                    Part(body, scale, PrimitiveType.Sphere, "Second head eye L", new Vector3(0.30f, face + 0.03f, 0.18f), Vector3.one * 0.06f, dark);
                    Part(body, scale, PrimitiveType.Sphere, "Second head eye R", new Vector3(0.43f, face + 0.03f, 0.17f), Vector3.one * 0.06f, dark);
                    break;

                case CrewId.CannonballMan:
                    Part(body, scale, PrimitiveType.Sphere, "Helmet", new Vector3(0f, face + 0.12f, 0f), new Vector3(0.56f, 0.34f, 0.56f),
                        GreyboxShapes.Tinted(baseMaterial, k_Steel, "Crew steel"));
                    Part(body, scale, PrimitiveType.Cube, "Goggles", new Vector3(0f, face + 0.05f, front), new Vector3(0.36f, 0.07f, 0.05f),
                        GreyboxShapes.Tinted(baseMaterial, k_Glass, "Crew glass"));
                    break;

                case CrewId.FireEater:
                    Part(body, scale, PrimitiveType.Cube, "Scarf", new Vector3(0f, face - 0.28f, 0f), new Vector3(0.5f, 0.1f, 0.5f),
                        GreyboxShapes.Tinted(baseMaterial, new Color(0.30f, 0.55f, 0.35f), "Crew scarf"));
                    Part(body, scale, PrimitiveType.Cylinder, "Torch", new Vector3(0.36f, 0.05f, 0.22f), new Vector3(0.05f, 0.2f, 0.05f),
                        GreyboxShapes.Tinted(baseMaterial, new Color(0.40f, 0.26f, 0.12f), "Crew wood"));
                    Part(body, scale, PrimitiveType.Sphere, "Flame", new Vector3(0.36f, 0.3f, 0.22f), Vector3.one * 0.12f,
                        GreyboxShapes.Tinted(baseMaterial, k_Flame, "Crew flame"));
                    break;

                case CrewId.Fakir:
                    for (var i = 0; i < 4; i++)
                    {
                        Part(body, scale, PrimitiveType.Cube, $"Nail {i + 1}", new Vector3(-0.15f + i * 0.1f, -0.1f, front + 0.04f),
                            new Vector3(0.02f, 0.14f, 0.02f), GreyboxShapes.Tinted(baseMaterial, k_Steel, "Crew steel"));
                    }

                    break;

                case CrewId.CigaretteWoman:
                    for (var i = 0; i < 5; i++)
                    {
                        Part(body, scale, PrimitiveType.Cube, $"Cigarette {i + 1}", new Vector3(-0.12f + i * 0.06f, face - 0.1f, front + 0.06f),
                            new Vector3(0.02f, 0.02f, 0.14f), white);
                    }

                    break;

                case CrewId.GlassStrongman:
                    var iron = GreyboxShapes.Tinted(baseMaterial, k_Dark, "Crew dark");
                    Part(body, scale, PrimitiveType.Cube, "Barbell bar", new Vector3(0f, 0.05f, 0.4f), new Vector3(0.9f, 0.04f, 0.04f), iron);
                    Part(body, scale, PrimitiveType.Sphere, "Barbell L", new Vector3(-0.45f, 0.05f, 0.4f), Vector3.one * 0.2f, iron);
                    Part(body, scale, PrimitiveType.Sphere, "Barbell R", new Vector3(0.45f, 0.05f, 0.4f), Vector3.one * 0.2f, iron);
                    Part(body, scale, PrimitiveType.Cube, "Plaster", new Vector3(0.08f, face + 0.12f, front - 0.02f), new Vector3(0.12f, 0.04f, 0.04f), white);
                    break;

                case CrewId.FortuneTeller:
                    Part(body, scale, PrimitiveType.Sphere, "Crystal ball", new Vector3(0f, -0.05f, 0.38f), Vector3.one * 0.22f,
                        GreyboxShapes.Tinted(baseMaterial, k_Glass, "Crew glass"));
                    break;

                case CrewId.Hypnotist:
                    var black = GreyboxShapes.Tinted(baseMaterial, k_Dark, "Crew dark");
                    Part(body, scale, PrimitiveType.Cylinder, "Top hat", new Vector3(0f, face + 0.32f, 0f), new Vector3(0.3f, 0.13f, 0.3f), black);
                    Part(body, scale, PrimitiveType.Cylinder, "Hat brim", new Vector3(0f, face + 0.2f, 0f), new Vector3(0.46f, 0.01f, 0.46f), black);
                    Part(body, scale, PrimitiveType.Sphere, "Pocket watch", new Vector3(0.12f, 0.05f, 0.3f), new Vector3(0.1f, 0.1f, 0.03f),
                        GreyboxShapes.Tinted(baseMaterial, k_Gold, "Crew gold"));
                    break;

                case CrewId.SmallestHorse:
                    // A tiny horse on four legs; the capsule is its chest, like the tiger's.
                    var coat = GreyboxShapes.Tinted(baseMaterial, k_Colors[(int)CrewId.SmallestHorse], "Crew horse");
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

                case CrewId.TattooedGrandmother:
                    var ink = GreyboxShapes.Tinted(baseMaterial, k_Ink, "Crew ink");
                    Part(body, scale, PrimitiveType.Cube, "Anchor L", new Vector3(-0.28f, 0.05f, 0.05f), new Vector3(0.04f, 0.14f, 0.06f), ink);
                    Part(body, scale, PrimitiveType.Cube, "Anchor R", new Vector3(0.28f, 0.05f, 0.05f), new Vector3(0.04f, 0.14f, 0.06f), ink);
                    Part(body, scale, PrimitiveType.Cube, "Heart", new Vector3(0f, -0.05f, front + 0.02f), new Vector3(0.1f, 0.1f, 0.02f), ink);
                    Part(body, scale, PrimitiveType.Cube, "Glasses", new Vector3(0f, face + 0.04f, front + 0.01f), new Vector3(0.28f, 0.03f, 0.03f), dark);
                    break;

                case CrewId.Mime:
                    for (var i = 0; i < 4; i++)
                    {
                        Part(body, scale, PrimitiveType.Cube, $"Stripe {i + 1}", new Vector3(0f, -0.45f + i * 0.2f, 0f),
                            new Vector3(0.58f, 0.06f, 0.58f), white);
                    }

                    break;

                case CrewId.Clown:
                    Part(body, scale, PrimitiveType.Sphere, "Red nose", new Vector3(0f, face, front + 0.02f), Vector3.one * 0.09f,
                        GreyboxShapes.Tinted(baseMaterial, CharacterPalette.NoseRed, "Crew nose"));
                    Part(body, scale, PrimitiveType.Cylinder, "Ruff", new Vector3(0f, face - 0.27f, 0f), new Vector3(0.62f, 0.03f, 0.62f), white);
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
