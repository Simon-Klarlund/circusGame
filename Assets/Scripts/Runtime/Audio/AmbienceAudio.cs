using CircusGame.DayNight;
using CircusGame.Networking;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// Plays the day and night town ambience (LY-10) while a session runs, crossfading between the two beds with the
    /// time of day (<see cref="AmbienceMix"/>), ducking under a show, plus an occasional crow or owl. Local only: it reads
    /// the day/night state that every machine already has and sends nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AmbienceAudio : MonoBehaviour
    {
        AudioSource m_Day;
        AudioSource m_Night;
        AudioSource m_OneShot;
        float m_Level;
        float m_NextOneShot = 6f;

        void Awake()
        {
            m_Day = CreateSource(AmbienceSounds.DayBed, true);
            m_Night = CreateSource(AmbienceSounds.NightBed, true);
            m_OneShot = CreateSource(null, false);
            m_OneShot.spatialBlend = 1f;
            m_OneShot.minDistance = 20f;
            m_OneShot.maxDistance = 80f;
            m_OneShot.rolloffMode = AudioRolloffMode.Linear;
        }

        AudioSource CreateSource(AudioClip clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        void Update()
        {
            var cycle = DayNightCycle.Current;
            var session = SessionService.Current;
            var running = cycle != null && session != null && session.State != SessionState.Offline;
            var director = ShowDirector.Instance;
            var inShow = director != null && ShowMusicScore.PlaysIn(director.Phase);
            var target = !running ? 0f : inShow ? AudioTuning.AmbienceShowShare : 1f;
            m_Level = Mathf.MoveTowards(m_Level, target, Time.unscaledDeltaTime / AudioTuning.AmbienceFadeSeconds);

            if (m_Level <= 0f)
            {
                if (m_Day.isPlaying)
                {
                    m_Day.Stop();
                    m_Night.Stop();
                }

                return;
            }

            var (day, night) = AmbienceMix.Levels(cycle.State.IsNight, cycle.State.PhaseProgress);
            if (!m_Day.isPlaying)
            {
                m_Day.Play();
                m_Night.Play();
            }

            m_Day.volume = AudioTuning.AmbienceVolume * m_Level * day;
            m_Night.volume = AudioTuning.AmbienceVolume * m_Level * night;
            TickOneShot(cycle.State.IsNight, inShow);
        }

        void TickOneShot(bool isNight, bool inShow)
        {
            m_NextOneShot -= Time.deltaTime;
            if (m_NextOneShot > 0f)
            {
                return;
            }

            m_NextOneShot = AmbienceMix.NextOneShotDelay(Random.value);
            if (inShow)
            {
                return;
            }

            // Somewhere around the listener, out of sight, so it reads as the town and not a source in the scene.
            var angle = Random.value * Mathf.PI * 2f;
            var listener = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            var spot = listener + new Vector3(Mathf.Cos(angle), 0.5f, Mathf.Sin(angle)) * Random.Range(25f, 45f);
            SpatialSound.PlayAt(isNight ? AmbienceSounds.Owl : AmbienceSounds.Crow, spot, AudioTuning.AmbienceOneShotVolume, 20f, 80f, Random.Range(0.9f, 1.1f));
        }
    }
}
