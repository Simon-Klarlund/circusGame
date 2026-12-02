using System.Collections.Generic;
using CircusGame.Character;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The audience: simple people with faces, hats and coloured coats on the benches that show the hype without a bar (docs/milestone-2.md, section 7).
    /// Local graphics only; driven by the replicated hype and the server's reaction events.
    /// </summary>
    public sealed class AudienceCrowd : MonoBehaviour
    {
        /// <summary>Hides the whole audience, for example while the lot is empty and the tent isn't up yet (CH-6).</summary>
        public static bool Hidden { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetHidden() => Hidden = false;

        /// <summary>
        /// How many seats (from the first) hold someone: during the pre-show and its show exactly the people let in
        /// (#351), otherwise every seat. Pickpocketing only works on these.
        /// </summary>
        public static int PresentCount()
        {
            var preShow = CircusGame.PreShow.PreShowNetwork.Current;
            return preShow != null && (preShow.IsActive || (preShow.IsFinished && preShow.Crowd.Inside > 0))
                ? preShow.Crowd.Inside : int.MaxValue;
        }

        // Faded poster colours for coats and dresses (GFX-17), so the benches read as a crowd of different people.
        static readonly Color[] k_Colors =
        {
            new Color(0.62f, 0.26f, 0.20f), // brick
            new Color(0.78f, 0.60f, 0.26f), // mustard
            new Color(0.24f, 0.42f, 0.44f), // teal
            new Color(0.38f, 0.42f, 0.26f), // olive
            new Color(0.22f, 0.27f, 0.42f), // navy
            new Color(0.70f, 0.64f, 0.52f), // cream
            new Color(0.45f, 0.30f, 0.42f), // plum
            new Color(0.36f, 0.33f, 0.31f), // charcoal
        };

        sealed class Member
        {
            public Transform Body;
            public Vector3 Seat;
            public float Phase;
            public float Speed;
            public bool LeavesWhenHostile;
            public bool Whistler;
            public float Angle;
        }

        const float k_WaveSeconds = 3.5f;
        const float k_FaintSeconds = 3.5f;

        readonly List<Member> m_Members = new List<Member>();
        Material m_BaseMaterial;
        Material m_TomatoMaterial;
        Material m_FlowerMaterial;
        CrowdReaction? m_Reaction;
        float m_ReactionUntil;
        float m_ThrowTimer;
        float m_WaveStartedAt = -100f;
        float m_FaintUntil;
        int m_FaintIndex = -1;

        public void Initialize(Material baseMaterial)
        {
            m_BaseMaterial = baseMaterial;
            m_TomatoMaterial = GreyboxShapes.Tinted(baseMaterial, new Color(0.85f, 0.18f, 0.12f), "Audience tomato");
            m_FlowerMaterial = GreyboxShapes.Tinted(baseMaterial, new Color(0.95f, 0.85f, 0.25f), "Audience flower");

            var materials = new Material[k_Colors.Length];
            for (var i = 0; i < k_Colors.Length; i++)
            {
                materials[i] = GreyboxShapes.Tinted(baseMaterial, k_Colors[i], $"Audience {i}");
            }

            var random = new System.Random(7);
            for (var i = 0; i < ShowArena.AudienceSeats.Count; i++)
            {
                var seat = ShowArena.AudienceSeats[i];
                var root = new GameObject($"Audience {i}").transform;
                root.SetParent(transform, false);
                root.position = seat;
                var toRing = ShowArena.RingCenter - seat;
                toRing.y = 0f;
                root.rotation = Quaternion.LookRotation(toRing);

                var height = 0.75f + (float)random.NextDouble() * 0.2f;
                var width = 0.44f + (float)random.NextDouble() * 0.16f;
                GreyboxShapes.Part(PrimitiveType.Capsule, "Body", root, new Vector3(0f, height * 0.5f, 0f),
                    new Vector3(width, height * 0.5f, width * 0.85f), materials[random.Next(materials.Length)]);
                NpcFace.Build(root, new Vector3(0f, height + 0.15f, 0f), 0.17f, baseMaterial, NpcFace.RandomStyle(random), true);

                m_Members.Add(new Member
                {
                    Body = root,
                    Seat = seat,
                    Phase = (float)random.NextDouble() * 10f,
                    Speed = 0.8f + (float)random.NextDouble() * 0.6f,
                    LeavesWhenHostile = random.NextDouble() < 0.3,
                    Whistler = random.NextDouble() < 0.35,
                    Angle = Mathf.Atan2(seat.z - ShowArena.RingCenter.z, seat.x - ShowArena.RingCenter.x),
                });
            }
        }

        public void React(CrowdReaction reaction)
        {
            switch (reaction)
            {
                case CrowdReaction.Gasp:
                case CrowdReaction.Laugh:
                case CrowdReaction.Ooh:
                case CrowdReaction.Cheer:
                case CrowdReaction.Boo:
                case CrowdReaction.Chant:
                case CrowdReaction.Whistle:
                    m_Reaction = reaction;
                    m_ReactionUntil = Time.time + (reaction == CrowdReaction.Laugh ? 1.6f : 0.9f);
                    break;
                case CrowdReaction.Encore:
                    m_Reaction = reaction;
                    m_ReactionUntil = Time.time + 3f;
                    break;
                // The wave and a faint run on their own clocks, so a cheer on top doesn't cut them short (SB-14).
                case CrowdReaction.Wave:
                    m_WaveStartedAt = Time.time;
                    break;
                case CrowdReaction.Faint:
                    if (m_Members.Count > 0)
                    {
                        m_FaintIndex = Random.Range(0, m_Members.Count);
                        m_FaintUntil = Time.time + k_FaintSeconds;
                    }

                    break;
            }
        }

        void Update()
        {
            var director = ShowDirector.Instance;
            var inShow = director != null && director.InShow && director.Phase != ShowPhase.PrepRoom;
            var mood = inShow ? director.Mood : CrowdMood.Murmur;
            var time = Time.time;
            var reaction = time < m_ReactionUntil ? m_Reaction : null;

            var waveT = (time - m_WaveStartedAt) / k_WaveSeconds;
            var waveFront = waveT >= 0f && waveT <= 1f ? -Mathf.PI + waveT * 2f * Mathf.PI * 1.15f : float.NaN;

            var present = PresentCount();

            for (var index = 0; index < m_Members.Count; index++)
            {
                var member = m_Members[index];
                var gone = Hidden || index >= present || (inShow && mood == CrowdMood.Hostile && member.LeavesWhenHostile);
                if (member.Body.gameObject.activeSelf == gone)
                {
                    member.Body.gameObject.SetActive(!gone);
                }

                if (gone)
                {
                    continue;
                }

                var t = time * member.Speed + member.Phase;
                var lift = 0f;
                var lean = 0f;
                var shake = 0f;
                var stand = 1f;

                switch (mood)
                {
                    case CrowdMood.Hostile: lean = -5f; break;
                    case CrowdMood.Murmur: lean = Mathf.Sin(t * 0.8f) * 4f; break;
                    case CrowdMood.Applause: lift = Mathf.Abs(Mathf.Sin(t * 6f)) * 0.05f; break;
                    case CrowdMood.Cheer: lift = Mathf.Abs(Mathf.Sin(t * 5f)) * 0.25f; break;
                    case CrowdMood.Ovation: lift = Mathf.Abs(Mathf.Sin(t * 5f)) * 0.3f; stand = 1.25f; break;
                }

                if (!inShow)
                {
                    lift = 0f;
                    lean = Mathf.Sin(t * 0.5f) * 3f;
                }

                switch (reaction)
                {
                    case CrowdReaction.Gasp: lean = -18f; break;
                    case CrowdReaction.Laugh: shake = Mathf.Sin(t * 30f) * 8f; lean = 12f * Mathf.Abs(Mathf.Sin(t * 3f)); break;
                    case CrowdReaction.Ooh:
                    case CrowdReaction.Cheer: lift = Mathf.Max(lift, Mathf.Abs(Mathf.Sin(t * 7f)) * 0.4f); break;
                    case CrowdReaction.Boo: lean = -10f; shake = Mathf.Sin(t * 12f) * 5f; break;
                    // Counting together: everyone pumps on the same beat, not on their own phase.
                    case CrowdReaction.Chant: lift = Mathf.Max(lift, Mathf.Sin(time * 9f) > 0.3f ? 0.22f : 0f); break;
                    case CrowdReaction.Whistle:
                        if (member.Whistler)
                        {
                            stand = Mathf.Max(stand, 1.3f);
                            lean = -6f;
                        }

                        break;
                    case CrowdReaction.Encore:
                        stand = Mathf.Max(stand, 1.2f);
                        lift = Mathf.Max(lift, Mathf.Abs(Mathf.Sin(time * 8f)) * 0.15f);
                        break;
                }

                if (!float.IsNaN(waveFront))
                {
                    var gap = Mathf.Abs(Mathf.DeltaAngle(member.Angle * Mathf.Rad2Deg, waveFront * Mathf.Rad2Deg));
                    var up = Mathf.Clamp01(1f - gap / 35f);
                    lift = Mathf.Max(lift, up * 0.6f);
                    stand = Mathf.Max(stand, 1f + up * 0.35f);
                }

                if (index == m_FaintIndex && time < m_FaintUntil)
                {
                    // Tips over backwards and lies there for a moment.
                    var fall = Mathf.Clamp01((k_FaintSeconds - (m_FaintUntil - time)) / 0.35f);
                    lean = -80f * fall;
                    lift = 0f;
                    shake = 0f;
                    stand = 1f;
                }

                var toRing = ShowArena.RingCenter - member.Seat;
                toRing.y = 0f;
                member.Body.SetPositionAndRotation(member.Seat + Vector3.up * lift,
                    Quaternion.LookRotation(toRing) * Quaternion.Euler(lean, 0f, shake));
                member.Body.localScale = new Vector3(1f, stand, 1f);
            }

            if (inShow)
            {
                ThrowThings(mood);
            }
        }

        /// <summary>Tomatoes fly at a bad show; flowers at a great one.</summary>
        void ThrowThings(CrowdMood mood)
        {
            if (mood != CrowdMood.Hostile && mood != CrowdMood.Ovation)
            {
                return;
            }

            m_ThrowTimer -= Time.deltaTime;
            if (m_ThrowTimer > 0f || m_Members.Count == 0)
            {
                return;
            }

            m_ThrowTimer = Random.Range(0.8f, 2f);
            var thrower = m_Members[Random.Range(0, m_Members.Count)];
            var origin = thrower.Seat + Vector3.up * 1.2f;
            var target = ShowArena.RingCenter + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
            var velocity = ThrownProp.BallisticVelocity(origin, target, 1.2f);
            ThrownProp.Spawn(mood == CrowdMood.Hostile ? m_TomatoMaterial : m_FlowerMaterial, origin, velocity,
                ThrowableKind.Tomato, ulong.MaxValue, null, 0.25f);
        }
    }
}
