using CircusGame.Night;
using CircusGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Vehicles
{
    // The on-screen prompts by the cab, bed and hidden crate. Split out of TruckController.cs with no change in behaviour.
    public sealed partial class TruckController
    {
        // Set once the local driver has used the control, so its key chip stops showing (POL-22). Per session.
        static bool s_TriedDriving;
        static bool s_TriedHandbrake;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDrivingHints()
        {
            s_TriedDriving = false;
            s_TriedHandbrake = false;
        }

        void OnGUI()
        {
            if (!IsSpawned)
            {
                return;
            }

            var prompt = LocalPrompt();
            if (prompt == null)
            {
                return;
            }

            CircusGame.UI.UiTheme.Apply();
            CircusGame.UI.UiTheme.BeginScaled();

            // Seated (driving or on the bed) the controls are a row of key chips along the bottom; on foot it is the
            // small "[E] verb" under the crosshair like every other interaction (UI-9).
            var seated = FirstPersonPlayer.Local != null && SeatOf(FirstPersonPlayer.Local.OwnerClientId) >= 0;
            if (seated)
            {
                var width = CircusGame.UI.UiTheme.Width;
                CircusGame.UI.UiTheme.KeyHints(width * 0.5f, CircusGame.UI.UiTheme.Height - 20f, Mathf.Min(760f, width - 40f), prompt + " · " + TruckRideNetwork.RideHint);
            }
            else
            {
                CircusGame.UI.InteractPrompt.Draw(prompt, "Truck");
            }
        }

        /// <summary>The hint for the local player (English), or null when they are nowhere near the truck.</summary>
        string LocalPrompt()
        {
            var local = FirstPersonPlayer.Local;
            if (local == null)
            {
                return null;
            }

            var seat = SeatOf(local.OwnerClientId);
            if (seat == TruckSeats.DriverSeat)
            {
                var hints = (s_TriedDriving ? "" : "WASD: drive · ") + (s_TriedHandbrake ? "" : "Space: handbrake · ");
                return $"{hints}V: horn · Hold E: get out · {CrateText()}";
            }

            if (seat > 0 && seat < TruckLayout.CabSeats)
            {
                // The cab keys live in this one chip row; TruckCabNetwork used to draw a second line on top of it.
                return TruckCab.CanControl(seat) ? "R: radio · T: windows · Hold E: get out" : "Riding up front · Hold E: get out";
            }

            if (seat > 0)
            {
                return "Riding on the truck bed · Hold E: jump off";
            }

            if (local.IsSeated)
            {
                return null;
            }

            if (IsLookingAtTailgate())
            {
                return StashPrompt(local.OwnerClientId, CrateText());
            }

            var localPosition = transform.InverseTransformPoint(local.transform.position);
            if (!TruckLayout.IsInEnterRange(localPosition))
            {
                return null;
            }

            var driverFree = m_SeatOccupants.Count > 0 && m_SeatOccupants[TruckSeats.DriverSeat] == TruckSeats.Empty;
            var bedFree = false;
            for (var i = 1; i < m_SeatOccupants.Count; i++)
            {
                bedFree |= m_SeatOccupants[i] == TruckSeats.Empty;
            }

            if (TruckLayout.PrefersDriver(localPosition) ? driverFree : !bedFree && driverFree)
            {
                return "Hold E: drive the truck";
            }

            return bedFree ? "Hold E: hop on the bed" : "The truck is full";
        }

        /// <summary>"Hidden crate: n/m packs", rebuilt only when the count or capacity changes.</summary>
        string CrateText()
        {
            var count = StashCount;
            var capacity = StashCapacity;
            if (m_CrateText == null || m_CrateTextCount != count || m_CrateTextCapacity != capacity)
            {
                m_CrateTextCount = count;
                m_CrateTextCapacity = capacity;
                m_CrateText = $"hidden crate {count}/{capacity} packs"; // no ": ", or the chip row reads "Hidden crate" as a key
            }

            return m_CrateText;
        }

        string StashPrompt(ulong clientId, string crate)
        {
            var backRoom = BackRoomNetwork.Current;
            var held = backRoom != null && backRoom.Factory != null ? backRoom.Factory.HeldFor(clientId, NightItemKind.Pack) : NightItem.Empty;

            if (held.Kind == NightItemKind.Pack)
            {
                return StashCount < StashCapacity
                    ? $"E: put the pack in the hidden crate ({crate})"
                    : $"The hidden crate is full ({crate})";
            }

            if (!held.IsEmpty)
            {
                return $"Only packs fit in the hidden crate ({crate})";
            }

            return StashCount > 0 ? $"E: take a pack ({crate})" : $"The hidden crate is empty ({crate})";
        }
    }
}
