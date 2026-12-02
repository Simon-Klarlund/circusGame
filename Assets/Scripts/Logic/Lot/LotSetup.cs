using System;
using System.Collections.Generic;

namespace CircusGame.Lot
{
    /// <summary>
    /// Setting up the empty circus lot after the arrival (CH-6, CH-12): the tent and the prep room gear lie packed on
    /// the truck bed. Someone carries the tent to the marked spot, the crew raises it together (more hands are faster),
    /// and then the gear is carried into the prep room. Each player carries one item at a time. While the lot is being
    /// set up the show can't start. Only the host owns the real one; clients get a copy through <see cref="SetState"/>.
    /// A game that skips the arrival starts with everything already standing (<see cref="IsActive"/> false).
    /// </summary>
    public sealed class LotSetup
    {
        /// <summary>Number of <see cref="LotItem"/> values.</summary>
        public const int ItemCount = 7;

        /// <summary>Everything but the tent, in the order it is offered from the truck: the big top's own gear first (LOT-6), then the prep room's.</summary>
        public static readonly LotItem[] Gear =
        {
            LotItem.Ring, LotItem.Benches, LotItem.TicketBooth, LotItem.Ladders, LotItem.PackTable, LotItem.Mirror,
        };

        /// <summary>Where an item is put down to stay.</summary>
        public static LotPlace PlaceFor(LotItem item)
        {
            switch (item)
            {
                case LotItem.Tent: return LotPlace.TentSpot;
                case LotItem.Ring:
                case LotItem.Benches: return LotPlace.BigTop;
                case LotItem.TicketBooth: return LotPlace.Entrance;
                default: return LotPlace.PrepRoom;
            }
        }

        readonly LotItemState[] m_States = new LotItemState[ItemCount];
        readonly ulong[] m_Carriers = new ulong[ItemCount];
        readonly LotSetupTuning m_Tuning;

        public LotSetup(LotSetupTuning tuning = null)
        {
            m_Tuning = tuning ?? LotSetupTuning.Default;
            CompleteAll();
        }

        public LotSetupTuning Tuning => m_Tuning;

        /// <summary>True while the lot is being set up. False when everything stands (also in games that skip the arrival).</summary>
        public bool IsActive { get; private set; }

        /// <summary>How far the tent is raised, 0 to 1.</summary>
        public float TentProgress { get; private set; }

        public bool TentUp => TentProgress >= 1f;

        public LotItemState StateOf(LotItem item) => m_States[(int)item];

        /// <summary>Who carries the item; only meaningful while its state is <see cref="LotItemState.Carried"/>.</summary>
        public ulong CarrierOf(LotItem item) => m_Carriers[(int)item];

