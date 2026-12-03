using System;
using CircusGame.Art;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// A tomato or empty beer bottle in flight. Every machine simulates its own copy for the looks; only the
    /// server's copy (with an <c>onHit</c> callback) decides who was hit. Removed after a few seconds.
    /// </summary>
    public sealed class ThrownProp : MonoBehaviour
    {
        const float k_Lifetime = 6f;
        const float k_HitRadius = 0.55f;

        ThrowableKind m_Kind;
        ulong m_Thrower;
        Action<ulong> m_OnHit;
        bool m_Done;
        float m_Age;
        Rigidbody m_Body;

        public static ThrownProp Spawn(Material material, Vector3 origin, Vector3 velocity, ThrowableKind kind, ulong thrower,
            Action<ulong> onHit, float size = 0f)
        {
            var go = GameObject.CreatePrimitive(kind == ThrowableKind.Tomato ? PrimitiveType.Sphere : PrimitiveType.Capsule);
            go.name = kind == ThrowableKind.Tomato ? "Thrown tomato" : "Thrown bottle";
            go.transform.position = origin;
            go.transform.localScale = kind == ThrowableKind.Tomato
                ? Vector3.one * (size > 0f ? size : 0.2f)
                : new Vector3(0.09f, 0.14f, 0.09f);
            if (material != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = material;
            }

            if (kind != ThrowableKind.Tomato)
            {
                DressAsCan(go, material);
            }

            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.3f;
            body.linearVelocity = velocity;
            body.angularVelocity = UnityEngine.Random.insideUnitSphere * 10f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var prop = go.AddComponent<ThrownProp>();
            prop.m_Kind = kind;
            prop.m_Thrower = thrower;
            prop.m_OnHit = onHit;
            prop.m_Body = body;
            return prop;
        }

        // The thrown bottle is an Ursul Brun beer can (#450): its generated mesh, a bit bigger so it reads in flight, and a collider of its size.
        static void DressAsCan(GameObject go, Material material)
        {
            var shaded = GeneratedMeshes.Shaded(material, Color.white, "Vehicle vertex shade");
            if (shaded == null)
            {
                return;
            }

            go.GetComponent<MeshFilter>().sharedMesh = GeneratedMeshes.Get("item beer can", ItemMeshes.BeerCan);
            go.GetComponent<Renderer>().sharedMaterial = shaded;
            go.transform.localScale = Vector3.one * 1.5f;
            if (go.TryGetComponent<CapsuleCollider>(out var capsule))
            {
                capsule.radius = 0.034f;
                capsule.height = 0.12f;
            }
        }

        /// <summary>Velocity that lands at the target after the given time, under normal gravity.</summary>
        public static Vector3 BallisticVelocity(Vector3 from, Vector3 to, float seconds)
        {
            var gravity = Physics.gravity;
            return (to - from - 0.5f * gravity * seconds * seconds) / seconds;
        }

        void FixedUpdate()
        {
            m_Age += Time.fixedDeltaTime;
            if (m_Age > k_Lifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (m_Done || m_OnHit == null)
            {
                return;
            }

            var position = transform.position;
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player == null || player.OwnerClientId == m_Thrower)
                {
                    continue;
                }

                var feet = player.transform.position;
                var closest = ClosestOnSegment(position, feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f);
                if (Vector3.Distance(position, closest) < k_HitRadius)
                {
                    m_Done = true;
                    m_OnHit(player.OwnerClientId);
                    Land();
                    return;
                }
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            var player = collision.collider.GetComponentInParent<FirstPersonPlayer>();
            if (player != null && player.OwnerClientId == m_Thrower)
            {
                // Leaving the thrower's own hand is not a landing.
                return;
            }

            // A direct hit on a player counts even if the distance check in FixedUpdate missed it between steps.
            if (!m_Done && m_OnHit != null)
            {
                if (player != null)
                {
                    m_Done = true;
                    m_OnHit(player.OwnerClientId);
                }
            }

            // Every prop only hits on the fly. A bottle lying on the floor used to keep "hitting" anyone who walked
            // past it for its whole lifetime.
            Land();
        }

        void Land()
        {
            if (m_Kind == ThrowableKind.Tomato && m_Body != null && !m_Body.isKinematic)
            {
                // Splat: flatten and stop.
                m_Body.isKinematic = true;
                transform.rotation = Quaternion.identity;
                var scale = transform.localScale;
                transform.localScale = new Vector3(scale.x * 1.8f, scale.y * 0.25f, scale.z * 1.8f);
                m_Age = Mathf.Max(m_Age, k_Lifetime - 3f);
            }

            m_Done = true;
        }

        static Vector3 ClosestOnSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude);
            return a + ab * t;
        }
    }
}
