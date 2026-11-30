using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The audience: grey capsules on the benches that show the hype without a bar (docs/milestone-2.md, section 7).
    /// Local graphics only; driven by the replicated hype and the server's reaction events.
    /// </summary>
    public sealed class AudienceCrowd : MonoBehaviour
    {
        static readonly Color[] k_Colors =
        {
            new Color(0.55f, 0.55f, 0.58f), new Color(0.62f, 0.58f, 0.52f), new Color(0.48f, 0.52f, 0.56f),
            new Color(0.66f, 0.60f, 0.60f), new Color(0.52f, 0.50f, 0.46f),
        };

        sealed class Member
        {
            public Transform Body;
            public Vector3 Seat;
            public float Phase;
            public float Speed;
            public bool LeavesWhenHostile;
        }

        readonly List<Member> m_Members = new List<Member>();
        Material m_BaseMaterial;
        Material m_TomatoMaterial;
        Material m_FlowerMaterial;
        CrowdReaction? m_Reaction;
        float m_ReactionUntil;
        float m_ThrowTimer;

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
                GreyboxShapes.Part(PrimitiveType.Capsule, "Body", root, new Vector3(0f, height * 0.5f, 0f),
                    new Vector3(0.5f, height * 0.5f, 0.5f), materials[random.Next(materials.Length)]);
                GreyboxShapes.Part(PrimitiveType.Sphere, "Head", root, new Vector3(0f, height + 0.15f, 0f), Vector3.one * 0.32f,
                    materials[random.Next(materials.Length)]);

                m_Members.Add(new Member
                {
                    Body = root,
                    Seat = seat,
                    Phase = (float)random.NextDouble() * 10f,
                    Speed = 0.8f + (float)random.NextDouble() * 0.6f,
                    LeavesWhenHostile = random.NextDouble() < 0.3,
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
                    m_Reaction = reaction;
                    m_ReactionUntil = Time.time + (reaction == CrowdReaction.Laugh ? 1.6f : 0.9f);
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

            foreach (var member in m_Members)
            {
                var gone = inShow && mood == CrowdMood.Hostile && member.LeavesWhenHostile;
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
