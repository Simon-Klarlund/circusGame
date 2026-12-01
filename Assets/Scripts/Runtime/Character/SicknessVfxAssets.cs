using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// The textures, material and sounds the comic sickness effects use (all CC0 from Assets/ThirdParty). One instance
    /// lives at Assets/Resources/Character/SicknessVfxAssets.asset so <see cref="SicknessVfx"/> can load it without any
    /// scene wiring. Every field may be empty: the character rig then falls back to its grey-box primitives
    /// (or leaves that particle effect out) and plays no sound.
    /// </summary>
    [CreateAssetMenu(menuName = "Circus/Sickness VFX Assets", fileName = "SicknessVfxAssets")]
    public sealed class SicknessVfxAssets : ScriptableObject
    {
        public const string ResourcePath = "Character/SicknessVfxAssets";

        [Tooltip("Alpha-blended URP Particles/Unlit material. Copied once per texture at runtime.")]
        public Material ParticleMaterial;

        [Header("Textures (Kenney Particle Pack)")]
        [Tooltip("Soft grey smoke puff coughed out of the mouth.")]
        public Texture2D CoughSmoke;

        [Tooltip("Smoke for the greenish-brown 'pfft' cloud behind a player with diarrhea.")]
        public Texture2D FartCloud;

        [Tooltip("Splat left on the ground, tinted brown. Needs a transparent background.")]
        public Texture2D GroundSplat;

        [Tooltip("Round droplet used for blood and sweat drops.")]
        public Texture2D Droplet;

        [Tooltip("Twirl for the green stink over a very green head.")]
        public Texture2D Stink;

        [Header("Sounds (Kenney Impact Sounds)")]
        [Tooltip("One is picked at random for each diarrhea splat.")]
        public AudioClip[] DiarrheaSounds;

        [Tooltip("One is picked at random for each cough. Empty until there is a fitting cough sound.")]
        public AudioClip[] CoughSounds;

        [Tooltip("Plays when a tooth pops out of the mouth.")]
        public AudioClip ToothPop;
    }
}
