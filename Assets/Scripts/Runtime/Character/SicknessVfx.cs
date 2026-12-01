using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CircusGame.Character
{
    /// <summary>
    /// The comic, cartoon-slapstick particle effects of the AD3 sicknesses, built in code from
    /// <see cref="SicknessVfxAssets"/>: cough smoke, the diarrhea 'pfft' cloud and ground splats, dripping blood,
    /// flying sweat and green stink. Owned by <see cref="CharacterRig"/>, which falls back to its grey-box primitives
    /// for coughs and splats when the assets or the URP particle shader are missing (<see cref="CanCough"/>,
    /// <see cref="CanSplat"/>). Everything is local to each machine and never collides.
    /// </summary>
    sealed class SicknessVfx : IDisposable
    {
        const string k_FallbackShader = "Universal Render Pipeline/Particles/Unlit";
        const string k_ErrorShader = "Hidden/InternalErrorShader";

        static readonly int k_BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        static readonly Color k_Smoke = new Color(0.86f, 0.86f, 0.84f, 0.85f);
        static readonly Color k_SmokeDark = new Color(0.70f, 0.70f, 0.68f, 0.85f);
        static readonly Color k_FartLight = new Color(0.52f, 0.50f, 0.22f, 0.8f);
        static readonly Color k_FartDark = new Color(0.40f, 0.30f, 0.12f, 0.8f);
        static readonly Color k_Splat = new Color(0.42f, 0.26f, 0.08f, 1f);
        static readonly Color k_BloodLight = new Color(0.95f, 0.10f, 0.10f, 1f);
        static readonly Color k_BloodDark = new Color(0.75f, 0.03f, 0.03f, 1f);
        static readonly Color k_SweatLight = new Color(0.75f, 0.92f, 1f, 0.9f);
        static readonly Color k_SweatDark = new Color(0.55f, 0.80f, 0.95f, 0.9f);
        static readonly Color k_StinkLight = new Color(0.60f, 0.90f, 0.25f, 0.9f);
        static readonly Color k_StinkDark = new Color(0.35f, 0.65f, 0.15f, 0.9f);

        struct SplatInstance
        {
            public GameObject GameObject;
            public MeshRenderer Renderer;
            public float Born;
            public float EvictedAt;
        }

        readonly SicknessVfxAssets m_Assets;
        readonly List<Material> m_Materials = new List<Material>();
        readonly List<GameObject> m_Objects = new List<GameObject>();
        readonly List<Renderer> m_HeadRenderers = new List<Renderer>();
        readonly List<SplatInstance> m_Splats = new List<SplatInstance>();
        readonly MaterialPropertyBlock m_SplatBlock = new MaterialPropertyBlock();

        readonly ParticleSystem m_Cough;
        readonly ParticleSystem m_Fart;
        readonly ParticleSystem m_BloodLeft;
        readonly ParticleSystem m_BloodRight;
        readonly ParticleSystem m_Sweat;
        readonly ParticleSystem m_Stink;
        readonly Material m_SplatMaterial;
        readonly Mesh m_SplatMesh;

        bool m_HeadHidden;
        int m_SplatCounter;

        public SicknessVfx(Transform owner, Transform head, Transform face)
        {
            m_Assets = Resources.Load<SicknessVfxAssets>(SicknessVfxAssets.ResourcePath);
            var template = CreateTemplate(m_Assets);
            if (template == null)
            {
                return;
            }

            m_Materials.Add(template);

            var smoke = TexturedCopy(template, m_Assets.CoughSmoke, "Cough smoke");
            if (smoke != null)
            {
                m_Cough = CreateCough(face, smoke);
            }

            var fart = TexturedCopy(template, m_Assets.FartCloud, "Fart cloud");
            if (fart != null)
            {
                m_Fart = CreateFart(owner, fart);
            }

            m_SplatMaterial = TexturedCopy(template, m_Assets.GroundSplat, "Ground splat");
            if (m_SplatMaterial != null)
            {
                m_SplatMesh = CreateFlatQuad();
            }

            var droplet = TexturedCopy(template, m_Assets.Droplet, "Droplet");
            if (droplet != null)
            {
                m_BloodLeft = CreateBlood(face, droplet, "Blood drops L");
                m_BloodRight = CreateBlood(face, droplet, "Blood drops R");
                m_Sweat = CreateSweat(head, droplet);
            }

            var stink = TexturedCopy(template, m_Assets.Stink, "Stink");
            if (stink != null)
            {
                m_Stink = CreateStink(head, stink);
            }
        }

        /// <summary>True when a cough can be drawn as smoke; otherwise the rig uses its primitive puffs.</summary>
        public bool CanCough => m_Cough != null;

        /// <summary>True when splats can be drawn with the splat texture; otherwise the rig uses brown cylinders.</summary>
        public bool CanSplat => m_SplatMaterial != null && m_SplatMesh != null;

        /// <summary>Sets how strongly the eyes drip. Positions are in the face's local space, under each eye's streak.</summary>
        public void SetBleeding(float strength, Vector3 leftLocal, Vector3 rightLocal)
        {
            var rate = SicknessVfxTuning.BloodDripRate(strength);
            SetEmitter(m_BloodLeft, rate, leftLocal);
            SetEmitter(m_BloodRight, rate, rightLocal);
        }

        public void SetSweat(float strength, float headWidth)
        {
            if (m_Sweat == null)
            {
                return;
            }

            var shape = m_Sweat.shape;
            shape.radius = 0.13f * headWidth;
            var emission = m_Sweat.emission;
            emission.rateOverTime = SicknessVfxTuning.SweatFlyRate(strength);
        }

        public void SetStink(float greenFace)
        {
            if (m_Stink == null)
            {
                return;
            }

            var emission = m_Stink.emission;
            emission.rateOverTime = SicknessVfxTuning.StinkRate(greenFace);
        }

        /// <summary>
        /// Hides the effects that start at the head (cough, drops, stink) so they don't block the local player's own
        /// first-person camera. Clouds behind the player and ground splats stay visible.
        /// </summary>
        public void SetHeadEffectsHidden(bool hidden)
        {
            m_HeadHidden = hidden;
            foreach (var renderer in m_HeadRenderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = !hidden;
                }
            }
        }

        /// <summary>One coughing fit: a burst of smoke out of the mouth that grows and fades.</summary>
        public void Cough(float strength)
        {
            if (m_Cough == null)
            {
                return;
            }

            var main = m_Cough.main;
            var size = SicknessVfxTuning.CoughPuffSize(strength);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
            var speed = SicknessVfxTuning.CoughPuffSpeed(strength);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            m_Cough.Emit(SicknessVfxTuning.CoughPuffCount(strength));
            if (m_Assets.CoughSounds == null || m_Assets.CoughSounds.Length == 0)
            {
                // No recorded coughs in the assets: use the one made in code (LY-6).
                AudioSource.PlayClipAtPoint(CircusGame.Audio.SmokingSounds.Cough, m_Cough.transform.position, 0.8f);
                return;
            }

            PlayRandom(m_Assets.CoughSounds, m_Cough.transform.position, 0.8f);
        }

        /// <summary>
        /// One diarrhea burst: a greenish-brown cloud behind the player and, when <see cref="CanSplat"/>, a splat on the
        /// ground at <paramref name="ground"/>. Plays a splat sound either way; the rig draws its primitive splat
        /// itself when <see cref="CanSplat"/> is false.
        /// </summary>
        public void Splat(float strength, Vector3 ground, float time)
        {
            if (m_Fart != null)
            {
                var main = m_Fart.main;
                var size = Mathf.Lerp(0.3f, 0.55f, strength);
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
                m_Fart.Emit(SicknessVfxTuning.FartPuffCount(strength));
            }

            if (CanSplat)
            {
                SpawnSplat(ground, time);
            }

            PlayRandom(m_Assets != null ? m_Assets.DiarrheaSounds : null, ground, 1f);
        }

        public void PlayToothPop(Vector3 position)
        {
            if (m_Assets != null && m_Assets.ToothPop != null)
            {
                AudioSource.PlayClipAtPoint(m_Assets.ToothPop, position, 0.8f);
            }
        }

        /// <summary>Fades and removes old splats. Call once per frame.</summary>
        public void Tick(float time)
        {
            for (var i = m_Splats.Count - 1; i >= 0; i--)
            {
                var splat = m_Splats[i];
                var alpha = SicknessVfxTuning.SplatAlpha(time - splat.Born);
                if (splat.EvictedAt >= 0f)
                {
                    var evict = SicknessVfxTuning.FadeAlpha(time - splat.EvictedAt, SicknessVfxTuning.SplatEvictFadeTime, SicknessVfxTuning.SplatEvictFadeTime);
                    alpha = Mathf.Min(alpha, evict);
                }

                if (splat.GameObject == null || alpha <= 0f)
                {
                    if (splat.GameObject != null)
                    {
                        Object.Destroy(splat.GameObject);
                    }

                    m_Splats.RemoveAt(i);
                    continue;
                }

                if (alpha < 1f)
                {
                    SetSplatAlpha(splat.Renderer, alpha);
                }
            }
        }

        public void Dispose()
        {
            foreach (var splat in m_Splats)
            {
                if (splat.GameObject != null)
                {
                    Object.Destroy(splat.GameObject);
                }
            }

            m_Splats.Clear();

            foreach (var gameObject in m_Objects)
            {
                if (gameObject != null)
                {
                    Object.Destroy(gameObject);
                }
            }

            m_Objects.Clear();
            m_HeadRenderers.Clear();

            foreach (var material in m_Materials)
            {
                if (material != null)
                {
                    Object.Destroy(material);
                }
            }

            m_Materials.Clear();

            if (m_SplatMesh != null)
            {
                Object.Destroy(m_SplatMesh);
            }
        }

        void SpawnSplat(Vector3 ground, float time)
        {
            var gameObject = new GameObject("Splat");
            gameObject.AddComponent<MeshFilter>().sharedMesh = m_SplatMesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = m_SplatMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            // A small height step per splat keeps overlapping splats from flickering against each other.
            m_SplatCounter = (m_SplatCounter + 1) % 8;
            var size = Random.Range(0.35f, 0.6f);
            gameObject.transform.SetPositionAndRotation(
                ground + Vector3.up * (0.012f + 0.0015f * m_SplatCounter),
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            gameObject.transform.localScale = new Vector3(size, 1f, size * Random.Range(0.7f, 1.2f));
            SetSplatAlpha(renderer, 1f);

            m_Splats.Add(new SplatInstance { GameObject = gameObject, Renderer = renderer, Born = time, EvictedAt = -1f });

            // Over the cap the oldest splats fade away quickly instead of popping out.
            var alive = 0;
            for (var i = m_Splats.Count - 1; i >= 0; i--)
            {
                if (m_Splats[i].EvictedAt >= 0f)
                {
                    continue;
                }

                alive++;
                if (alive > SicknessVfxTuning.MaxSplats)
                {
                    var old = m_Splats[i];
                    old.EvictedAt = time;
                    m_Splats[i] = old;
                }
            }
        }

        void SetSplatAlpha(Renderer renderer, float alpha)
        {
            if (renderer == null)
            {
                return;
            }

            var color = k_Splat;
            color.a = alpha;
            m_SplatBlock.SetColor(k_BaseColorId, color);
            renderer.SetPropertyBlock(m_SplatBlock);
        }

        static void SetEmitter(ParticleSystem system, float rate, Vector3 localPosition)
        {
            if (system == null)
            {
                return;
            }

            system.transform.localPosition = localPosition;
            var emission = system.emission;
            emission.rateOverTime = rate;
        }

        static void PlayRandom(AudioClip[] clips, Vector3 position, float volume)
        {
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            var clip = clips[Random.Range(0, clips.Length)];
            if (clip != null)
            {
                AudioSource.PlayClipAtPoint(clip, position, volume);
            }
        }

        ParticleSystem CreateCough(Transform face, Material material)
        {
            // Sits just in front of the mouth; the cone points along the face's +Z.
            var system = CreateSystem("Cough smoke", face, new Vector3(0f, -0.06f, 0.17f), Quaternion.identity, material, true);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startColor = new ParticleSystem.MinMaxGradient(k_SmokeDark, k_Smoke);
            main.gravityModifier = -0.04f;
            main.maxParticles = 60;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.02f;
            Slowdown(system, 0.15f, 0.12f);
            Grow(system, 0.5f, 1.8f);
            FadeInOut(system, 0.85f);
            Spin(system, 0.8f);
            return system;
        }

        ParticleSystem CreateFart(Transform owner, Material material)
        {
            // Behind the player at hip height, pointing backwards. Always visible, even to the local player.
            var system = CreateSystem("Fart cloud", owner, new Vector3(0f, 0.55f, -0.3f), Quaternion.Euler(0f, 180f, 0f), material, false);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
            main.startColor = new ParticleSystem.MinMaxGradient(k_FartDark, k_FartLight);
            main.gravityModifier = -0.03f;
            main.maxParticles = 60;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 50f;
            shape.radius = 0.08f;
            Slowdown(system, 0.1f, 0.1f);
            Grow(system, 0.4f, 1.6f);
            FadeInOut(system, 0.8f);
            Spin(system, 1.2f);
            return system;
        }

        ParticleSystem CreateBlood(Transform face, Material material, string name)
        {
            var system = CreateSystem(name, face, Vector3.zero, Quaternion.identity, material, true);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
            main.startColor = new ParticleSystem.MinMaxGradient(k_BloodDark, k_BloodLight);
            main.gravityModifier = 1f;
            main.maxParticles = 30;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.004f;
            Teardrop(system);
            return system;
        }

        ParticleSystem CreateSweat(Transform head, Material material)
        {
            // A hemisphere turned to face up, so drops fly off the top and sides of the head, not down into the body.
            var system = CreateSystem("Sweat drops", head, new Vector3(0f, 0.04f, 0f), Quaternion.identity, material, true);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.04f);
            main.startColor = new ParticleSystem.MinMaxGradient(k_SweatDark, k_SweatLight);
            main.gravityModifier = 0.6f;
            main.maxParticles = 40;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.radius = 0.13f;
            shape.radiusThickness = 0f;
            Teardrop(system);
            return system;
        }

        ParticleSystem CreateStink(Transform head, Material material)
        {
            var system = CreateSystem("Stink", head, new Vector3(0f, 0.25f, 0f), Quaternion.identity, material, true);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(k_StinkDark, k_StinkLight);
            main.gravityModifier = -0.04f;
            main.maxParticles = 30;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            Grow(system, 0.6f, 1.2f);
            FadeInOut(system, 0.9f);
            Spin(system, 2.5f);
            return system;
        }

        ParticleSystem CreateSystem(string name, Transform parent, Vector3 localPosition, Quaternion localRotation, Material material, bool attachedToHead)
        {
            var gameObject = new GameObject(name);
            m_Objects.Add(gameObject);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.SetLocalPositionAndRotation(localPosition, localRotation);

            var system = gameObject.AddComponent<ParticleSystem>();

            // A new system starts playing with Unity's defaults (10 per second, 5 m/s, 1 m sprites); stop it first.
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startSpeed = 0f;
            main.startSize = 0.1f;
            var emission = system.emission;
            emission.rateOverTime = 0f;

            var renderer = gameObject.GetComponent<ParticleSystemRenderer>();
            if (renderer == null)
            {
                renderer = gameObject.AddComponent<ParticleSystemRenderer>();
            }

            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (attachedToHead)
            {
                renderer.enabled = !m_HeadHidden;
                m_HeadRenderers.Add(renderer);
            }

            system.Play();
            return system;
        }

        static void Slowdown(ParticleSystem system, float limit, float dampen)
        {
            var module = system.limitVelocityOverLifetime;
            module.enabled = true;
            module.limit = limit;
            module.dampen = dampen;
        }

        static void Grow(ParticleSystem system, float from, float to)
        {
            var module = system.sizeOverLifetime;
            module.enabled = true;
            module.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        static void FadeInOut(ParticleSystem system, float peak)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, 0.1f), new GradientAlphaKey(peak * 0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var module = system.colorOverLifetime;
            module.enabled = true;
            module.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        static void Spin(ParticleSystem system, float radiansPerSecond)
        {
            var module = system.rotationOverLifetime;
            module.enabled = true;
            module.z = new ParticleSystem.MinMaxCurve(-radiansPerSecond, radiansPerSecond);
        }

        /// <summary>Stretches round drops along their velocity so falling drops read as cartoon drips.</summary>
        static void Teardrop(ParticleSystem system)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.6f;
            renderer.velocityScale = 0.03f;
        }

        static Material CreateTemplate(SicknessVfxAssets assets)
        {
            // Without the asset there are no textures either, so there is nothing to draw.
            if (assets == null)
            {
                return null;
            }

            var source = assets.ParticleMaterial;

            Material template;
            if (IsUsable(source != null ? source.shader : null))
            {
                template = new Material(source);
            }
            else
            {
                var shader = Shader.Find(k_FallbackShader);
                if (!IsUsable(shader))
                {
                    return null;
                }

                template = new Material(shader);
            }

            template.name = "Sickness particle (instance)";
            MakeAlphaBlended(template);
            return template;
        }

        static bool IsUsable(Shader shader) => shader != null && shader.isSupported && shader.name != k_ErrorShader;

        /// <summary>
        /// Forces the URP particle material into transparent alpha blending, the same switches URP's material editor
        /// sets, so a copy works even if the serialized material or the fallback shader starts out opaque.
        /// </summary>
        static void MakeAlphaBlended(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("ShadowCaster", false);
        }

        Material TexturedCopy(Material template, Texture2D texture, string name)
        {
            if (template == null || texture == null)
            {
                return null;
            }

            var material = new Material(template) { name = $"Sickness {name} (instance)" };
            if (material.HasProperty(k_BaseMapId))
            {
                material.SetTexture(k_BaseMapId, texture);
            }
            else
            {
                material.mainTexture = texture;
            }

            if (material.HasProperty(k_BaseColorId))
            {
                material.SetColor(k_BaseColorId, Color.white);
            }

            m_Materials.Add(material);
            return material;
        }

        /// <summary>A 1 m quad lying flat (facing up) with white vertex colours, which the particle shader multiplies in.</summary>
        static Mesh CreateFlatQuad()
        {
            var mesh = new Mesh { name = "Sickness splat quad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, -0.5f),
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
