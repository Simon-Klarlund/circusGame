using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Extra show effects on top of the procedural show sounds: confetti over the ring when the crowd cheers, dust when
    /// it boos, a smoke puff for every smoke ring and cough, and recorded splat, glass and cymbal hits. It only listens
    /// to <see cref="ShowDirector"/> and <see cref="ShowParticipant"/> events, so the show code doesn't change.
    /// </summary>
    public sealed class ShowEffects : MonoBehaviour
    {
        const float k_Volume = 0.8f;

        ArtLibrary m_Art;
        CityPalette m_Palette;
        bool m_Subscribed;

        public void Initialize(ArtLibrary art, CityPalette palette)
        {
            m_Art = art;
            m_Palette = palette;
            ShowDirector.ReactionPlayed += OnReaction;
            ShowDirector.SmokeRingBlown += OnSmokeRing;
            ShowParticipant.LocalHit += OnLocalHit;
            m_Subscribed = true;
        }

        void OnDestroy()
        {
            if (!m_Subscribed)
            {
                return;
            }

            ShowDirector.ReactionPlayed -= OnReaction;
            ShowDirector.SmokeRingBlown -= OnSmokeRing;
            ShowParticipant.LocalHit -= OnLocalHit;
        }

        static Vector3 Stage
        {
            get
            {
                var director = ShowDirector.Instance;
                var spot = director != null ? director.StefanPosition : ShowArena.RingCenter;
                spot.y = 0f;
                return spot;
            }
        }

        void OnReaction(CrowdReaction reaction)
        {
            switch (reaction)
            {
                case CrowdReaction.Cheer:
                case CrowdReaction.Applause:
                    Confetti(reaction == CrowdReaction.Cheer ? 140 : 80);
                    break;
                case CrowdReaction.Wave:
                case CrowdReaction.Encore:
                    Confetti(200);
                    break;
                case CrowdReaction.Boo:
                    Dust(Stage, 40);
                    break;
                case CrowdReaction.Cough:
                    Smoke(Stage + Vector3.up * 1.7f, Vector3.up, 18);
                    break;
                case CrowdReaction.Splat:
                    Play(m_Art.SplatSounds, Stage + Vector3.up);
                    break;
                case CrowdReaction.Clonk:
                    Play(m_Art.GlassSounds, Stage + Vector3.up);
                    break;
                case CrowdReaction.Cymbal:
                    Play(m_Art.CymbalSounds, ShowArena.RingCenter + Vector3.up * 2f);
                    Sparks(ShowArena.RingCenter + Vector3.up * 3f);
                    break;
            }
        }

        void OnSmokeRing(Vector3 origin, Vector3 direction)
        {
            Smoke(origin, direction, 12);
        }

        void OnLocalHit(ThrowableKind kind)
        {
            var listener = Camera.main != null ? Camera.main.transform.position : Stage;
            Play(kind == ThrowableKind.Tomato ? m_Art.SplatSounds : m_Art.GlassSounds, listener);
        }

        void Confetti(int count)
        {
            var colours = m_Palette.Facades;
            var a = colours.Length > 0 ? colours[Random.Range(0, colours.Length)] : Color.white;
            var b = colours.Length > 1 ? colours[Random.Range(0, colours.Length)] : Color.yellow;
            ParticleFx.Burst("Confetti", ShowArena.RingCenter + Vector3.up * 7f, Quaternion.identity, count, new ParticleFx.Settings
            {
                Texture = m_Art.ConfettiParticle,
                ColorA = a * 1.3f,
                ColorB = b * 1.3f,
                Lifetime = new Vector2(2.5f, 4f),
                Speed = new Vector2(2f, 5f),
                Size = new Vector2(0.08f, 0.16f),
                Gravity = 0.25f,
                Radius = 1.5f,
                EndSize = 1f,
            });
        }

        void Dust(Vector3 position, int count)
        {
            ParticleFx.Burst("Boo dust", position + Vector3.up * 0.2f, Quaternion.identity, count, new ParticleFx.Settings
            {
                Texture = m_Art.DustParticle,
                ColorA = new Color(0.75f, 0.62f, 0.45f, 0.6f),
                ColorB = new Color(0.60f, 0.50f, 0.38f, 0.5f),
                Lifetime = new Vector2(1.2f, 2f),
                Speed = new Vector2(0.5f, 1.5f),
                Size = new Vector2(0.6f, 1.2f),
                Gravity = -0.02f,
                Radius = 1.2f,
                EndSize = 2f,
            });
        }

        void Smoke(Vector3 position, Vector3 direction, int count)
        {
            var rotation = direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction) : Quaternion.identity;
            ParticleFx.Burst("Smoke puff", position, rotation, count, new ParticleFx.Settings
            {
                Texture = m_Art.SmokeParticle,
                ColorA = new Color(0.92f, 0.92f, 0.95f, 0.55f),
                ColorB = new Color(0.80f, 0.82f, 0.86f, 0.4f),
                Lifetime = new Vector2(1.5f, 2.5f),
                Speed = new Vector2(0.2f, 0.7f),
                Size = new Vector2(0.25f, 0.5f),
                Gravity = -0.03f,
                Radius = 0.15f,
                EndSize = 3f,
            });
        }

        void Sparks(Vector3 position)
        {
            ParticleFx.Burst("Cymbal sparks", position, Quaternion.identity, 30, new ParticleFx.Settings
            {
                Texture = m_Art.SparkParticle,
                ColorA = new Color(1f, 0.85f, 0.45f),
                ColorB = new Color(1f, 0.65f, 0.25f),
                Lifetime = new Vector2(0.4f, 0.8f),
                Speed = new Vector2(3f, 6f),
                Size = new Vector2(0.1f, 0.25f),
                Gravity = 0.6f,
                Radius = 0.2f,
                EndSize = 0.5f,
            });
        }

        static void Play(AudioClip[] clips, Vector3 position)
        {
            var clip = ArtLibrary.Pick(clips);
            if (clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, position, k_Volume);
            }
        }
    }
}
