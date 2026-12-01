using System;
using System.Collections.Generic;
using CircusGame.Night;

namespace CircusGame.EasterEggs
{
    /// <summary>
    /// The host's rules for the easter-egg houses (Q31, Q40): which puzzle is solved, and who has already got what.
    /// Each player gets each house's legendary ability once per session. The hidden plate's state is shared (when
    /// someone opens the hatch, it is open for the whole crew), but every player still claims their own reward.
    /// Plain C# with no Unity or Netcode, so it is dotnet-tested; the runtime only feeds it positions, the time of
    /// day and what the player carries, and hands out the ability when <see cref="TryKnock"/> says
    /// <see cref="EasterEggResult.Granted"/>.
    /// </summary>
    public sealed class EasterEggRules
    {
        readonly HashSet<(ulong, EasterEggHouse)> m_Claimed = new HashSet<(ulong, EasterEggHouse)>();
        readonly PressurePlate m_Plate = new PressurePlate();

        /// <summary>The hidden plate.</summary>
        public PressurePlate Plate => m_Plate;

        /// <summary>Has this player already got this house's ability?</summary>
        public bool HasClaimed(ulong clientId, EasterEggHouse house) => m_Claimed.Contains((clientId, house));

        /// <summary>
        /// A player knocks on a house. <paramref name="isNight"/> is the time of day, <paramref name="held"/> what they
        /// carry. Marks the house as claimed for the player when the result is <see cref="EasterEggResult.Granted"/>;
        /// for the fortune teller the caller must then take the pack out of the player's hands.
        /// </summary>
        public EasterEggResult TryKnock(ulong clientId, EasterEggHouse house, bool isNight, NightItem held)
        {
            if (HasClaimed(clientId, house))
            {
                return EasterEggResult.AlreadyClaimed;
            }

            var result = Check(house, isNight, held);
            if (result == EasterEggResult.Granted)
            {
                m_Claimed.Add((clientId, house));
            }

            return result;
        }

        /// <summary>Takes a claim back, for when the ability could not be handed out after all.</summary>
        public void Unclaim(ulong clientId, EasterEggHouse house) => m_Claimed.Remove((clientId, house));

        /// <summary>Forgets a player who left, so a recycled client id doesn't inherit their claims.</summary>
        public void Forget(ulong clientId) => m_Claimed.RemoveWhere(entry => entry.Item1 == clientId);

        /// <summary>New session: nothing claimed, the hatch shut.</summary>
        public void Reset()
        {
            m_Claimed.Clear();
            m_Plate.Reset();
        }

        EasterEggResult Check(EasterEggHouse house, bool isNight, NightItem held)
        {
            switch (house)
            {
                case EasterEggHouse.NightDoor:
                    return isNight ? EasterEggResult.Granted : EasterEggResult.DoorLockedByDay;
                case EasterEggHouse.HiddenPlate:
                    return m_Plate.IsOpen ? EasterEggResult.Granted : EasterEggResult.HatchShut;
                case EasterEggHouse.FortuneTeller:
                    if (held.Kind != NightItemKind.Pack)
                    {
                        return EasterEggResult.NoPack;
                    }

                    return held.Quality >= EasterEggTuning.MinPackQuality ? EasterEggResult.Granted : EasterEggResult.PackTooPoor;
                default:
                    throw new ArgumentOutOfRangeException(nameof(house));
            }
        }
    }
}
