using System.Collections.Generic;
using CircusGame.Night;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The planned show's moves as something to watch (SP-7): <see cref="Apply"/> moves a freak through their card's <see cref="ActMotion"/>
    /// and <see cref="Draw"/> puts the card's prop in the ring (the hoop the snake man dives through, the bear's bicycle, the cannon, fire,
    /// knives, juggling balls, the beard ladder). Local on every machine from the synced plan, so it sends nothing. Props not drawn this
    /// frame hide in <see cref="LateUpdate"/>, which runs after <c>CrewView</c> and <c>StefanView</c>.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class ActProps : MonoBehaviour
    {
        sealed class Prop
        {
            public Transform Root;
            public readonly List<Transform> Parts = new List<Transform>();
            public int Frame;
        }

        const int k_HoopPieces = 18;
        const int k_Knives = 6;

        static ActProps s_Current;

        readonly Dictionary<(CrewId, MoveMotion), Prop> m_Props = new Dictionary<(CrewId, MoveMotion), Prop>();
        Material m_Wood;
        Material m_Metal;
        Material m_Red;
        Material m_White;
        Material m_Fire;
        Material m_Yellow;
        Material m_Smoke;
        Material m_Gold;
        Material m_Mat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Current = null;

        public void Initialize(Material baseMaterial)
        {
            s_Current = this;
            m_Wood = GreyboxShapes.Tinted(baseMaterial, new Color(0.45f, 0.3f, 0.18f), "Act wood");
            m_Metal = GreyboxShapes.Tinted(baseMaterial, new Color(0.35f, 0.36f, 0.38f), "Act metal");
            m_Red = GreyboxShapes.Tinted(baseMaterial, new Color(0.8f, 0.12f, 0.1f), "Act red");
            m_White = GreyboxShapes.Tinted(baseMaterial, new Color(0.93f, 0.9f, 0.82f), "Act white");
            m_Fire = GreyboxShapes.Tinted(baseMaterial, new Color(1f, 0.45f, 0.05f), "Act fire");
            m_Yellow = GreyboxShapes.Tinted(baseMaterial, new Color(1f, 0.85f, 0.2f), "Act flame core");
            m_Smoke = GreyboxShapes.Tinted(baseMaterial, new Color(0.7f, 0.7f, 0.68f), "Act smoke");
            m_Gold = GreyboxShapes.Tinted(baseMaterial, new Color(0.85f, 0.65f, 0.2f), "Act gold");
            m_Mat = GreyboxShapes.Tinted(baseMaterial, new Color(0.2f, 0.35f, 0.7f), "Act mat");
            foreach (var material in new[] { m_Fire, m_Yellow })
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", material.color * 2f);
            }
        }

        /// <summary>Puts a body whose pivot is its centre at <paramref name="centre"/>, facing <paramref name="yaw"/>, in <paramref name="pose"/>.</summary>
        public static void Apply(Transform body, Vector3 centre, float yaw, MotionPose pose)
        {
            var facing = Quaternion.Euler(0f, yaw, 0f);
            body.SetPositionAndRotation(centre + facing * new Vector3(pose.Right, pose.Up, pose.Forward),
                facing * Quaternion.Euler(0f, pose.Yaw, 0f) * Quaternion.Euler(pose.Pitch, 0f, pose.Roll));
            body.localScale = new Vector3(1f, pose.Stretch, 1f);
        }

        /// <summary>
        /// Draws the prop of <paramref name="freak"/>'s card this frame. <paramref name="ground"/> is their spot on the floor, <paramref name="centre"/>
        /// and <paramref name="rotation"/> where their body's middle is now.
        /// </summary>
        public static void Draw(CrewId freak, MoveMotion motion, MotionPose pose, Vector3 ground, float yaw, Vector3 centre, Quaternion rotation, float halfHeight)
        {
            if (s_Current != null)
            {
                s_Current.DrawProp(freak, motion, pose, ground, Quaternion.Euler(0f, yaw, 0f), centre, rotation, halfHeight);
            }
        }

        void LateUpdate()
        {
            foreach (var prop in m_Props.Values)
            {
                var shown = prop.Frame == Time.frameCount;
                if (prop.Root.gameObject.activeSelf != shown)
                {
                    prop.Root.gameObject.SetActive(shown);
                }
            }
        }

        void DrawProp(CrewId freak, MoveMotion motion, MotionPose pose, Vector3 ground, Quaternion facing, Vector3 centre, Quaternion rotation, float halfHeight)
        {
            if (!m_Props.TryGetValue((freak, motion), out var prop))
            {
                prop = Build(motion, halfHeight);
                if (prop == null)
                {
                    return;
                }

                m_Props[(freak, motion)] = prop;
            }

            prop.Frame = Time.frameCount;
            prop.Root.SetPositionAndRotation(ground, facing);
            var t = Time.time;
            var p = prop.Parts;
            Vector3 Body(float x, float y, float z) => centre + rotation * new Vector3(x, y, z);
            switch (motion)
            {
                case MoveMotion.Dive:
                case MoveMotion.Leap:
                    for (var i = k_HoopPieces; motion == MoveMotion.Leap && i < k_HoopPieces + 9; i++)
                    {
                        p[i].localScale = Vector3.one * (0.22f + 0.08f * Mathf.PerlinNoise(t * 6f, i));
                    }

                    break;
                case MoveMotion.Cycle:
                {
                    // The bike rides under the bear, its wheels turning with the lap.
                    var under = centre - Vector3.up * (halfHeight + 0.3f);
                    prop.Root.SetPositionAndRotation(new Vector3(under.x, ground.y, under.z), Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
                    var spin = Quaternion.Euler(t * -540f, 0f, 0f);
                    p[0].localRotation = spin * Quaternion.Euler(0f, 0f, 90f);
                    p[1].localRotation = spin * Quaternion.Euler(0f, 0f, 90f);
                    break;
                }
                case MoveMotion.Climb:
                    break;
                case MoveMotion.Tug:
                {
                    var crate = ground + facing * new Vector3(Mathf.Sin(t * 9f) * 0.03f, 0.3f, 2.8f - 1.1f * pose.Prop);
                    p[0].position = crate;
                    Stretch(p[1], Body(0f, 0.45f, 0.2f), crate + Vector3.up * 0.1f, 0.05f);
                    break;
                }
                case MoveMotion.Stilts:
                    for (var i = 0; i < 2; i++)
                    {
                        var foot = Body(i == 0 ? -0.12f : 0.12f, -halfHeight, 0f);
                        Stretch(p[i], new Vector3(foot.x, ground.y, foot.z), foot, 0.07f);
                    }

                    break;
                case MoveMotion.Juggle:
                    for (var i = 0; i < 3; i++)
                    {
                        var a = (t * 2.2f + i / 3f) * Mathf.PI * 2f;
                        p[i].position = Body(0.3f * Mathf.Cos(a), 0.15f + 0.7f * Mathf.Abs(Mathf.Sin(a)), 0.45f);
                    }

                    break;
                case MoveMotion.Throw:
                {
                    var stuck = Mathf.Min(k_Knives, Mathf.FloorToInt(pose.Prop * (k_Knives + 1)));
                    for (var i = 0; i < k_Knives; i++)
                    {
                        p[2 + i].gameObject.SetActive(i < stuck);
                    }

                    var flying = p[2 + k_Knives];
                    flying.gameObject.SetActive(stuck < k_Knives);
                    if (stuck < k_Knives)
                    {
                        var target = p[2 + stuck].position;
                        flying.position = Vector3.Lerp(Body(0.25f, 0.4f, 0.4f), target, (t * 2f) % 1f);
                        flying.rotation = Quaternion.LookRotation(target - flying.position + Vector3.up * 0.001f);
                    }

                    break;
                }
                case MoveMotion.Cannon:
                {
                    var flash = pose.Prop > 0.19f && pose.Prop < 0.3f ? Mathf.Sin((pose.Prop - 0.19f) / 0.11f * Mathf.PI) : 0f;
                    p[3].gameObject.SetActive(flash > 0f);
                    p[3].localScale = Vector3.one * (0.4f + 1.6f * flash);
                    break;
                }
                case MoveMotion.FireBreath:
                {
                    var blast = pose.Prop > 0f && pose.Prop < 1f ? Mathf.Sin(pose.Prop * Mathf.PI) : 0f;
                    var mouth = Body(0f, halfHeight * 0.72f, 0.2f);
                    var ahead = rotation * Vector3.forward;
                    for (var i = 0; i < p.Count; i++)
                    {
                        var along = (i + 1f) / p.Count;
                        p[i].gameObject.SetActive(blast > 0.05f);
                        p[i].position = mouth + ahead * (2.4f * blast * along) + Vector3.up * (0.25f * along * along);
                        p[i].localScale = Vector3.one * (0.15f + 0.6f * along * blast) * (0.8f + 0.4f * Mathf.PerlinNoise(t * 9f, i));
                    }

                    break;
                }
                case MoveMotion.Lift:
                    p[0].SetPositionAndRotation(Body(0f, Mathf.Lerp(0.05f, halfHeight + 0.55f, pose.Prop), 0.15f), rotation);
                    break;
                case MoveMotion.Hypnotise:
                {
                    var hand = Body(0.2f, halfHeight * 0.45f, 0.6f);
                    var swing = Quaternion.AngleAxis(35f * Mathf.Sin(t * 3f), rotation * Vector3.forward);
                    var watch = hand + swing * Vector3.down * 0.35f;
                    Stretch(p[0], hand, watch, 0.015f);
                    p[1].SetPositionAndRotation(watch, rotation * Quaternion.Euler(90f, 0f, 0f));
                    break;
                }
                case MoveMotion.Smoke:
                {
                    var hand = Body(0.22f, halfHeight * 0.5f, 0.38f);
                    p[0].SetPositionAndRotation(hand, rotation * Quaternion.Euler(90f, 0f, 0f));
                    for (var i = 1; i < p.Count; i++)
                    {
                        var rise = (t * 0.6f + i / (p.Count - 1f)) % 1f;
                        p[i].position = hand + new Vector3(0.1f * Mathf.Sin(t + i), 0.1f + 1.1f * rise, 0f);
                        p[i].localScale = Vector3.one * (0.08f + 0.3f * rise);
                    }

                    break;
                }
                case MoveMotion.Comb:
                    p[0].SetPositionAndRotation(Body(-0.08f, 0.2f + 0.12f * Mathf.Sin(t * 5f), 0.3f), rotation);
                    break;
            }
        }

        /// <summary>A prop's parts, built once per freak and motion; null for motions with nothing to hold.</summary>
        Prop Build(MoveMotion motion, float halfHeight)
        {
            var prop = new Prop { Root = new GameObject($"Act prop: {motion}").transform };
            prop.Root.SetParent(transform, false);
            var root = prop.Root;
            void Add(PrimitiveType type, Vector3 position, Vector3 scale, Material material, Quaternion? turn = null)
            {
                var part = GreyboxShapes.Part(type, motion.ToString(), root, position, scale, material).transform;
                part.localRotation = turn ?? Quaternion.identity;
                prop.Parts.Add(part);
            }

            switch (motion)
            {
                case MoveMotion.Dive:
                case MoveMotion.Leap:
                {
                    // Stands where the jump peaks, the hoop's plane across the run.
                    var height = halfHeight + (motion == MoveMotion.Dive ? 1.3f : 1.9f);
                    const float radius = 0.8f;
                    for (var i = 0; i < k_HoopPieces; i++)
                    {
                        var a = i * Mathf.PI * 2f / k_HoopPieces;
                        Add(PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * radius, height + Mathf.Sin(a) * radius, 0f), new Vector3(0.1f, 0.3f, 0.1f),
                            i % 2 == 0 ? m_Red : m_White, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                    }

                    if (motion == MoveMotion.Leap)
                    {
                        for (var i = 0; i < 9; i++)
                        {
                            var a = i * Mathf.PI * 2f / 9f;
                            Add(PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * radius, height + Mathf.Sin(a) * radius, 0f), Vector3.one * 0.25f,
                                i % 2 == 0 ? m_Fire : m_Yellow);
                        }
                    }

                    Add(PrimitiveType.Cylinder, new Vector3(1.05f, height * 0.5f, 0f), new Vector3(0.08f, height * 0.5f, 0.08f), m_Metal);
                    Add(PrimitiveType.Cylinder, new Vector3(-1.05f, height * 0.5f, 0f), new Vector3(0.08f, height * 0.5f, 0.08f), m_Metal);
                    break;
                }
                case MoveMotion.Cycle:
                    Add(PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0.55f), new Vector3(0.7f, 0.03f, 0.7f), m_Metal);
                    Add(PrimitiveType.Cylinder, new Vector3(0f, 0.35f, -0.55f), new Vector3(0.7f, 0.03f, 0.7f), m_Metal);
                    Add(PrimitiveType.Cube, new Vector3(0f, 0.6f, 0f), new Vector3(0.06f, 0.06f, 1.1f), m_Red);
                    Add(PrimitiveType.Cube, new Vector3(0f, 0.85f, 0.5f), new Vector3(0.6f, 0.05f, 0.05f), m_Metal);
                    Add(PrimitiveType.Cube, new Vector3(0f, 0.72f, 0.5f), new Vector3(0.05f, 0.3f, 0.05f), m_Red);
                    break;
                case MoveMotion.Climb:
                    // The beard ladder behind her: she climbs it with her back to it, facing the crowd.
                    for (var side = -1; side <= 1; side += 2)
                    {
                        Add(PrimitiveType.Cube, new Vector3(side * 0.3f, 2f, -0.4f), new Vector3(0.07f, 4f, 0.07f), m_Wood);
                    }

                    for (var i = 0; i < 9; i++)
                    {
                        Add(PrimitiveType.Cube, new Vector3(0f, 0.35f + i * 0.42f, -0.4f), new Vector3(0.6f, 0.05f, 0.06f), m_Wood);
                    }

                    break;
                case MoveMotion.Tug:
                    Add(PrimitiveType.Cube, Vector3.zero, new Vector3(0.7f, 0.6f, 0.7f), m_Wood);
                    Add(PrimitiveType.Cube, Vector3.zero, Vector3.one, m_Wood);
                    break;
                case MoveMotion.Stilts:
                    Add(PrimitiveType.Cylinder, Vector3.zero, Vector3.one, m_Red);
                    Add(PrimitiveType.Cylinder, Vector3.zero, Vector3.one, m_Red);
                    break;
                case MoveMotion.Juggle:
                    Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.14f, m_Red);
                    Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.14f, m_Yellow);
                    Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.14f, m_White);
                    break;
                case MoveMotion.Throw:
                {
                    // He turns to his right; the board stands there with an apple on top, the knives land round its middle.
                    var board = new Vector3(2.6f, 1.1f, 0.9f);
                    var turn = Quaternion.Euler(0f, -70f, 0f);
                    Add(PrimitiveType.Cube, board, new Vector3(1.2f, 1.8f, 0.1f), m_Wood, turn);
                    Add(PrimitiveType.Sphere, board + Vector3.up * 1.0f, Vector3.one * 0.18f, m_Red);
                    for (var i = 0; i < k_Knives; i++)
                    {
                        var a = i * Mathf.PI * 2f / k_Knives;
                        Add(PrimitiveType.Cube, board + turn * new Vector3(Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.6f, 0.12f), new Vector3(0.04f, 0.04f, 0.3f), m_Metal, turn);
                    }

                    Add(PrimitiveType.Cube, Vector3.zero, new Vector3(0.04f, 0.04f, 0.3f), m_Metal);
                    break;
                }
                case MoveMotion.Cannon:
                {
                    var tilt = Quaternion.Euler(-50f, 0f, 0f);
                    var mouth = new Vector3(0f, 0.6f, -3f) + tilt * Vector3.up * 0.9f;
                    Add(PrimitiveType.Cylinder, new Vector3(0f, 0.6f, -3f), new Vector3(0.55f, 0.9f, 0.55f), m_Metal, tilt);
                    Add(PrimitiveType.Cylinder, new Vector3(0.4f, 0.35f, -3.1f), new Vector3(0.7f, 0.05f, 0.7f), m_Wood, Quaternion.Euler(0f, 0f, 90f));
                    Add(PrimitiveType.Cylinder, new Vector3(-0.4f, 0.35f, -3.1f), new Vector3(0.7f, 0.05f, 0.7f), m_Wood, Quaternion.Euler(0f, 0f, 90f));
                    Add(PrimitiveType.Sphere, mouth + tilt * Vector3.up * 0.2f, Vector3.one, m_Yellow);
                    Add(PrimitiveType.Cube, new Vector3(0f, 0.06f, 3f), new Vector3(1.8f, 0.12f, 1.8f), m_Mat);
                    break;
                }
                case MoveMotion.FireBreath:
                    for (var i = 0; i < 8; i++)
                    {
                        Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one, i % 3 == 0 ? m_Yellow : m_Fire);
                    }

                    break;
                case MoveMotion.NailBed:
                {
                    var top = halfHeight + 0.15f;
                    Add(PrimitiveType.Cube, new Vector3(0f, top - 0.06f, 0f), new Vector3(0.7f, 0.1f, 2f), m_Wood);
                    for (var x = -1; x <= 1; x += 2)
                    {
                        for (var z = -1; z <= 1; z += 2)
                        {
                            Add(PrimitiveType.Cube, new Vector3(x * 0.3f, (top - 0.1f) * 0.5f, z * 0.9f), new Vector3(0.07f, top - 0.1f, 0.07f), m_Wood);
                        }
                    }

                    for (var x = 0; x < 4; x++)
                    {
                        for (var z = 0; z < 10; z++)
                        {
                            Add(PrimitiveType.Cube, new Vector3(-0.27f + x * 0.18f, top + 0.05f, -0.9f + z * 0.2f), new Vector3(0.02f, 0.1f, 0.02f), m_Metal);
                        }
                    }

                    break;
                }
                case MoveMotion.Lift:
                {
                    // A huge barbell with a feather on it: "Lift the Feather".
                    var barbell = new GameObject("Barbell").transform;
                    barbell.SetParent(root, false);
                    prop.Parts.Add(barbell);
                    GreyboxShapes.Part(PrimitiveType.Cylinder, "Bar", barbell, Vector3.zero, new Vector3(0.05f, 0.9f, 0.05f), m_Metal).transform.localRotation =
                        Quaternion.Euler(0f, 0f, 90f);
                    for (var side = -1; side <= 1; side += 2)
                    {
                        GreyboxShapes.Part(PrimitiveType.Cylinder, "Weight", barbell, new Vector3(side * 0.8f, 0f, 0f), new Vector3(0.6f, 0.08f, 0.6f), m_Metal)
                            .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    }

                    GreyboxShapes.Part(PrimitiveType.Cube, "Feather", barbell, new Vector3(0f, 0.12f, 0f), new Vector3(0.04f, 0.25f, 0.01f), m_White)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
                    break;
                }
                case MoveMotion.Hypnotise:
                    Add(PrimitiveType.Cube, Vector3.zero, Vector3.one, m_Gold);
                    Add(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.16f, 0.015f, 0.16f), m_Gold);
                    break;
                case MoveMotion.Smoke:
                    Add(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.025f, 0.05f, 0.025f), m_White);
                    for (var i = 0; i < 5; i++)
                    {
                        Add(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.1f, m_Smoke);
                    }

                    break;
                case MoveMotion.Comb:
                    Add(PrimitiveType.Cube, Vector3.zero, new Vector3(0.2f, 0.05f, 0.02f), m_Red);
                    break;
                default:
                    Destroy(root.gameObject);
                    return null;
            }

            return prop;
        }

        /// <summary>Turns a unit cube or cylinder (a rope, a stilt) into a stick from <paramref name="from"/> to <paramref name="to"/>.</summary>
        static void Stretch(Transform stick, Vector3 from, Vector3 to, float thickness)
        {
            var along = to - from;
            var length = Mathf.Max(0.01f, along.magnitude);
            stick.SetPositionAndRotation((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, along / length));
            // A primitive cylinder is 2 m tall, a cube 1 m.
            stick.localScale = new Vector3(thickness, stick.GetComponent<MeshFilter>().sharedMesh.bounds.size.y > 1.5f ? length * 0.5f : length, thickness);
        }
    }
}
