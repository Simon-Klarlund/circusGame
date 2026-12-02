using CircusGame.Audio;
using UnityEngine;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Plays and draws the cab's state on every machine (AR-4): the radio as a small tinny speaker in the cab (the show
    /// music's code-made loops, pitched per station, or static), and a glass pane in each door that rolls up and down.
    /// Reads <see cref="TruckCabNetwork"/>, so it needs no sync of its own. Grey-box, no colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckCabView : MonoBehaviour
    {
        const float k_PaneDown = 0.95f;
        const float k_PaneUp = 1.95f;
        const float k_RollSpeed = 1.5f;

        static AudioClip s_Static;

        AudioSource m_Radio;
        Transform[] m_Panes;
        byte m_Channel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Static = null;

        void Start()
        {
            m_Radio = gameObject.AddComponent<AudioSource>();
            m_Radio.loop = true;
            m_Radio.spatialBlend = 1f;
            m_Radio.minDistance = 1.5f;
            m_Radio.maxDistance = 25f;
            m_Radio.volume = 0.45f;
            gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 2800f;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var glass = shader != null ? new Material(shader) { color = new Color(0.62f, 0.76f, 0.82f) } : null;
            m_Panes = new Transform[2];
            for (var side = 0; side < 2; side++)
            {
                var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pane.name = side == 0 ? "Cab Window Left" : "Cab Window Right";
                Destroy(pane.GetComponent<Collider>());
                pane.transform.SetParent(transform, false);
                pane.transform.localScale = new Vector3(0.03f, 0.85f, 1.6f);
                pane.transform.localPosition = new Vector3(side == 0 ? -1.15f : 1.15f, k_PaneDown, 3.1f);
                if (glass != null)
                {
                    pane.GetComponent<Renderer>().sharedMaterial = glass;
                }

                m_Panes[side] = pane.transform;
            }
        }

        void Update()
        {
            var network = TruckCabNetwork.Current;
            var cab = network != null ? network.Cab : null;
            var channel = cab != null ? cab.Channel : (byte)0;
            if (channel != m_Channel || (channel != 0 && !m_Radio.isPlaying))
            {
                m_Channel = channel;
                Tune(channel);
            }

            // Rolled down, the pane hides inside the door; rolled up, it fills the window.
            var target = cab != null && cab.WindowsUp ? k_PaneUp : k_PaneDown;
            foreach (var pane in m_Panes)
            {
                var position = pane.localPosition;
                position.y = Mathf.MoveTowards(position.y, target, k_RollSpeed * Time.deltaTime);
                pane.localPosition = position;
            }

            // A closed cab keeps the radio in; open windows let it out to the bed.
            m_Radio.maxDistance = cab != null && cab.WindowsUp ? 6f : 25f;
        }

        void Tune(byte channel)
        {
            m_Radio.Stop();
            switch (channel)
            {
                case 1:
                    m_Radio.clip = ShowMusicSounds.Bright;
                    m_Radio.pitch = 1.12f;
                    break;
                case 2:
                    m_Radio.clip = ShowMusicSounds.Base;
                    m_Radio.pitch = 0.92f;
                    break;
                case 3:
                    m_Radio.clip = Static();
                    m_Radio.pitch = 1f;
                    break;
                default:
                    return;
            }

            m_Radio.Play();
        }

        static AudioClip Static()
        {
            if (s_Static == null)
            {
                var data = SoundSynth.Buffer(2f);
                var random = new System.Random(7);
                for (var i = 0; i < data.Length; i++)
                {
                    data[i] = SoundSynth.Noise(random) * 0.25f;
                }

                SoundSynth.HighPass(data, 0.6f);
                s_Static = SoundSynth.Make("Radio static", data);
            }

            return s_Static;
        }
    }
}
