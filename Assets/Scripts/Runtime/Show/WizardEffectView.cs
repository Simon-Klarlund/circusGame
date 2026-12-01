using System.Collections.Generic;
using CircusGame.Audio;
using CircusGame.Character;
using CircusGame.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CircusGame.Show
{
    /// <summary>
    /// Draws the wizard-dust effects on every machine (#41, Q33, TS-1 to TS-6). The host rolls the effect and it reaches
    /// everyone as <see cref="ShowParticipant.ActiveWizardEffect"/>; this only looks at it. Melting face sags the
    /// <see cref="CharacterAvatar"/>'s face, the bear swaps the human body for a grey-box bear (bigger, brown), and paranoia
    /// is local only: fake sirens, flashing screen edges and whispers on the HUD, with no gameplay penalty. Added by
    /// <see cref="WizardEffectInstaller"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WizardEffectView : MonoBehaviour
    {
        static readonly Color k_Fur = new Color(0.40f, 0.26f, 0.15f);
        static readonly Color k_Snout = new Color(0.62f, 0.46f, 0.30f);
        static readonly Color k_Dark = new Color(0.08f, 0.07f, 0.07f);

        sealed class Tracked
        {
            public WizardEffect Effect;
            public float StartedAt;
            public GameObject Bear;
        }

        readonly Dictionary<ShowParticipant, Tracked> m_Tracked = new Dictionary<ShowParticipant, Tracked>();
        readonly List<ShowParticipant> m_Gone = new List<ShowParticipant>();
        Material m_BaseMaterial;
        AudioSource m_Audio;

        // Paranoia (local player only).
        float m_NextWhisper;
        float m_NextSiren;
        float m_SirenFlashUntil;
        int m_WhisperIndex;
        string m_Whisper;
        float m_WhisperUntil;
        GUIStyle m_WhisperStyle;

        void Awake()
        {
            m_Audio = gameObject.AddComponent<AudioSource>();
            m_Audio.spatialBlend = 0f;
            m_Audio.playOnAwake = false;
        }

        void Update()
        {
            foreach (var participant in ShowParticipant.All)
            {
                if (participant == null || participant.Player == null)
                {
                    continue;
                }

                Track(participant);
            }

            // Participants that left (or whose object was destroyed) drop their bear.
            m_Gone.Clear();
            foreach (var pair in m_Tracked)
            {
                if (pair.Key == null)
                {
                    m_Gone.Add(pair.Key);
                }
            }

            foreach (var key in m_Gone)
            {
                if (m_Tracked[key].Bear != null)
                {
                    Destroy(m_Tracked[key].Bear);
                }

                m_Tracked.Remove(key);
            }

            var local = ShowParticipant.Local;
            if (local != null && local.ActiveWizardEffect == WizardEffect.Paranoia)
            {
                UpdateParanoia();
            }
            else
            {
                m_Whisper = null;
                m_NextWhisper = 0f;
                m_NextSiren = 0f;
            }
        }

        void Track(ShowParticipant participant)
        {
            if (!m_Tracked.TryGetValue(participant, out var tracked))
            {
                tracked = new Tracked();
                m_Tracked[participant] = tracked;
            }

            var effect = participant.ActiveWizardEffect;
            if (effect != tracked.Effect)
            {
                tracked.Effect = effect;
                tracked.StartedAt = Time.time;
                if (tracked.Bear != null)
                {
                    Destroy(tracked.Bear);
                    tracked.Bear = null;
                }

                if (effect == WizardEffect.Bear)
                {
                    tracked.Bear = BuildBear(participant);
                }
            }

            participant.Player.TryGetComponent<CharacterAvatar>(out var avatar);
            var melt = 0f;
            if (effect == WizardEffect.MeltingFace)
            {
                // Clients don't know the server start time, so time the sag from when this machine saw the effect begin.
                melt = ShowDirector.Wizard.MeltAmount(0d, Time.time - tracked.StartedAt);
            }

            if (avatar != null)
            {
                avatar.SetWizardLook(melt, effect == WizardEffect.Bear);
            }
        }

        GameObject BuildBear(ShowParticipant participant)
        {
            if (m_BaseMaterial == null)
            {
                var greybox = GameObject.Find("Greybox");
                var found = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
                m_BaseMaterial = found != null ? found.sharedMaterial : null;
            }

            var fur = GreyboxShapes.Tinted(m_BaseMaterial, k_Fur, "Wizard bear fur");
            var snout = GreyboxShapes.Tinted(m_BaseMaterial, k_Snout, "Wizard bear snout");
            var dark = GreyboxShapes.Tinted(m_BaseMaterial, k_Dark, "Wizard bear dark");

            var root = new GameObject("Wizard bear");
            root.transform.SetParent(participant.Player.transform, false);
            root.transform.localScale = Vector3.one * ShowDirector.Wizard.Tuning.BearScale;

            // Feet at the player's origin, facing +z like the human rig. Primitives have no colliders (GreyboxShapes).
            GreyboxShapes.Part(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.9f, 0.7f, 0.8f), fur);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 1.65f, 0.08f), new Vector3(0.5f, 0.45f, 0.5f), fur);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Snout", root.transform, new Vector3(0f, 1.58f, 0.34f), new Vector3(0.22f, 0.17f, 0.2f), snout);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Nose", root.transform, new Vector3(0f, 1.62f, 0.45f), new Vector3(0.07f, 0.05f, 0.05f), dark);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Ear left", root.transform, new Vector3(-0.2f, 1.93f, 0.05f), new Vector3(0.16f, 0.16f, 0.1f), fur);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Ear right", root.transform, new Vector3(0.2f, 1.93f, 0.05f), new Vector3(0.16f, 0.16f, 0.1f), fur);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Eye left", root.transform, new Vector3(-0.1f, 1.72f, 0.3f), new Vector3(0.06f, 0.06f, 0.04f), dark);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Eye right", root.transform, new Vector3(0.1f, 1.72f, 0.3f), new Vector3(0.06f, 0.06f, 0.04f), dark);
            GreyboxShapes.Part(PrimitiveType.Capsule, "Arm left", root.transform, new Vector3(-0.55f, 0.95f, 0.1f), new Vector3(0.28f, 0.45f, 0.28f), fur);
            GreyboxShapes.Part(PrimitiveType.Capsule, "Arm right", root.transform, new Vector3(0.55f, 0.95f, 0.1f), new Vector3(0.28f, 0.45f, 0.28f), fur);
            GreyboxShapes.Part(PrimitiveType.Capsule, "Leg left", root.transform, new Vector3(-0.22f, 0.3f, 0f), new Vector3(0.3f, 0.3f, 0.3f), fur);
            GreyboxShapes.Part(PrimitiveType.Capsule, "Leg right", root.transform, new Vector3(0.22f, 0.3f, 0f), new Vector3(0.3f, 0.3f, 0.3f), fur);

            // The local player's own body would block the first-person camera, so it only casts a shadow.
            if (participant.IsOwner)
            {
                foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                {
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
            }

            return root;
        }

        void UpdateParanoia()
        {
            var tuning = ShowDirector.Wizard.Tuning;
            var now = Time.time;
            if (m_NextWhisper <= 0f)
            {
                m_NextWhisper = now + WizardDust.NextDelay(1f, tuning.WhisperMaxSeconds, Random.value);
                m_NextSiren = now + WizardDust.NextDelay(2f, tuning.SirenMaxSeconds, Random.value);
            }

            if (now >= m_NextWhisper)
            {
                m_NextWhisper = now + WizardDust.NextDelay(tuning.WhisperMinSeconds, tuning.WhisperMaxSeconds, Random.value);
                m_WhisperIndex += 1 + Random.Range(0, WizardDustTexts.WhisperCount - 1);
                m_Whisper = WizardDustTexts.Whisper(m_WhisperIndex);
                m_WhisperUntil = now + 4f;
            }

            if (now >= m_NextSiren)
            {
                m_NextSiren = now + WizardDust.NextDelay(tuning.SirenMinSeconds, tuning.SirenMaxSeconds, Random.value);
                m_Audio.PlayOneShot(WizardSounds.Siren, 0.4f);
                m_SirenFlashUntil = now + 2.4f;
            }
        }

        void OnGUI()
        {
            var local = ShowParticipant.Local;
            if (local == null || local.ActiveWizardEffect != WizardEffect.Paranoia)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            var width = UiTheme.Width;
            var height = UiTheme.Height;

            if (Time.time < m_SirenFlashUntil)
            {
                // Blue and red shadows creeping in from the edges, swapping sides like a siren.
                var phase = Mathf.Repeat(Time.time * 2.5f, 1f) < 0.5f;
                var fade = Mathf.Clamp01((m_SirenFlashUntil - Time.time) / 0.6f) * 0.28f;
                var left = phase ? new Color(0.1f, 0.2f, 0.9f, fade) : new Color(0.9f, 0.1f, 0.1f, fade);
                var right = phase ? new Color(0.9f, 0.1f, 0.1f, fade) : new Color(0.1f, 0.2f, 0.9f, fade);
                var previous = GUI.color;
                GUI.color = left;
                GUI.DrawTexture(new Rect(0f, 0f, width * 0.12f, height), Texture2D.whiteTexture);
                GUI.color = right;
                GUI.DrawTexture(new Rect(width * 0.88f, 0f, width * 0.12f, height), Texture2D.whiteTexture);
                GUI.color = previous;
            }

            if (!string.IsNullOrEmpty(m_Whisper) && Time.time < m_WhisperUntil)
            {
                m_WhisperStyle ??= new GUIStyle(UiTheme.Center) { fontStyle = FontStyle.Italic };
                var alpha = Mathf.Clamp01((m_WhisperUntil - Time.time) / 0.8f);
                var previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha * 0.8f);
                UiTheme.Shadowed(new Rect(width * 0.2f, height * 0.62f, width * 0.6f, 40f), $"„{m_Whisper}”", m_WhisperStyle);
                GUI.color = previous;
            }
        }
    }
}
