using CircusGame.Art;
using CircusGame.Audio;
using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>
    /// The feel of raising the big top, on every machine from the synced <see cref="LotSetupNetwork.Workers"/>: while
    /// the crew raises it, mallets knock pegs in at the stakes in a steady beat with a dust puff each (POL-30), and a
    /// raising local player's camera jolts on every knock. When the tent stands there is a fanfare, confetti from the
    /// peak, a ring of dust round the poles, and the string of bulbs between the poles (built by NightLights) lights up
    /// span by span round the ring; while the tent isn't up the bulbs are hidden, so they don't hang in the air (POL-31).
    /// The knocks follow the one shared beat (<see cref="PegHammering"/> on <see cref="LotSetupNetwork.BeatClock"/>), and
    /// near the tent a beat ring closes on a dot: a click on the beat gives a bigger knock, dust and jolt at once, while the
    /// host judges the click and makes a good one count as one more worker (LOT-5b). When the tent stands, nearby players glance up at it for a
    /// second (POL-31). Local only, sends nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TentRaiseFx : MonoBehaviour
    {
        const float k_StakeRadius = 14f;
        const int k_Stakes = 12;
        const float k_JoltDegrees = 1.2f;
        const float k_LightsSeconds = 1.5f;
        const float k_GlanceSeconds = 1f;
        const float k_GlanceRange = 35f;

        static readonly Color k_Dust = new Color(0.72f, 0.60f, 0.44f, 0.6f);

        readonly int[] m_PegHits = new int[LotSetup.PegCorners];

        LotSetupNetwork m_Network;
        LotSetupInteractor m_Interactor;
        ArtLibrary m_Art;
        float m_PrevPhase;
        Transform m_Festoon;
        float m_LightsStart = -10f;
        float m_PerfectAt = -10f;
        float m_SwingAt = -10f;
        Transform m_Mallet;
        GUIStyle m_BeatStyle;

        void Start()
        {
            m_Network = GetComponent<LotSetupNetwork>();
            m_Interactor = GetComponent<LotSetupInteractor>();
            m_Art = ArtLibrary.Load();
            if (m_Network != null)
            {
                m_Network.Changed += OnChanged;
            }

            if (m_Interactor != null)
            {
                m_Interactor.Swung += OnSwung;
            }
        }

        void OnDestroy()
        {
            if (m_Mallet != null)
            {
                Destroy(m_Mallet.gameObject);
            }

            if (m_Network != null)
            {
                m_Network.Changed -= OnChanged;
            }

            if (m_Interactor != null)
            {
                m_Interactor.Swung -= OnSwung;
            }
        }

        void Update()
        {
            var raising = m_Network != null && m_Network.IsOnline && m_Network.Workers > 0 && m_Network.Setup.Step == LotStep.RaiseTent;
            // One knock per shared beat, on every machine.
            var phase = m_Network != null ? PegHammering.BeatPhase(m_Network.BeatClock) : 0f;
            if (raising && phase < m_PrevPhase)
            {
                Hit();
            }

            m_PrevPhase = phase;
            UpdateFestoon();
            UpdateMallet();
        }

        /// <summary>The local player's mallet (#473): in the hands while the beat ring shows, and it swings on every click.</summary>
        void UpdateMallet()
        {
            var local = FirstPersonPlayer.Local;
            var camera = local != null ? local.ViewCamera : null;
            var show = m_Interactor != null && m_Interactor.ShowsBeat && camera != null && camera.isActiveAndEnabled && camera.transform.IsChildOf(local.transform);
            if (!show)
            {
                if (m_Mallet != null && m_Mallet.gameObject.activeSelf)
                {
                    m_Mallet.gameObject.SetActive(false);
                }

                return;
            }

            if (m_Mallet == null && !BuildMallet())
            {
                return;
            }

            if (m_Mallet.parent != camera.transform)
            {
                m_Mallet.SetParent(camera.transform, false);
            }

            m_Mallet.gameObject.SetActive(true);
            var swing = Mathf.Clamp01((Time.time - m_SwingAt) / 0.25f);
            m_Mallet.localPosition = new Vector3(0.28f, -0.32f, 0.5f);
            m_Mallet.localRotation = Quaternion.Euler(-15f + Mathf.Sin(swing * Mathf.PI) * 75f, 0f, 0f);
        }

        bool BuildMallet()
        {
            var shader = MaterialGuard.UsableOrNull(Shader.Find("Universal Render Pipeline/Lit")) ?? MaterialGuard.UsableOrNull(Shader.Find("Universal Render Pipeline/Unlit"));
            if (shader == null)
            {
                return false;
            }

            m_Mallet = new GameObject("Mallet in hands").transform;
            AddMalletPart(PrimitiveType.Cylinder, "Handle", new Vector3(0f, 0.17f, 0f), new Vector3(0.035f, 0.17f, 0.035f), new Color(0.45f, 0.32f, 0.22f), shader);
            AddMalletPart(PrimitiveType.Cube, "Head", new Vector3(0f, 0.37f, 0f), new Vector3(0.2f, 0.1f, 0.1f), new Color(0.35f, 0.35f, 0.37f), shader);
            return true;
        }

        void AddMalletPart(PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color, Shader shader)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            Destroy(part.GetComponent<Collider>()); // must never block the interact raycasts
            part.transform.SetParent(m_Mallet, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var material = new Material(shader) { name = "Mallet " + name };
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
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

        /// <summary>The local click: instant feel only. A swing on the beat is louder, dustier and jolts harder; a miss is a dull thunk.</summary>
        void OnSwung(bool onBeat)
        {
            m_SwingAt = Time.time;
            var local = FirstPersonPlayer.Local;
            if (local == null)
            {
                return;
            }

            var feet = local.transform.position + local.transform.forward * 0.8f;
            // Mashing gets the dull thunk, like the host's minimum gap between good hits.
            if (!onBeat || Time.time - m_PerfectAt < PegHammering.MinGapSeconds)
            {
                SpatialSound.PlayAt(LotSounds.PegHit, feet, 0.4f, 2f, 30f, 0.6f);
                return;
            }

            m_PerfectAt = Time.time;
            SpatialSound.PlayAt(LotSounds.PegHit, feet, 1f, 2f, 30f, 0.8f);
            Dust(feet, 14, 1f);
            local.ShakeRoll = Random.value < 0.5f ? k_JoltDegrees * 2f : -k_JoltDegrees * 2f;
        }

        void OnGUI()
        {
            if (m_Network == null || m_Interactor == null || !m_Interactor.ShowsBeat)
            {
                return;
            }

            UiTheme.BeginScaled();
            var centre = new Vector2(UiTheme.Width * 0.5f, UiTheme.Height * 0.5f - 90f);
            var phase = PegHammering.BeatPhase(m_Network.BeatClock);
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
            UiTheme.Shadowed(new Rect(centre.x - 180f, centre.y + 26f, 360f, 20f), perfect ? "Bang on the beat!" : m_Interactor.PromptIsPeg ? LotSetupTexts.PegHint : LotSetupTexts.HammerHint, m_BeatStyle, 1f);
        }

        void Hit()
        {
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

        /// <summary>A knock the host counted on a corner peg (#451): a thud and dust at the peg on every machine; a driven peg puffs bigger.</summary>
        void PegFeedback()
        {
            var setup = m_Network.Setup;
            for (var i = 0; i < LotSetup.PegCorners; i++)
            {
                var hits = setup.PegHits(i);
                // Only a single new knock: a late joiner's or the debug finish's jump to a full set stays quiet.
                if (hits == m_PegHits[i] + 1 && m_Network.IsOnline)
                {
                    var at = LotSpots.PegCorner(i, setup.Tuning);
                    SpatialSound.PlayAt(LotSounds.PegHit, at, 0.8f, 3f, 40f, Random.Range(0.9f, 1.1f));
                    Dust(at, setup.PegDriven(i) ? 12 : 6, setup.PegDriven(i) ? 1f : 0.6f);
                }

                m_PegHits[i] = hits;
            }
        }

        void OnChanged(LotStep before)
        {
            PegFeedback();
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
