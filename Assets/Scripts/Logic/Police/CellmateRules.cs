using System;
using System.Collections.Generic;
using CircusGame.Character;

namespace CircusGame.Police
{
    /// <summary>
    /// The host's rules for the cellmates (#55, Q32): each cellmate gives each player one thing per jail stay (FG-3), the
    /// old-timer a legendary ability and the tattoo artist a face tattoo she picks herself. When a player leaves the cell
    /// (noon, bail or leaving the game) their stay is over, and the next stay starts fresh. Plain C# with no Unity or
    /// Netcode, so it is dotnet-tested; the runtime checks that the player is jailed and close, and hands out what
    /// <see cref="TryTalk"/> says.
    /// </summary>
    public sealed class CellmateRules
    {
        readonly HashSet<(ulong, Cellmate)> m_Given = new HashSet<(ulong, Cellmate)>();
        readonly List<(ulong, Cellmate)> m_Scratch = new List<(ulong, Cellmate)>();

        /// <summary>Has this cellmate already given the player something during the current stay?</summary>
        public bool HasGiven(ulong clientId, Cellmate cellmate) => m_Given.Contains((clientId, cellmate));

        /// <summary>
        /// A jailed player talks to a cellmate. Marks the gift as given when the result is
        /// <see cref="CellmateResult.AbilityGranted"/> or <see cref="CellmateResult.TattooGiven"/>; the caller must then
        /// hand it out, or call <see cref="Ungive"/> if that fails.
        /// </summary>
        public CellmateResult TryTalk(ulong clientId, Cellmate cellmate)
        {
            if (!Enum.IsDefined(typeof(Cellmate), cellmate))
            {
                throw new ArgumentOutOfRangeException(nameof(cellmate));
            }

            var isOldTimer = cellmate == Cellmate.OldTimer;
            if (HasGiven(clientId, cellmate))
            {
                return isOldTimer ? CellmateResult.AbilityAlreadyGiven : CellmateResult.TattooAlreadyGiven;
            }

            m_Given.Add((clientId, cellmate));
            return isOldTimer ? CellmateResult.AbilityGranted : CellmateResult.TattooGiven;
        }

        /// <summary>Takes a gift back, for when it could not be handed out after all.</summary>
        public void Ungive(ulong clientId, Cellmate cellmate) => m_Given.Remove((clientId, cellmate));

        /// <summary>Ends the stay of everyone who is no longer jailed, so their next stay starts fresh.</summary>
        public void EndStays(Func<ulong, bool> isJailed)
        {
            if (isJailed == null)
            {
                throw new ArgumentNullException(nameof(isJailed));
            }

            m_Scratch.Clear();
            foreach (var entry in m_Given)
            {
                if (!isJailed(entry.Item1))
                {
                    m_Scratch.Add(entry);
                }
            }

            foreach (var entry in m_Scratch)
            {
                m_Given.Remove(entry);
            }
        }

        /// <summary>New session: nobody has been given anything.</summary>
        public void Clear() => m_Given.Clear();

        /// <summary>The tattoo artist picks the design herself (FG-4): any design but the one the player already wears.</summary>
        public static FaceTattoo PickTattoo(FaceTattoo current, Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            // Designs are 1 to Count - 1. Skip the current one by drawing from one fewer and stepping over it.
            var designs = AppearanceExtras.FaceTattooCount - 1;
            var wearsOne = current != FaceTattoo.None && (int)current > 0 && (int)current < AppearanceExtras.FaceTattooCount;
            var pick = 1 + random.Next(wearsOne ? designs - 1 : designs);
            if (wearsOne && pick >= (int)current)
            {
                pick++;
            }

            return (FaceTattoo)pick;
        }

        /// <summary>Where a cellmate stands, relative to the cell's centre.</summary>
        public static PlanePoint SpotOf(Cellmate cellmate) =>
            cellmate == Cellmate.OldTimer ? CellmateTuning.OldTimerSpot : CellmateTuning.TattooArtistSpot;

        /// <summary>
        /// Is a player at <paramref name="player"/> (relative to the cell's centre) within talking reach of the cellmate?
        /// The host passes <see cref="CellmateTuning.ServerTalkSlack"/> as <paramref name="extra"/>.
        /// </summary>
        public static bool InReach(PlanePoint player, Cellmate cellmate, float extra = 0f) =>
            player.DistanceTo(SpotOf(cellmate)) <= CellmateTuning.TalkRadius + extra;

        /// <summary>
        /// The cellmate a player at <paramref name="player"/> (relative to the cell's centre) faces when looking along
        /// <paramref name="yawDegrees"/> (0 = +Z, 90 = +X, like a Unity yaw). False when nobody is both in reach and in view.
        /// </summary>
        public static bool TryFindFacing(PlanePoint player, float yawDegrees, out Cellmate cellmate)
        {
            cellmate = Cellmate.OldTimer;
            var best = double.MaxValue;
            var found = false;
            foreach (Cellmate candidate in Enum.GetValues(typeof(Cellmate)))
            {
                if (!InReach(player, candidate))
                {
                    continue;
                }

                var spot = SpotOf(candidate);
                var toward = Math.Atan2(spot.X - player.X, spot.Z - player.Z) * 180.0 / Math.PI;
                var off = Math.Abs(DeltaDegrees(yawDegrees, toward));
                if (off <= CellmateTuning.FacingDegrees && off < best)
                {
                    best = off;
                    cellmate = candidate;
                    found = true;
                }
            }

            return found;
        }

        static double DeltaDegrees(double from, double to)
        {
            var delta = (to - from) % 360.0;
            if (delta > 180.0)
            {
                delta -= 360.0;
            }
            else if (delta < -180.0)
            {
                delta += 360.0;
            }

            return delta;
        }
    }
}