        public int GearPlaced
        {
            get
            {
                var count = 0;
                foreach (var item in Gear)
                {
                    if (m_States[(int)item] == LotItemState.Placed)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public LotStep Step
        {
            get
            {
                if (!IsActive)
                {
                    return LotStep.Done;
                }

                if (m_States[(int)LotItem.Tent] != LotItemState.Placed)
                {
                    return LotStep.CarryTent;
                }

                if (!TentUp)
                {
                    return LotStep.RaiseTent;
                }

                return GearPlaced < Gear.Length ? LotStep.UnpackGear : LotStep.Done;
            }
        }

        /// <summary>The item this client carries, or null.</summary>
        public LotItem? CarriedBy(ulong clientId)
        {
            for (var i = 0; i < ItemCount; i++)
            {
                if (m_States[i] == LotItemState.Carried && m_Carriers[i] == clientId)
                {
                    return (LotItem)i;
                }
            }

            return null;
        }

        /// <summary>The next item on the truck a player could take: the tent first, the gear once the tent is up. Null when none.</summary>
        public LotItem? NextOnTruck()
        {
            if (!IsActive)
            {
                return null;
            }

            if (m_States[(int)LotItem.Tent] == LotItemState.OnTruck)
            {
                return LotItem.Tent;
            }

            if (!TentUp)
            {
                return null;
            }

            foreach (var item in Gear)
            {
                if (m_States[(int)item] == LotItemState.OnTruck)
                {
                    return item;
                }
            }

            return null;
        }

        /// <summary>Packs everything onto the truck: the lot is empty and the setup starts.</summary>
        public void Pack()
        {
            Array.Clear(m_States, 0, ItemCount);
            Array.Clear(m_Carriers, 0, ItemCount);
            TentProgress = 0f;
            IsActive = true;
        }

        /// <summary>Everything stands: the tent is up and the prep room unpacked.</summary>
        public void CompleteAll()
        {
            for (var i = 0; i < ItemCount; i++)
            {
                m_States[i] = LotItemState.Placed;
                m_Carriers[i] = 0;
            }

            TentProgress = 1f;
            IsActive = false;
        }

        public LotResult TryPickUp(ulong clientId, LotItem item)
        {
            if (!IsActive)
            {
                return LotResult.NotActive;
            }

            if (CarriedBy(clientId).HasValue)
            {
                return LotResult.HandsFull;
            }

            if (m_States[(int)item] != LotItemState.OnTruck)
            {
                return LotResult.NotOnTruck;
            }

            if (item != LotItem.Tent && !TentUp)
            {
                return LotResult.TentFirst;
            }

            m_States[(int)item] = LotItemState.Carried;
            m_Carriers[(int)item] = clientId;
            return LotResult.Ok;
        }

        /// <summary>Puts the carried item down at <paramref name="place"/>: back on the truck, the tent on its spot, gear in the prep room.</summary>
        public LotResult TryPutDown(ulong clientId, LotPlace place)
        {
            var carried = CarriedBy(clientId);
            if (!carried.HasValue)
            {
                return LotResult.NothingCarried;
            }

            var item = carried.Value;
            switch (place)
            {
                case LotPlace.TruckBed:
                    m_States[(int)item] = LotItemState.OnTruck;
                    break;
                case LotPlace.TentSpot when item == LotItem.Tent:
                    m_States[(int)item] = LotItemState.Placed;
                    break;
                case LotPlace.PrepRoom when PlaceFor(item) == LotPlace.PrepRoom:
                case LotPlace.BigTop when PlaceFor(item) == LotPlace.BigTop:
                case LotPlace.Entrance when PlaceFor(item) == LotPlace.Entrance:
                    if (!TentUp)
                    {
                        return LotResult.TentFirst;
                    }

                    m_States[(int)item] = LotItemState.Placed;
                    break;
                default:
                    return LotResult.WrongPlace;
            }

            m_Carriers[(int)item] = 0;
            FinishIfDone();
            return LotResult.Ok;
        }

        /// <summary>A player who leaves or is jailed drops what they carry; it goes back on the truck. True when something changed.</summary>
        public bool DropCarried(ulong clientId) => CarriedBy(clientId).HasValue && TryPutDown(clientId, LotPlace.TruckBed) == LotResult.Ok;

        /// <summary>
        /// The crew raises the tent: <paramref name="workers"/> players hold E at the spot for <paramref name="deltaSeconds"/>.
        /// Only once the tent lies on its spot. True on the call that finishes the tent.
        /// </summary>
        public bool Raise(int workers, float deltaSeconds)
        {
            if (Step != LotStep.RaiseTent || workers <= 0 || deltaSeconds <= 0f)
            {
                return false;
            }

            TentProgress = Math.Min(1f, TentProgress + deltaSeconds * RaiseRate(workers));
            if (!TentUp)
            {
                return false;
            }

            FinishIfDone();
            return true;
        }

        /// <summary>Tent progress per second with this many players raising it.</summary>
        public float RaiseRate(int workers)
        {
            if (workers <= 0 || m_Tuning.TentRaiseSeconds <= 0f)
            {
                return 0f;
            }

            var counted = Math.Min(workers, Math.Max(1, m_Tuning.MaxWorkers));
            return (1f + (counted - 1) * m_Tuning.HelperShare) / m_Tuning.TentRaiseSeconds;
        }

        /// <summary>Copies the host's state on a client.</summary>
        public void SetState(bool active, float tentProgress, IReadOnlyList<LotItemState> states, IReadOnlyList<ulong> carriers)
        {
            IsActive = active;
            TentProgress = Math.Max(0f, Math.Min(1f, tentProgress));
            for (var i = 0; i < ItemCount; i++)
            {
                m_States[i] = states != null && i < states.Count ? states[i] : LotItemState.Placed;
                m_Carriers[i] = carriers != null && i < carriers.Count ? carriers[i] : 0;
            }
        }

        void FinishIfDone()
        {
            if (IsActive && TentUp && m_States[(int)LotItem.Tent] == LotItemState.Placed && GearPlaced == Gear.Length)
            {
                IsActive = false;
            }
        }
    }
}
