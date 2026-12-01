using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Small particle effects built in code from the Kenney particle textures. They use the built-in "Sprites/Default"
    /// shader, which is always included in builds, works under URP and takes the particle colour, so no particle
    /// material assets are needed.
    /// </summary>
    public static class ParticleFx
    {
        const string k_Shader = "Sprites/Default";

        static readonly Dictionary<Texture, Material> s_Materials = new Dictionary<Texture, Material>();
        static Shader s_Shader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Materials.Clear();
            s_Shader = null;
        }

        /// <summary>What a burst or emitter looks like.</summary>
        public struct Settings
        {
            public Texture2D Texture;
            public Color ColorA;
            public Color ColorB;
            public Vector2 Lifetime;
            public Vector2 Speed;
            public Vector2 Size;
            public float Gravity;
            public float Radius;

            /// <summary>Size multiplier at the end of a particle's life (1 keeps the size, more than 1 lets smoke grow).</summary>
            public float EndSize;
        }

        /// <summary>The material for a texture, or null if the shader or texture is missing.</summary>
        public static Material MaterialFor(Texture2D texture)
        {
            if (texture == null)
            {
                return null;
            }

            if (s_Shader == null)
            {
                s_Shader = Shader.Find(k_Shader);
                if (s_Shader == null)
                {
                    return null;
                }
            }

            if (!s_Materials.TryGetValue(texture, out var material) || material == null)
            {
                material = new Material(s_Shader) { name = $"Particle {texture.name}", mainTexture = texture };
                s_Materials[texture] = material;
            }

            return material;
        }

        /// <summary>One burst of <paramref name="count"/> particles at <paramref name="position"/>. It removes itself when done.</summary>
        public static ParticleSystem Burst(string name, Vector3 position, Quaternion rotation, int count, Settings settings)
        {
            var system = Create(name, null, settings, false);
            if (system == null)
            {
                return null;
            }

            system.transform.SetPositionAndRotation(position, rotation);
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 1, short.MaxValue)) });
            system.Play();
            return system;
        }

        /// <summary>An endless emitter (campfire flames, smoke) parented to <paramref name="parent"/>.</summary>
        public static ParticleSystem Loop(string name, Transform parent, Vector3 localPosition, float perSecond, Settings settings)
        {
            var system = Create(name, parent, settings, true);
            if (system == null)
            {
                return null;
            }

            system.transform.localPosition = localPosition;
            var emission = system.emission;
            emission.rateOverTime = perSecond;
            system.Play();
            return system;
        }

        static ParticleSystem Create(string name, Transform parent, Settings settings, bool loop)
        {
            var material = MaterialFor(settings.Texture);
            if (material == null)
            {
                return null;
            }

            var go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.duration = loop ? 5f : 1f;
            main.loop = loop;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(settings.Lifetime.x, settings.Lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(settings.Speed.x, settings.Speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(settings.Size.x, settings.Size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(settings.ColorA, settings.ColorB);
            main.gravityModifier = settings.Gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 500;
            main.stopAction = loop ? ParticleSystemStopAction.None : ParticleSystemStopAction.Destroy;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(0.01f, settings.Radius);

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var colour = system.colorOverLifetime;
            colour.enabled = true;
            colour.color = new ParticleSystem.MinMaxGradient(fade);

            if (settings.EndSize > 0f && !Mathf.Approximately(settings.EndSize, 1f))
            {
                var size = system.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, settings.EndSize));
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }
    }
}
