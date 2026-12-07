using CircusGame.DayNight;
using CircusGame.Settings;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Warm light for the evening: a string of bulbs sagging between the big top's poles and a crackling campfire with
    /// sparks at the crew camp. The bulbs are unlit spheres (always visible, and bright enough to bloom); a few real point
    /// lights and the fire's light only come on at night, so the day stays cheap.
    /// </summary>
    public sealed class NightLights : MonoBehaviour
    {
        /// <summary>Where the crew's campfire is (the same spot <see cref="PropDressing"/> puts the fire pit).</summary>
        public static readonly Vector3 CampfirePosition = new Vector3(-10f, 0f, -15f);

        static readonly Color k_Bulb = new Color(1f, 0.82f, 0.55f);
        static readonly Color k_Fire = new Color(1f, 0.55f, 0.22f);

        const int k_BulbsPerSpan = 7;
        const float k_Sag = 1.4f;
        const float k_FestoonIntensity = 3f;

        readonly System.Collections.Generic.List<Light> m_NightOnly = new System.Collections.Generic.List<Light>();
        readonly System.Collections.Generic.List<Light> m_Festoon = new System.Collections.Generic.List<Light>();
        readonly System.Collections.Generic.List<ParticleSystem> m_Moths = new System.Collections.Generic.List<ParticleSystem>();
        ArtLibrary m_Art;
        bool? m_MothsOn;
        Material m_Bulb;
        Light m_Fire;
        readonly System.Collections.Generic.List<Light> m_TownFires = new System.Collections.Generic.List<Light>();
        float m_FireBase;

        public void Initialize(ArtLibrary art)
        {
            m_Art = art;
            BuildFestoon();
            m_Fire = BuildCampfire(art, CampfirePosition);
            m_FireBase = m_Fire.intensity;
            // The campers' fires in the town's parks (#479).
            foreach (var prop in BrailaHouses.PlacedProps)
            {
                if (prop.Kind == World.PortPropKind.Campfire)
                {
                    m_TownFires.Add(BuildCampfire(art, new Vector3(prop.X, 0f, prop.Z)));
                }
            }

            SetNight(false);
        }

        void Update()
        {
            var cycle = DayNightCycle.Current;
            SetNight(cycle != null && cycle.HasLook && cycle.LookState.IsNight);
            FlickerTownFires();

            // GFX-9: the old generator-fed bulbs waver a little, never quite steady.
            var waver = 0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 2.2f, 4.1f);
            for (var i = 0; i < m_Festoon.Count; i++)
            {
                var light = m_Festoon[i];
                if (light != null && light.enabled)
                {
                    light.intensity = k_FestoonIntensity * waver * (0.95f + 0.05f * Mathf.PerlinNoise(Time.time * 5f, i * 1.7f));
                }
            }

            if (m_Bulb != null)
            {
                m_Bulb.color = k_Bulb * (1.6f * waver);
            }

            if (m_Fire != null && m_Fire.enabled)
            {
                m_Fire.intensity = m_FireBase * (0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 6f, 0.3f));

                // GFX-5: the fire throws soft, flickering shadows on Høj and Ultra; cheaper presets keep it shadowless.
                var shadows = GraphicsOptions.Quality >= GraphicsQuality.High ? LightShadows.Soft : LightShadows.None;
                if (m_Fire.shadows != shadows)
                {
                    m_Fire.shadows = shadows;
                }
            }
        }

        // The town fires flicker like the crew's, each on its own noise, and never cast shadows.
        void FlickerTownFires()
        {
            for (var i = 0; i < m_TownFires.Count; i++)
            {
                if (m_TownFires[i] != null && m_TownFires[i].enabled)
                {
                    m_TownFires[i].intensity = 4f * (0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 6f, 1.7f + i));
                }
            }
        }

        void SetNight(bool night)
        {
            foreach (var light in m_NightOnly)
            {
                if (light != null && light.enabled != night)
                {
                    light.enabled = night;
                }
            }

            // GFX-10: moths flutter around the festoon lights at night (not on Lav).
            var moths = night && GraphicsOptions.Quality != GraphicsQuality.Low;
            if (m_MothsOn != moths)
            {
                m_MothsOn = moths;
                foreach (var swarm in m_Moths)
                {
                    if (moths)
                    {
                        swarm.Play();
                    }
                    else
                    {
                        swarm.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                }
            }
        }

        void AddMoths(Transform parent, Vector3 position)
        {
            if (m_Art == null || m_Art.DustParticle == null)
            {
                return;
            }

            var swarm = ParticleFx.Loop("Moths", parent, Vector3.zero, 3f, new ParticleFx.Settings
            {
                Texture = m_Art.DustParticle,
                ColorA = new Color(1f, 0.92f, 0.75f, 0.9f),
                ColorB = new Color(0.9f, 0.82f, 0.68f, 0.7f),
                Lifetime = new Vector2(3f, 6f),
                Speed = new Vector2(0.1f, 0.4f),
                Size = new Vector2(0.03f, 0.05f),
                Gravity = 0f,
                Radius = 0.7f,
                EndSize = 1f,
            });
            if (swarm == null)
            {
                return;
            }

            swarm.transform.position = position;
            var noise = swarm.noise;
            noise.enabled = true;
            noise.strength = 1.4f;
            noise.frequency = 1.6f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            swarm.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            m_Moths.Add(swarm);
        }

        void BuildFestoon()
        {
            var poles = new System.Collections.Generic.List<Vector3>();
            var arena = GameObject.Find("Show Arena");
            if (arena == null)
            {
                return;
            }

            foreach (Transform child in arena.transform)
            {
                if (child.name.StartsWith("Tent pole", System.StringComparison.Ordinal))
                {
                    // Pole tops are 9 m up; hang the string a little below the flags.
                    poles.Add(new Vector3(child.position.x, 8.4f, child.position.z));
                }
            }

            if (poles.Count < 2)
            {
                return;
            }

            // Order the poles around the ring so the string runs pole to pole.
            var centre = Vector3.zero;
            foreach (var pole in poles)
            {
                centre += pole;
            }

            centre /= poles.Count;
            poles.Sort((a, b) => Mathf.Atan2(a.z - centre.z, a.x - centre.x).CompareTo(Mathf.Atan2(b.z - centre.z, b.x - centre.x)));

            var root = new GameObject("Festoon lights").transform;
            root.SetParent(transform, false);
            var bulbMaterial = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            var bulb = bulbMaterial != null ? new Material(bulbMaterial) { name = "Bulb", color = k_Bulb * 1.6f } : null;
            m_Bulb = bulb;

            for (var i = 0; i < poles.Count - 1; i++)
            {
                var from = poles[i];
                var to = poles[i + 1];

                // Skip the long gap over the prep room, where poles are left out.
                if (Vector3.Distance(from, to) > 9f)
                {
                    continue;
                }

                for (var b = 1; b < k_BulbsPerSpan; b++)
                {
                    var t = b / (float)k_BulbsPerSpan;
                    var point = Vector3.Lerp(from, to, t) + Vector3.down * (k_Sag * 4f * t * (1f - t));
                    var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.Destroy(sphere.GetComponent<Collider>());
                    sphere.name = "Bulb";
                    sphere.transform.SetParent(root, false);
                    sphere.transform.position = point;
                    sphere.transform.localScale = Vector3.one * 0.18f;
                    var renderer = sphere.GetComponent<Renderer>();
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (bulb != null)
                    {
                        renderer.sharedMaterial = bulb;
                    }
                }

                // One real light every other span keeps the light count low.
                if (i % 2 == 0)
                {
                    var lightObject = new GameObject("Festoon light");
                    lightObject.transform.SetParent(root, false);
                    lightObject.transform.position = Vector3.Lerp(from, to, 0.5f) + Vector3.down * k_Sag;
                    var light = lightObject.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = k_Bulb;
                    light.range = 11f;
                    m_Festoon.Add(light);
                    AddMoths(root, lightObject.transform.position);
                    light.intensity = k_FestoonIntensity;
                    light.shadows = LightShadows.None;
                    m_NightOnly.Add(light);
                }
            }
        }

        Light BuildCampfire(ArtLibrary art, Vector3 position)
        {
            var fire = new GameObject("Campfire fx").transform;
            fire.SetParent(transform, false);
            fire.position = position;

            ParticleFx.Loop("Flames", fire, new Vector3(0f, 0.25f, 0f), 18f, new ParticleFx.Settings
            {
                Texture = art.FlameParticle,
                ColorA = new Color(1f, 0.75f, 0.35f, 0.9f),
                ColorB = new Color(1f, 0.45f, 0.15f, 0.8f),
                Lifetime = new Vector2(0.5f, 0.9f),
                Speed = new Vector2(0.6f, 1.2f),
                Size = new Vector2(0.35f, 0.6f),
                Gravity = -0.15f,
                Radius = 0.2f,
                EndSize = 0.3f,
            });
            ParticleFx.Loop("Fire smoke", fire, new Vector3(0f, 0.9f, 0f), 4f, new ParticleFx.Settings
            {
                Texture = art.SmokeParticle,
                ColorA = new Color(0.55f, 0.52f, 0.50f, 0.35f),
                ColorB = new Color(0.40f, 0.38f, 0.36f, 0.25f),
                Lifetime = new Vector2(3f, 5f),
                Speed = new Vector2(0.4f, 0.8f),
                Size = new Vector2(0.5f, 0.9f),
                Gravity = -0.05f,
                Radius = 0.2f,
                EndSize = 4f,
            });

            // Sparks (GFX-4): tiny hot embers that dance up out of the fire; bright enough to bloom.
            var sparks = ParticleFx.Loop("Fire sparks", fire, new Vector3(0f, 0.4f, 0f), 6f, new ParticleFx.Settings
            {
                Texture = art.SparkParticle,
                ColorA = new Color(1f, 0.7f, 0.3f, 1f),
                ColorB = new Color(1f, 0.45f, 0.12f, 1f),
                Lifetime = new Vector2(1.2f, 2.4f),
                Speed = new Vector2(0.8f, 1.8f),
                Size = new Vector2(0.03f, 0.07f),
                Gravity = -0.08f,
                Radius = 0.25f,
                EndSize = 0.4f,
            });
            if (sparks != null)
            {
                // Particle colours are clamped to 1, so the glow comes from an over-bright tint on the material.
                var renderer = sparks.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = new Material(renderer.sharedMaterial) { name = "Spark glow", color = new Color(2.6f, 2.6f, 2.6f, 1f) };
                var noise = sparks.noise;
                noise.enabled = true;
                noise.strength = 0.6f;
                noise.frequency = 0.8f;
                noise.quality = ParticleSystemNoiseQuality.Low;
            }

            var lightObject = new GameObject("Campfire light");
            lightObject.transform.SetParent(fire, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = k_Fire;
            light.range = 9f;
            light.intensity = 4f;
            light.shadows = LightShadows.None;
            light.shadowStrength = 0.75f;
            m_NightOnly.Add(light);
            return light;
        }
    }
}
