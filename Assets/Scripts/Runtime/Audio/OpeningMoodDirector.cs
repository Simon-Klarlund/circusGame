using CircusGame.Art;
using CircusGame.Hire;
using CircusGame.Travel;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// Plays the opening mood (AR-1) on every machine: dusk light while the crew arrives in Braila and until Stefan has
    /// handed out the phones, and the truck radio's Romanian pop tune under it. Local only; it reads the arrival trip and
    /// the hire scene that are already synced, so it sends nothing. The light goes through <see cref="ScreenGrade.DuskBlend"/>,
    /// which the sky fog and the colour grade both read.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OpeningMoodDirector : MonoBehaviour
    {
        AudioSource m_Radio;
        float m_Level;
        float m_RadioLevel;

        void Awake()
        {
            var go = new GameObject("Truck radio");
            go.transform.SetParent(transform, false);
            m_Radio = go.AddComponent<AudioSource>();
            m_Radio.loop = true;
            m_Radio.playOnAwake = false;
            m_Radio.spatialBlend = 0f;
        }

        void OnDisable()
        {
            ScreenGrade.DuskBlend = 0f;
        }

        void Update()
        {
            var trip = RoadTripNetwork.Current != null ? RoadTripNetwork.Current.Trip : null;
            var arriving = trip != null && trip.IsRunning && trip.IsArrival;
            var wanted = OpeningMood.IsWanted(arriving, !HireNetwork.PhonesUnlocked);
            m_Level = OpeningMood.Step(m_Level, wanted, Time.unscaledDeltaTime);
            ScreenGrade.DuskBlend = m_Level * OpeningMood.DuskStrength;
            // The tune belongs to the drive only (#507): it fades out when the drive ends, while the dusk light stays until the phones are out.
            m_RadioLevel = OpeningMood.Step(m_RadioLevel, arriving, Time.unscaledDeltaTime);

            if (m_RadioLevel <= 0f)
            {
                if (m_Radio.isPlaying)
                {
                    m_Radio.Stop();
                }

                return;
            }

            if (!m_Radio.isPlaying)
            {
                m_Radio.clip = RadioSounds.Loop;
                m_Radio.Play();
            }

            m_Radio.volume = OpeningMood.RadioVolume * m_RadioLevel;
        }
    }
}
