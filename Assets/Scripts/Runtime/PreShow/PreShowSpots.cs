using CircusGame.Show;
using UnityEngine;

namespace CircusGame.PreShow
{
    /// <summary>
    /// Where the four jobs before the show are done (SH-2): the booth (ticket seller), a spot beside it at the
    /// entrance (barker with the megaphone), a kiosk on the other side, and a corner of the prep room (Stefan's helper).
    /// The host checks requests against these; the local interactor and HUD use them for prompts and labels.
    /// </summary>
    public static class PreShowSpots
    {
        /// <summary>The ticket seller's place: inside the booth, behind the counter window that faces the line (#353, #499).</summary>
        public static Vector3 TicketSeller => ShowArena.TicketBoothSpot + new Vector3(0f, 0f, -0.4f);

        /// <summary>The barker's place at the entrance, between the booth and the arch.</summary>
        public static Vector3 Barker => ShowArena.TicketBoothSpot + new Vector3(-5.5f, 0f, 1.5f);

        /// <summary>The kiosk, on the far side of the booth.</summary>
        public static Vector3 Kiosk => ShowArena.TicketBoothSpot + new Vector3(3.4f, 0f, 0f);

        /// <summary>The helper's corner in the prep room.</summary>
        public static Vector3 Helper => ShowArena.PrepRoomCenter + new Vector3(1.8f, 0f, 2.0f);

        /// <summary>Where the person at <paramref name="slot"/> in the ticket line stands (0 = front, nearest the booth).</summary>
        public static Vector3 QueueSlot(int slot, PreShowTuning tuning) =>
            ShowArena.TicketBoothSpot + new Vector3(tuning.QueueOffsetX, 0f, tuning.QueueFirstOffsetZ - slot * tuning.QueueSpacing);

        /// <summary>Where new people come into view, down the street behind the end of the line.</summary>
        public static Vector3 QueueArrival(PreShowTuning tuning) =>
            ShowArena.TicketBoothSpot + new Vector3(tuning.QueueOffsetX + 3f, 0f, tuning.QueueFirstOffsetZ - (tuning.MaxQueue + 8) * tuning.QueueSpacing);

        /// <summary>The entrance people walk through after the booth, where they vanish into the tent.</summary>
        public static Vector3 Entrance => ShowArena.TicketBoothSpot + new Vector3(0f, 0f, 4f);

        /// <summary>The person in the line within reach of the position, or -1. Only people actually waiting count.</summary>
        public static int QueueSlotAt(Vector3 position, int queue, PreShowTuning tuning)
        {
            var best = -1;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < queue; i++)
            {
                var slot = QueueSlot(i, tuning);
                var d = Mathf.Sqrt((slot.x - position.x) * (slot.x - position.x) + (slot.z - position.z) * (slot.z - position.z));
                if (d <= CircusGame.Pickpocket.PickpocketTuning.ReachMetres && d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>The place for a job.</summary>
        public static Vector3 Of(PreShowRole role)
        {
            switch (role)
            {
                case PreShowRole.TicketSeller: return TicketSeller;
                case PreShowRole.Barker: return Barker;
                case PreShowRole.Kiosk: return Kiosk;
                default: return Helper;
            }
        }

        /// <summary>True when a player at <paramref name="position"/> is close enough to work the job.</summary>
        public static bool IsAt(PreShowRole role, Vector3 position, float reach)
        {
            var spot = Of(role);
            position.y = 0f;
            spot.y = 0f;
            return role != PreShowRole.None && Vector3.Distance(position, spot) <= reach;
        }

        /// <summary>The job whose place is within reach, or <see cref="PreShowRole.None"/>.</summary>
        public static PreShowRole At(Vector3 position, float reach)
        {
            for (var i = 1; i <= PreShowRoles.JobCount; i++)
            {
                if (IsAt((PreShowRole)i, position, reach))
                {
                    return (PreShowRole)i;
                }
            }

            return PreShowRole.None;
        }
    }
}
