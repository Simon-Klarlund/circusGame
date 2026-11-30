using System;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// Who sits where in the truck. Seat <see cref="DriverSeat"/> drives; the other seats are on the bed.
    /// The server owns this and mirrors it to clients. A client can only hold one seat at a time.
    /// </summary>
    public sealed class TruckSeats
    {
        /// <summary>The seat whose occupant drives.</summary>
        public const int DriverSeat = 0;

        /// <summary>Marks a free seat. Netcode never hands out this client id.</summary>
        public const ulong Empty = ulong.MaxValue;

        readonly ulong[] m_Occupants;

        public TruckSeats(int seatCount)
        {
            if (seatCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(seatCount), seatCount, "A truck needs at least the driver's seat.");
            }

            m_Occupants = new ulong[seatCount];
            Clear();
        }

        public int Count => m_Occupants.Length;

        public bool HasDriver => m_Occupants[DriverSeat] != Empty;

        /// <summary>The client in <paramref name="seat"/>, or <see cref="Empty"/>.</summary>
        public ulong this[int seat] => m_Occupants[seat];

        /// <summary>The seat <paramref name="clientId"/> sits in, or -1.</summary>
        public int SeatOf(ulong clientId)
        {
            for (var seat = 0; seat < m_Occupants.Length; seat++)
            {
                if (m_Occupants[seat] == clientId)
                {
                    return seat;
                }
            }

            return -1;
        }

        /// <summary>
        /// Seats <paramref name="clientId"/>. Someone who walks up to the cab gets the wheel if it's free; anyone else
        /// gets a bed seat. Either way they get whatever is left rather than nothing, so a full bed doesn't stop a
        /// player from driving.
        /// </summary>
        /// <returns>False if the client is already seated or the truck is full.</returns>
        public bool TryTake(ulong clientId, bool preferDriver, out int seat)
        {
            if (clientId == Empty)
            {
                throw new ArgumentException("Not a valid client id.", nameof(clientId));
            }

            seat = -1;
            if (SeatOf(clientId) >= 0)
            {
                return false;
            }

            if (preferDriver && m_Occupants[DriverSeat] == Empty)
            {
                seat = DriverSeat;
            }
            else
            {
                for (var candidate = 1; candidate < m_Occupants.Length; candidate++)
                {
                    if (m_Occupants[candidate] == Empty)
                    {
                        seat = candidate;
                        break;
                    }
                }

                if (seat < 0 && m_Occupants[DriverSeat] == Empty)
                {
                    seat = DriverSeat;
                }
            }

            if (seat < 0)
            {
                return false;
            }

            m_Occupants[seat] = clientId;
            return true;
        }

        /// <summary>Frees the seat <paramref name="clientId"/> held, if any.</summary>
        public bool Release(ulong clientId, out int seat)
        {
            seat = clientId == Empty ? -1 : SeatOf(clientId);
            if (seat < 0)
            {
                return false;
            }

            m_Occupants[seat] = Empty;
            return true;
        }

        public void Clear()
        {
            for (var seat = 0; seat < m_Occupants.Length; seat++)
            {
                m_Occupants[seat] = Empty;
            }
        }
    }
}
