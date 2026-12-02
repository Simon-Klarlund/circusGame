using CircusGame.Art;
using CircusGame.Audio;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>
    /// The feel of raising the big top, on every machine from the synced <see cref="LotSetupNetwork.Workers"/>: while
    /// the crew raises it, mallets knock pegs in at the stakes in a steady beat with a dust puff each (POL-30), and a
    /// raising local player's camera jolts on every knock. When the tent stands there is a fanfare, confetti from the
    /// peak, a ring of dust round the poles, and the string of bulbs between the poles (built by NightLights) lights up
    /// span by span round the ring; while the tent isn't up the bulbs are hidden, so they don't hang in the air (POL-31).
    /// Local only, sends nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TentRaiseFx : MonoBehaviour
    {
        const float k_Beat = 0.55f;
        const float k_StakeRadius = 14f;
        const int k_Stakes = 12;
        const float k_JoltDegrees = 1.2f;
        const float k_LightsSeconds = 1.5f;

        static readonly Color k_Dust = new Color(0.72f, 0.60f, 0.44f, 0.6f);

        LotSetupNetwork m_Network;
        LotSetupInteractor m_Interactor;
        ArtLibrary m_Art;
        float m_NextHit;
        float m_Jolt;
        Transform m_Festoon;
        float m_LightsStart = -10f;

        void Start()
        {
            m_Network = GetComponent<LotSetupNetwork>();
            m_Interactor = GetComponent<LotSetupInteractor>();
            m_Art = ArtLibrary.Load();
            if (m_Network != null)
            {
                m_Network.Changed += OnChanged;
            }
        }

        void OnDestroy()
        {
            if (m_Network != null)
            {
                m_Network.Changed -= OnChanged;
            }
        }

        void Update()
        {
            var raising = m_Network != null && m_Network.IsOnline && m_Network.Workers > 0 && m_Network.Setup.Step == LotStep.RaiseTent;
            if (raising && Time.time >= m_NextHit)
            {
                // More hands knock faster, like the raise itself.
                m_NextHit = Time.time + k_Beat / Mathf.Max(1, m_Network.Workers);
                Hit();
            }

            UpdateFestoon();

            var local = FirstPersonPlayer.Local;
            if (local != null)
            {
                m_Jolt = Mathf.MoveTowards(m_Jolt, 0f, Time.deltaTime * 12f);
                local.ShakeRoll = m_Jolt;
            }
        }

        void UpdateFestoon()
        {
            if (m_Festoon == null)
            {
                var found = GameObject.Find("Festoon lights");
                m_Festoon = found != null ? found.transform : null;
                if (m_Festoon == null)
                {
                    return;
                }
            }

            var setup = m_Network != null && m_Network.IsOnline ? m_Network.Setup : null;
            var tentDown = setup != null && setup.IsActive && !setup.TentUp;
            var lit = tentDown ? 0f : Mathf.Clamp01((Time.time - m_LightsStart) / k_LightsSeconds);
            var count = m_Festoon.childCount;
            for (var i = 0; i < count; i++)
            {
                var child = m_Festoon.GetChild(i).gameObject;
                var on = i < lit * count + 0.5f;
                if (child.activeSelf != on)
                {
                    child.SetActive(on);
                }
            }
        }

        void Hit()
        {
            var angle = Random.Range(0, k_Stakes) * Mathf.PI * 2f / k_Stakes;
            var stake = LotSpots.TentSpot + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * k_StakeRadius;
            SpatialSound.PlayAt(LotSounds.PegHit, stake, 0.8f, 3f, 40f, Random.Range(0.9f, 1.1f));
            Dust(stake, 6, 0.6f);
            if (m_Interactor != null && m_Interactor.IsWorking)
            {
                m_Jolt = Random.value < 0.5f ? k_JoltDegrees : -k_JoltDegrees;
            }
        }

        void OnChanged(LotStep before)
        {
            if (before != LotStep.RaiseTent || m_Network.Setup.Step == LotStep.RaiseTent || !m_Network.Setup.TentUp)
            {
                return;
            }

            m_LightsStart = Time.time;
            SpatialSound.PlayAt(LotSounds.Fanfare, LotSpots.TentSpot + Vector3.up * 6f, 1f, 15f, 120f);
            for (var i = 0; i < k_Stakes; i++)
            {
                var angle = i * Mathf.PI * 2f / k_Stakes;
                Dust(LotSpots.TentSpot + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * k_StakeRadius, 10, 1.2f);
            }

            if (m_Art == null)
            {
                return;
            }

            ParticleFx.Burst("Tent up confetti", LotSpots.TentSpot + Vector3.up * 13f, Quaternion.identity, 220, new ParticleFx.Settings
            {
                Texture = m_Art.ConfettiParticle,
                ColorA = new Color(1f, 0.35f, 0.3f),
                ColorB = new Color(1f, 0.9f, 0.5f),
                Lifetime = new Vector2(3f, 5f),
                Speed = new Vector2(3f, 7f),
                Size = new Vector2(0.1f, 0.2f),
                Gravity = 0.25f,
                Radius = 2f,
                EndSize = 1f,
            });
        }

        void Dust(Vector3 position, int count, float size)
        {
            if (m_Art == null)
            {
                return;
            }

            ParticleFx.Burst("Peg dust", position + Vector3.up * 0.15f, Quaternion.identity, count, new ParticleFx.Settings
            {
                Texture = m_Art.DustParticle,
                ColorA = k_Dust,
                ColorB = k_Dust * 0.85f,
                Lifetime = new Vector2(0.8f, 1.5f),
                Speed = new Vector2(0.4f, 1.2f),
                Size = new Vector2(size * 0.5f, size),
                Gravity = -0.02f,
                Radius = 0.4f,
                EndSize = 2f,
            });
        }
    }
}
