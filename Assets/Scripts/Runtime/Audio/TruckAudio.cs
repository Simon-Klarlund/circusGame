using System;
using System.Collections.Generic;
using CircusGame.Player;
using CircusGame.Vehicles;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Audio
{
    /// <summary>
    /// Everything the truck sounds like, on every machine, as 3D sound from the truck: the engine loop (pitch and volume
    /// from <see cref="EngineSoundModel"/>), the start and stop when somebody takes or leaves the wheel, tyre squeal on
    /// hard braking, the horn (V, driver only) and the door or bed thump when someone gets in or out.
    /// It reads only what every machine already has (the truck's position and who sits where), so nothing extra is
    /// synced; only the horn travels, through <see cref="TruckAudioDirector"/>. Added to the truck by that director.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckAudio : MonoBehaviour
    {
        const float k_EngineBaseVolume = 0.55f;
        const float k_SkidBaseVolume = 0.6f;
        const float k_StartupSeconds = 1.4f;
        const float k_SpeedSmoothing = 0.1f;
        const float k_BumpsPerMetre = 0.04f;
        const float k_TeleportMetres = 5f;

        readonly EngineSoundModel m_Model = new EngineSoundModel();
        readonly Dictionary<ulong, int> m_Seats = new Dictionary<ulong, int>();
        readonly Dictionary<ulong, int> m_NextSeats = new Dictionary<ulong, int>();

        TruckController m_Truck;
        AudioSource m_Engine;
        AudioSource m_Skid;
        AudioSource m_OneShots;
        InputAction m_Horn;
        Vector3 m_LastPosition;
        float m_Speed;
        bool m_HasPosition;
        bool m_EngineOn;
        bool m_SeatsKnown;
        float m_StartupLeft;
        float m_NextHorn;

        /// <summary>Raised on the machine whose driver just honked, so the director can tell the others.</summary>
        public static event Action LocalHonked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => LocalHonked = null;

        public void Initialize(TruckController truck)
        {
            m_Truck = truck;
            m_Engine = CreateSource("Truck engine", true, AudioTuning.TruckMinDistance, AudioTuning.TruckMaxDistance);
            m_Engine.clip = TruckSounds.EngineLoop;
            m_Skid = CreateSource("Truck skid", true, AudioTuning.TruckMinDistance, AudioTuning.TruckMaxDistance);
            m_Skid.clip = TruckSounds.SkidLoop;
            m_OneShots = CreateSource("Truck one-shots", false, AudioTuning.TruckMinDistance, AudioTuning.TruckMaxDistance);

            m_Horn = new InputAction("TruckHorn", InputActionType.Button, "<Keyboard>/v");
            m_Horn.Enable();
        }

        void OnDestroy()
        {
            m_Horn?.Dispose();
            m_Horn = null;
        }

        /// <summary>Plays the horn from the truck. Ignored during the short cooldown. Returns true if it sounded.</summary>
        public bool Honk()
        {
            if (Time.time < m_NextHorn)
            {
                return false;
            }

            m_NextHorn = Time.time + AudioTuning.HornCooldown;
            // The bought circus horn (#79, TR-4) is read from the crew's items, which every machine has.
            var circus = TruckStyleView.CurrentStyle.HasCircusHorn;
            m_OneShots.PlayOneShot(circus ? TruckSounds.CircusHorn : TruckSounds.Horn, 1f);
            return true;
        }

        void Update()
        {
            if (m_Truck == null)
            {
                return;
            }

            var deltaTime = Time.deltaTime;
            TrackSpeed(deltaTime);
            TrackSeats();
            UpdateEngine(deltaTime);
            UpdateHorn();
            UpdateBumps(deltaTime);
        }

        /// <summary>
        /// POL-21: riders feel the road. Now and then the local player's camera jolts and the bed knocks, more often and
        /// harder the faster the truck goes.
        /// shortcut: bumps fall at random, not on real potholes; place them on the road when the roads get potholes.
        /// </summary>
        void UpdateBumps(float deltaTime)
        {
            var local = FirstPersonPlayer.Local;
            var speed = Mathf.Abs(m_Speed);
            if (local == null || speed < 2f || m_Truck.SeatOf(local.OwnerClientId) < 0 || UnityEngine.Random.value >= speed * deltaTime * k_BumpsPerMetre)
            {
                return;
            }

            var strength = Mathf.Clamp01(speed / AudioTuning.ReferenceTopSpeed);
            local.ShakeRoll = (UnityEngine.Random.value < 0.5f ? -1f : 1f) * Mathf.Lerp(0.4f, 1.6f, strength);
            SpatialSound.PlayAt(FactorySounds.WorkbenchThud, transform.position, Mathf.Lerp(0.2f, 0.5f, strength), 2f, 20f, UnityEngine.Random.Range(0.6f, 0.75f));
        }

        void TrackSpeed(float deltaTime)
        {
            var position = transform.position;
            if (!m_HasPosition || deltaTime <= 0f || (position - m_LastPosition).sqrMagnitude > k_TeleportMetres * k_TeleportMetres)
            {
                // First frame or a teleport: no speed to measure.
                m_HasPosition = true;
                m_LastPosition = position;
                m_Speed = 0f;
                m_Model.Reset();
                return;
            }

            var raw = Vector3.Dot(position - m_LastPosition, transform.forward) / deltaTime;
            m_LastPosition = position;

            // Remote trucks arrive as network snapshots, so smooth the measured speed a little.
            m_Speed += (raw - m_Speed) * (1f - Mathf.Exp(-deltaTime / k_SpeedSmoothing));
        }

        void TrackSeats()
        {
            var driverSeated = false;
            m_NextSeats.Clear();
            var players = FirstPersonPlayer.Players;
            for (var i = 0; i < players.Count; i++)
            {
                var player = players[i];
                if (player == null)
                {
                    continue;
                }

                var id = player.OwnerClientId;
                var seat = m_Truck.SeatOf(id);
                m_NextSeats[id] = seat;
                driverSeated |= seat == TruckSeats.DriverSeat;
                if (!m_SeatsKnown)
                {
                    continue;
                }

                var previous = m_Seats.TryGetValue(id, out var known) ? known : -1;
                if (seat != previous && (seat >= 0 || previous >= 0))
                {
                    PlaySeatSound(seat >= 0 ? seat : previous, seat >= 0, player.transform.position);
                }
            }

            m_Seats.Clear();
            foreach (var pair in m_NextSeats)
            {
                m_Seats[pair.Key] = pair.Value;
            }

            // Whoever was already aboard when this machine joined makes no noise.
            m_SeatsKnown = true;
            SetEngine(driverSeated);
        }

        void PlaySeatSound(int seat, bool boarding, Vector3 position)
        {
            var clip = seat == TruckSeats.DriverSeat
                ? (boarding ? TruckSounds.DoorClose : TruckSounds.DoorOpen)
                : TruckSounds.SeatThump;
            SpatialSound.PlayAt(clip, position, 0.9f, AudioTuning.TruckMinDistance, AudioTuning.TruckMaxDistance);
        }

        void SetEngine(bool on)
        {
            if (on == m_EngineOn)
            {
                return;
            }

            m_EngineOn = on;
            m_StartupLeft = on ? k_StartupSeconds : 0f;
            m_OneShots.PlayOneShot(on ? TruckSounds.Start : TruckSounds.Stop, 0.9f);
            m_Model.Reset();
        }

        void UpdateEngine(float deltaTime)
        {
            var topSpeed = AudioTuning.ReferenceTopSpeed * (m_Truck.Level >= 2 ? 1.25f : 1f);
            m_Model.Step(m_Speed, topSpeed, m_EngineOn, deltaTime);
            m_StartupLeft = Mathf.Max(0f, m_StartupLeft - deltaTime);

            // The loop stays quiet while the starter turns over, then fades in.
            var gate = m_EngineOn ? 1f - m_StartupLeft / k_StartupSeconds : 1f;
            Apply(m_Engine, m_Model.Pitch, m_Model.Volume * gate * k_EngineBaseVolume);
            Apply(m_Skid, 0.9f + 0.2f * Mathf.Clamp01(Mathf.Abs(m_Speed) / topSpeed), m_Model.SkidVolume * k_SkidBaseVolume);
        }

        static void Apply(AudioSource source, float pitch, float volume)
        {
            source.pitch = pitch;
            source.volume = Mathf.Clamp01(volume);
            if (volume > 0.005f)
            {
                if (!source.isPlaying)
                {
                    source.Play();
                }
            }
            else if (source.isPlaying)
            {
                source.Stop();
            }
        }

        void UpdateHorn()
        {
            if (m_Horn == null || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            var manager = NetworkManager.Singleton;
            if (manager == null || !m_Horn.WasPressedThisFrame() || !m_Truck.IsDriver(manager.LocalClientId))
            {
                return;
            }

            if (Honk())
            {
                LocalHonked?.Invoke();
            }
        }

        AudioSource CreateSource(string sourceName, bool loop, float minDistance, float maxDistance)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            SpatialSound.Configure(source, minDistance, maxDistance);
            source.loop = loop;
            source.volume = 0f;
            return source;
        }
    }
}
