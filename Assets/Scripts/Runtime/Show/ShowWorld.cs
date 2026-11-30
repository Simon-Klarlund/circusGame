using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The local side of the show in the Greybox scene: builds the arena, the ladder, Stefan, the audience, sound,
    /// lights and HUD, and turns the director's events into effects. Nothing here is networked.
    /// </summary>
    public sealed class ShowWorld : MonoBehaviour
    {
        static readonly Color k_SpotColor = new Color(1f, 0.92f, 0.75f);

        Material m_TomatoMaterial;
        Material m_BottleMaterial;
        Material m_SmokeMaterial;
        AudienceCrowd m_Crowd;
        ShowAudio m_Audio;
        Light m_Sun;
        float m_SunIntensity = 1f;
        Light m_Spot;
        bool m_Subscribed;

        public void Initialize(Material baseMaterial)
        {
            ShowArena.Build(baseMaterial);

            m_TomatoMaterial = GreyboxShapes.Tinted(baseMaterial, new Color(0.85f, 0.18f, 0.12f), "Tomato");
            m_BottleMaterial = GreyboxShapes.Tinted(baseMaterial, new Color(0.25f, 0.45f, 0.20f), "Bottle");
            m_SmokeMaterial = GreyboxShapes.Tinted(baseMaterial, new Color(0.88f, 0.88f, 0.90f), "Smoke");

            gameObject.AddComponent<LadderView>().Initialize(baseMaterial);
            gameObject.AddComponent<StefanView>().Initialize(baseMaterial);
            m_Crowd = gameObject.AddComponent<AudienceCrowd>();
            m_Crowd.Initialize(baseMaterial);
            m_Audio = gameObject.AddComponent<ShowAudio>();
            gameObject.AddComponent<ShowHud>();

            m_Sun = RenderSettings.sun;
            if (m_Sun == null)
            {
                var lights = Light.GetLights(LightType.Directional, 0);
                m_Sun = lights.Length > 0 ? lights[0] : null;
            }

            if (m_Sun != null)
            {
                m_SunIntensity = m_Sun.intensity;
            }

            var spotObject = new GameObject("Show spotlight");
            spotObject.transform.SetParent(transform, false);
            m_Spot = spotObject.AddComponent<Light>();
            m_Spot.type = LightType.Spot;
            m_Spot.color = k_SpotColor;
            m_Spot.range = 25f;
            m_Spot.spotAngle = 28f;
            m_Spot.intensity = 60f;
            m_Spot.shadows = LightShadows.Soft;
            m_Spot.enabled = false;

            ShowDirector.ReactionPlayed += OnReaction;
            ShowDirector.SmokeRingBlown += OnSmokeRing;
            ShowDirector.PropThrown += OnPropThrown;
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
            ShowDirector.PropThrown -= OnPropThrown;
            ShowParticipant.LocalHit -= OnLocalHit;
        }

        void Update()
        {
            var director = ShowDirector.Instance;
            var phase = director != null ? director.Phase : ShowPhase.Lobby;
            var lightsDown = phase == ShowPhase.Entre || phase == ShowPhase.Act || phase == ShowPhase.Finale;

            if (m_Sun != null)
            {
                var target = lightsDown ? m_SunIntensity * 0.25f : m_SunIntensity;
                m_Sun.intensity = Mathf.MoveTowards(m_Sun.intensity, target, m_SunIntensity * Time.deltaTime);
            }

            m_Spot.enabled = lightsDown;
            if (lightsDown)
            {
                var target = SpotTarget(director);
                var position = target + Vector3.up * 11f;
                m_Spot.transform.position = Vector3.Lerp(m_Spot.transform.position, position, 1f - Mathf.Exp(-4f * Time.deltaTime));
                m_Spot.transform.rotation = Quaternion.LookRotation(target - m_Spot.transform.position);
            }

            m_Audio.SetMood(director != null && director.InShow && phase != ShowPhase.PrepRoom ? director.Mood : (CrowdMood?)null);
        }

        static Vector3 SpotTarget(ShowDirector director)
        {
            var beat = director.CurrentBeat;
            if (beat != null && beat.Type == BeatType.PlaceLadder)
            {
                return ShowArena.LadderSpot;
            }

            if (director.LadderMode == LadderMode.Standing && director.Phase == ShowPhase.Act)
            {
                return director.LadderPosition;
            }

            var stefan = director.StefanPosition;
            stefan.y = 0f;
            return stefan;
        }

        void OnReaction(CrowdReaction reaction)
        {
            m_Audio.Play(reaction);
            m_Crowd.React(reaction);
        }

        void OnSmokeRing(Vector3 origin, Vector3 direction)
        {
            SmokeRingEffect.Spawn(m_SmokeMaterial, origin, direction);
        }

        void OnPropThrown(ThrowableKind kind, Vector3 origin, Vector3 velocity, ulong thrower, bool authoritative)
        {
            System.Action<ulong> onHit = null;
            if (authoritative)
            {
                onHit = target =>
                {
                    var director = ShowDirector.Instance;
                    if (director != null)
                    {
                        director.HandlePropHit(target, kind, thrower);
                    }
                };
            }

            ThrownProp.Spawn(kind == ThrowableKind.Tomato ? m_TomatoMaterial : m_BottleMaterial, origin, velocity, kind, thrower, onHit);
        }

        void OnLocalHit(ThrowableKind kind)
        {
            var hud = GetComponent<ShowHud>();
            if (hud != null)
            {
                hud.ShowHit(kind);
            }
        }
    }
}
