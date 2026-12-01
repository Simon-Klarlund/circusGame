using CircusGame.Player;
using CircusGame.Settings;
using CircusGame.Show;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Footsteps for one player, local or remote. It listens to how far the player's transform moved (so it works for
    /// remote players too, whose controller doesn't move them), and plays wooden steps on the prep room, back room
    /// and truck floors and dirt steps everywhere else. Dirt steps also kick up a small puff of dust (GFX-7), except on
    /// the Lav graphics preset.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FootstepAudio : MonoBehaviour
    {
        const float k_StrideMetres = 1.6f;
        const float k_MinSpeed = 0.6f;
        const float k_MaxSpeed = 12f;

        static readonly Color k_DustA = new Color(0.78f, 0.66f, 0.5f, 0.45f);
        static readonly Color k_DustB = new Color(0.66f, 0.56f, 0.42f, 0.3f);

        ArtLibrary m_Art;
        FirstPersonPlayer m_Player;
        AudioSource m_Source;
        Vector3 m_LastPosition;
        float m_Travelled;

        public void Initialize(ArtLibrary art)
        {
            m_Art = art;
            m_Player = GetComponent<FirstPersonPlayer>();
            m_Source = gameObject.AddComponent<AudioSource>();
            m_Source.playOnAwake = false;
            m_Source.spatialBlend = 1f;
            m_Source.minDistance = 1.5f;
            m_Source.maxDistance = 25f;
            m_Source.rolloffMode = AudioRolloffMode.Linear;
            m_Source.volume = 0.45f;
            m_LastPosition = transform.position;
        }

        void Update()
        {
            if (m_Art == null)
            {
                return;
            }

            var position = transform.position;
            var step = position - m_LastPosition;
            m_LastPosition = position;

            var vertical = Mathf.Abs(step.y);
            step.y = 0f;
            var distance = step.magnitude;
            var speed = Time.deltaTime > 0f ? distance / Time.deltaTime : 0f;

            // Standing still, teleports, riding the truck and jumping or falling make no steps.
            if ((m_Player != null && m_Player.IsSeated) || speed < k_MinSpeed || speed > k_MaxSpeed || vertical > distance)
            {
                return;
            }

            m_Travelled += distance;
            if (m_Travelled < k_StrideMetres)
            {
                return;
            }

            m_Travelled = 0f;
            var onWood = OnWood(position);
            if (!onWood)
            {
                KickUpDust(position, step / Mathf.Max(distance, 0.001f));
            }

            var clip = ArtLibrary.Pick(onWood ? m_Art.WoodFootsteps : m_Art.Footsteps);
            if (clip != null)
            {
                m_Source.pitch = Random.Range(0.9f, 1.1f);
                m_Source.PlayOneShot(clip);
            }
        }

        void KickUpDust(Vector3 position, Vector3 direction)
        {
            if (GraphicsOptions.Quality == GraphicsQuality.Low || m_Art.DustParticle == null)
            {
                return;
            }

            ParticleFx.Burst("Step dust", position + Vector3.up * 0.05f - direction * 0.2f, Quaternion.identity, 4, new ParticleFx.Settings
            {
                Texture = m_Art.DustParticle,
                ColorA = k_DustA,
                ColorB = k_DustB,
                Lifetime = new Vector2(0.6f, 1.1f),
                Speed = new Vector2(0.15f, 0.45f),
                Size = new Vector2(0.18f, 0.32f),
                Gravity = -0.02f,
                Radius = 0.15f,
                EndSize = 2.2f,
            });
        }

        /// <summary>The plank floors: the prep room, the back room (x -8..8, z 20..29.5) and anything above ground (truck bed).</summary>
        static bool OnWood(Vector3 position)
        {
            if (ShowArena.IsInPrepRoom(position) || position.y > 0.5f)
            {
                return true;
            }

            return position.x > -8f && position.x < 8f && position.z > 20f && position.z < 29.5f;
        }
    }
}
