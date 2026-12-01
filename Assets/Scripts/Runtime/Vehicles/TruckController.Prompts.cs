using CircusGame.Night;
using CircusGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Vehicles
{
    // The on-screen prompts by the cab, bed and hidden crate. Split out of TruckController.cs with no change in behaviour.
    public sealed partial class TruckController
    {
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
            m_PromptStyle ??= new GUIStyle(GUI.skin.box)
            {
                fontSize = 17,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                richText = true,
            };

            // Size the card to the text, so short prompts don't sit in a wide empty bar.
            const float maxWidth = 760f;
            const float height = 42f;
            var width = Mathf.Min(maxWidth, m_PromptStyle.CalcSize(new GUIContent(prompt)).x + 40f);
            GUI.Box(new Rect((CircusGame.UI.UiTheme.Width - width) * 0.5f, CircusGame.UI.UiTheme.Height - height - 40f, width, height), prompt, m_PromptStyle);
        }

        /// <summary>The hint for the local player (Danish), or null when they are nowhere near the truck.</summary>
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
                return $"WASD: kør · Mellemrum: håndbremse · Hold E: stig ud · {CrateText()}";
            }

            if (seat > 0)
            {
                return $"Du sidder på ladet · Hold E: hop af · {CrateText()}";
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
                return "Hold E: kør lastbilen";
            }

            return bedFree ? "Hold E: hop op på ladet" : "Lastbilen er fuld";
        }

        /// <summary>"Gemt kasse: n/m pakker", rebuilt only when the count or capacity changes.</summary>
        string CrateText()
        {
            var count = StashCount;
            var capacity = StashCapacity;
            if (m_CrateText == null || m_CrateTextCount != count || m_CrateTextCapacity != capacity)
            {
                m_CrateTextCount = count;
                m_CrateTextCapacity = capacity;
                m_CrateText = $"Gemt kasse: {count}/{capacity} pakker";
            }

            return m_CrateText;
        }

        string StashPrompt(ulong clientId, string crate)
        {
            var backRoom = BackRoomNetwork.Current;
            var held = backRoom != null && backRoom.Factory != null ? backRoom.Factory.GetHeld(clientId) : NightItem.Empty;

            if (held.Kind == NightItemKind.Pack)
            {
                return StashCount < StashCapacity
                    ? $"E: læg pakken i den gemte kasse ({crate})"
                    : $"Den gemte kasse er fuld ({crate})";
            }

            if (!held.IsEmpty)
            {
                return $"Kun pakker kan ligge i den gemte kasse ({crate})";
            }

            return StashCount > 0 ? $"E: tag en pakke ({crate})" : $"Den gemte kasse er tom ({crate})";
        }
    }
}
