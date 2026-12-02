using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CircusGame.Character
{
    // Sickness effects over time: coughs, splats and lost teeth. Split out of CharacterRig.cs with no change in behaviour.
    sealed partial class CharacterRig
    {
        void TickCough(float time)
        {
            if (m_Look.CoughsPerMinute > 0f)
            {
                if (m_NextCough < 0f)
                {
                    m_NextCough = time + Random.Range(0.5f, 2f);
                }
                else if (time >= m_NextCough)
                {
                    m_CoughUntil = time + k_CoughFaceSeconds;
                    if (m_Vfx.CanCough)
                    {
                        m_Vfx.Cough(m_Look.CoughStrength);
                    }
                    else
                    {
                        SpawnPuff(time, 0.12f);
                        SpawnPuff(time + 0.15f, 0.09f);
                    }

                    m_NextCough = time + 60f / m_Look.CoughsPerMinute * Random.Range(0.6f, 1.4f);
                }
            }
            else
            {
                m_NextCough = -1f;
            }

            for (var i = m_Puffs.Count - 1; i >= 0; i--)
            {
                var (puff, born) = m_Puffs[i];
                var age = time - born;
                if (puff == null || age >= k_PuffLifetime)
                {
                    if (puff != null)
                    {
                        Object.Destroy(puff.gameObject);
                    }

                    m_Puffs.RemoveAt(i);
                    continue;
                }

                if (age < 0f)
                {
                    continue;
                }

                // Grows, rises and shrinks away at the end (the grey-box material is opaque, so no fading).
                var t = age / k_PuffLifetime;
                var size = Mathf.Sin(t * Mathf.PI) * 0.4f + 0.05f;
                puff.localScale = Vector3.one * size;
                puff.position += (Vector3.up * 0.4f + puff.forward * 0.6f) * Time.deltaTime;
            }
        }

        void SpawnPuff(float born, float size)
        {
            var mouth = m_Face.TransformPoint(new Vector3(0f, -0.06f, 0.35f));
            var puff = Part(PrimitiveType.Sphere, "Cough puff", null, m_Smoke);
            puff.SetPositionAndRotation(mouth, Quaternion.LookRotation(m_Head.forward));
            puff.localScale = Vector3.one * size;
            m_Puffs.Add((puff, born));
        }

        void TickSplats(float time)
        {
            while (m_Splats.Count > 0 && (m_Splats.Peek().gameObject == null || time - m_Splats.Peek().born > k_SplatLifetime))
            {
                var old = m_Splats.Dequeue();
                if (old.gameObject != null)
                {
                    Object.Destroy(old.gameObject);
                }
            }

            if (m_Look.SplatsPerMinute <= 0f)
            {
                m_NextSplat = -1f;
                return;
            }

            if (m_NextSplat < 0f)
            {
                m_NextSplat = time + Random.Range(0.5f, 2f);
                return;
            }

            if (time < m_NextSplat)
            {
                return;
            }

            m_NextSplat = time + 60f / m_Look.SplatsPerMinute * Random.Range(0.6f, 1.4f);

            var behind = m_Owner.position - m_Owner.forward * 0.3f;
            var ground = behind.y + 0.01f;
            if (Physics.Raycast(behind + Vector3.up * 0.5f, Vector3.down, out var hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                ground = hit.point.y + 0.01f;
            }

            m_Vfx.Splat(m_Look.DiarrheaStrength, new Vector3(behind.x, ground - 0.01f, behind.z), time);
            if (m_Vfx.CanSplat)
            {
                return;
            }

            var splat = Part(PrimitiveType.Cylinder, "Splat", null, m_Splat);
            splat.position = new Vector3(behind.x, ground, behind.z);
            var size = Random.Range(0.25f, 0.45f);
            splat.localScale = new Vector3(size, 0.005f, size * Random.Range(0.7f, 1.2f));
            splat.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            m_Splats.Enqueue((splat.gameObject, time));

            while (m_Splats.Count > k_MaxSplats)
            {
                var oldest = m_Splats.Dequeue();
                if (oldest.gameObject != null)
                {
                    Object.Destroy(oldest.gameObject);
                }
            }
        }

        /// <summary>
        /// A small white tooth pops out of the mouth and rolls away on the floor. It is on the Ignore Raycast layer and
        /// ignores every CharacterController, so it never trips up a player or blocks an interaction ray.
        /// </summary>
        void SpawnLostTooth()
        {
            var mouth = m_Face.TransformPoint(new Vector3(0.012f * m_Look.MouthWidth, -0.056f, 0.17f));
            var tooth = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            tooth.name = "Lost tooth";
            tooth.transform.SetPositionAndRotation(mouth, Random.rotation);
            tooth.transform.localScale = new Vector3(0.02f, 0.015f, 0.02f);
            var layer = LayerMask.NameToLayer("Ignore Raycast");
            if (layer >= 0)
            {
                tooth.layer = layer;
            }

            var renderer = tooth.GetComponent<Renderer>();
            if (m_Tooth != null)
            {
                renderer.sharedMaterial = m_Tooth;
            }

            var collider = tooth.GetComponent<Collider>();
            foreach (var controller in Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None))
            {
                Physics.IgnoreCollision(collider, controller, true);
            }

            foreach (var ownerCollider in m_Owner.GetComponentsInChildren<Collider>())
            {
                Physics.IgnoreCollision(collider, ownerCollider, true);
            }

            var body = tooth.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = m_Head.forward * Random.Range(1.2f, 1.8f)
                + Vector3.up * Random.Range(1.4f, 2f)
                + m_Head.right * Random.Range(-0.4f, 0.4f);
            body.angularVelocity = Random.insideUnitSphere * 20f;

            Object.Destroy(tooth, k_ToothLifetime);
            m_LostTeeth.Add(tooth);
            m_Vfx.PlayToothPop(mouth);
        }

        static Vector3 Shake(float time, float seed)
        {
            const float speed = 18f;
            return new Vector3(
                Mathf.PerlinNoise(seed, time * speed) - 0.5f,
                Mathf.PerlinNoise(seed + 3f, time * speed) - 0.5f,
                Mathf.PerlinNoise(seed + 7f, time * speed) - 0.5f) * 2f;
        }
    }
}
