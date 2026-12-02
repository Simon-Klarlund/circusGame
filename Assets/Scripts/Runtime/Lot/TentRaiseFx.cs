using CircusGame.Art;
using CircusGame.Audio;
using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Lot
{
    /// <summary>
    /// The feel of raising the big top, on every machine from the synced <see cref="LotSetupNetwork.Workers"/>: while
    /// the crew raises it, mallets knock pegs in at the stakes in a steady beat with a dust puff each (POL-30), and a
    /// raising local player's camera jolts on every knock. When the tent stands there is a fanfare, confetti from the
    /// peak, a ring of dust round the poles, and the string of bulbs between the poles (built by NightLights) lights up
    /// span by span round the ring; while the tent isn't up the bulbs are hidden, so they don't hang in the air (POL-31).
    /// Players holding E also get a beat ring: a click on the knock gives a bigger knock, dust and jolt. It is only for
    /// the feel; the raise speed never changes (LOT-5b). When the tent stands, nearby players glance up at it for a
    /// second (POL-31). Local only, sends nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TentRaiseFx : MonoBehaviour
    {
        const float k_Beat = 0.55f;
        const float k_StakeRadius = 14f;
        const int k_Stakes = 12;
        const float k_JoltDegrees = 1.2f;
        const float k_LightsSeconds = 1.5f;
        const float k_BeatWindow = 0.1f;
        const float k_GlanceSeconds = 1f;
        const float k_GlanceRange = 35f;

        static readonly Color k_Dust = new Color(0.72f, 0.60f, 0.44f, 0.6f);

        LotSetupNetwork m_Network;
        LotSetupInteractor m_Interactor;
        ArtLibrary m_Art;
        float m_NextHit;
        Transform m_Festoon;
        float m_LightsStart = -10f;
        float m_LastHit = -10f;
        float m_PerfectAt = -10f;
        InputAction m_Swing;
        GUIStyle m_BeatStyle;

        void Start()
        {
            m_Network = GetComponent<LotSetupNetwork>();
            m_Interactor = GetComponent<LotSetupInteractor>();
            m_Art = ArtLibrary.Load();
            var actions = InputSystem.actions;
            m_Swing = actions != null ? actions.FindAction("Player/Attack") : null;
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

            if (raising && Working && m_Swing != null && m_Swing.WasPressedThisFrame()
                && Mathf.Min(Time.time - m_LastHit, m_NextHit - Time.time) <= k_BeatWindow && Time.time - m_PerfectAt > k_Beat * 0.5f)
            {
                PerfectHit();
            }

            UpdateFestoon();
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

        bool Working => m_Interactor != null && m_Interactor.IsWorking;

        /// <summary>A swing right on the knock: louder, dustier and a harder jolt, at the local player's feet.</summary>
        void PerfectHit()
        {
            m_PerfectAt = Time.time;
            var local = FirstPersonPlayer.Local;
            if (local == null)
            {
                return;
            }

            var feet = local.transform.position + local.transform.forward * 0.8f;
            SpatialSound.PlayAt(LotSounds.PegHit, feet, 1f, 2f, 30f, 0.8f);
            Dust(feet, 14, 1f);
            local.ShakeRoll = Random.value < 0.5f ? k_JoltDegrees * 2f : -k_JoltDegrees * 2f;
        }

        void OnGUI()
        {
            if (!Working || m_Swing == null || m_Network == null || m_Network.Setup.Step != LotStep.RaiseTent)
            {
                return;
            }

            UiTheme.BeginScaled();
            var centre = new Vector2(UiTheme.Width * 0.5f, UiTheme.Height * 0.5f - 90f);
            var span = Mathf.Max(0.01f, m_NextHit - m_LastHit);
            var phase = Mathf.Clamp01((Time.time - m_LastHit) / span);
            var previous = GUI.color;
            const float target = 26f;

            // A ring that closes in on the dot; click when they meet.
            var ring = Mathf.Lerp(90f, target, phase);
            GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, 0.25f + 0.5f * phase);
            GUI.DrawTexture(new Rect(centre.x - ring * 0.5f, centre.y - ring * 0.5f, ring, ring), UiTheme.SoftDot);
            var perfect = Time.time - m_PerfectAt < 0.35f;
            GUI.color = perfect ? UiTheme.PrintYellow : new Color(UiTheme.Paper.r, UiTheme.Paper.g, UiTheme.Paper.b, 0.9f);
            var dot = perfect ? target * 1.4f : target;
            GUI.DrawTexture(new Rect(centre.x - dot * 0.5f, centre.y - dot * 0.5f, dot, dot), UiTheme.SoftDot);
            GUI.color = previous;

            m_BeatStyle ??= UiTheme.HudStyle(13, UiTheme.Paper, TextAnchor.MiddleCenter);
            UiTheme.Shadowed(new Rect(centre.x - 150f, centre.y + 26f, 300f, 20f), perfect ? "Bang on the beat!" : "Click on the knock", m_BeatStyle, 1f);
        }

        void Hit()
        {
            m_LastHit = Time.time;
            var angle = Random.Range(0, k_Stakes) * Mathf.PI * 2f / k_Stakes;
            var stake = LotSpots.TentSpot + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * k_StakeRadius;
            SpatialSound.PlayAt(LotSounds.PegHit, stake, 0.8f, 3f, 40f, Random.Range(0.9f, 1.1f));
            Dust(stake, 6, 0.6f);
            var local = FirstPersonPlayer.Local;
            if (local != null && m_Interactor != null && m_Interactor.IsWorking)
            {
                local.ShakeRoll = Random.value < 0.5f ? k_JoltDegrees : -k_JoltDegrees;
            }
        }

        void OnChanged(LotStep before)
        {
            if (before != LotStep.RaiseTent || m_Network.Setup.Step == LotStep.RaiseTent || !m_Network.Setup.TentUp)
            {
                return;
            }

            m_LightsStart = Time.time;
            var local = FirstPersonPlayer.Local;
            if (local != null && Vector3.Distance(local.transform.position, LotSpots.TentSpot) < k_GlanceRange)
            {
                local.GlanceAt(LotSpots.TentSpot + Vector3.up * 11f, k_GlanceSeconds);
            }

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
