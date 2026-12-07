using System;
using CircusGame.Player;
using CircusGame.UI;
using CircusGame.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Show
{
    /// <summary>
    /// The crew's table by the ring (SP-8), where the judges' table was: players sit down with E and watch the freaks' show, and while seated
    /// crack a beer (B) and smoke (C) through <see cref="TruckRideNetwork"/>, like on the truck. Sitting is local; the seat only pins the owner,
    /// whose position is synced as usual, and the host checks the seat by position when a beer or smoke request comes in.
    /// </summary>
    public sealed class CrewTable : MonoBehaviour
    {
        public const int SeatCount = 4;

        const float k_Reach = 1.6f;

        // The feet go under the floor so the eyes are at sitting height; the table top hides the rest.
        const float k_SitDepth = 0.25f;

        static readonly Transform[] s_Seats = new Transform[SeatCount];

        InputAction m_Interact;
        bool m_OwnsInteract;
        int m_Near = -1;
        bool m_LocalSeated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Array.Clear(s_Seats, 0, s_Seats.Length);

        /// <summary>True when <paramref name="position"/> (a player's feet) is in one of the table's seats.</summary>
        public static bool IsAtSeat(Vector3 position) => SeatAt(position) >= 0;

        void Awake()
        {
            var toRing = ShowArena.RingCenter - ShowArena.CrewTable;
            var facing = Quaternion.LookRotation(new Vector3(toRing.x, 0f, toRing.z));
            for (var i = 0; i < SeatCount; i++)
            {
                var seat = new GameObject($"Crew table seat {i}").transform;
                seat.SetParent(transform, false);
                seat.SetPositionAndRotation(ShowArena.CrewSeat(i) - Vector3.up * k_SitDepth, facing);
                s_Seats[i] = seat;
            }

            m_Interact = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Interact") : null;
            if (m_Interact == null)
            {
                m_OwnsInteract = true;
                m_Interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            }

            m_Interact.Enable();
        }

        void OnDestroy()
        {
            if (m_OwnsInteract)
            {
                m_Interact.Dispose();
            }
        }

        void Update()
        {
            var local = FirstPersonPlayer.Local;
            m_Near = -1;
            m_LocalSeated = local != null && local.IsSeated && IsAtSeat(local.transform.position);
            if (local == null || UiMenus.AnyOpen || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            if (m_LocalSeated)
            {
                if (m_Interact.WasPressedThisFrame())
                {
                    var seat = s_Seats[SeatAt(local.transform.position)];
                    local.StandUp(seat.position + Vector3.up * (k_SitDepth + 0.05f) - seat.forward * 0.7f, seat.rotation);
                }

                return;
            }

            if (local.IsSeated || local.MovementLocked)
            {
                return;
            }

            var best = k_Reach;
            for (var i = 0; i < SeatCount; i++)
            {
                var distance = Flat(local.transform.position - s_Seats[i].position);
                if (distance < best && !Taken(i, local))
                {
                    best = distance;
                    m_Near = i;
                }
            }

            if (m_Near >= 0 && m_Interact.WasPressedThisFrame())
            {
                local.Sit(s_Seats[m_Near]);
            }
        }

        void OnGUI()
        {
            if (UiMenus.AnyOpen || (!m_LocalSeated && m_Near < 0))
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            InteractPrompt.Draw(m_LocalSeated ? $"E: Stand up ({TruckRideNetwork.RideHint})" : "E: Sit down", "Crew table");
        }

        /// <summary>Sits the local player down in <paramref name="seat"/>, for the show test (-showtest).</summary>
        internal static void SitLocal(int seat) => FirstPersonPlayer.Local?.Sit(s_Seats[seat]);

        static int SeatAt(Vector3 position)
        {
            for (var i = 0; i < SeatCount; i++)
            {
                if (s_Seats[i] != null && Flat(position - s_Seats[i].position) < 0.3f && Mathf.Abs(position.y - s_Seats[i].position.y) < 0.3f)
                {
                    return i;
                }
            }

            return -1;
        }

        static bool Taken(int seat, FirstPersonPlayer local)
        {
            foreach (var player in FirstPersonPlayer.Players)
            {
                if (player != null && player != local && SeatAt(player.transform.position) == seat)
                {
                    return true;
                }
            }

            return false;
        }

        static float Flat(Vector3 offset) => new Vector2(offset.x, offset.z).magnitude;
    }
}
