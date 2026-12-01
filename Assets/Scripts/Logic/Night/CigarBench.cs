using System;

namespace CircusGame.Night
{
    /// <summary>
    /// The cigar bench (#46, CG-2): one home-grown dried leaf at a time is wrapped by hand in
    /// <see cref="CigarTuning.WrapTurns"/> turns, then sits in the press for <see cref="CigarTuning.PressSeconds"/>
    /// before the cigar can be taken. Plain C#; the server owns it and clients mirror it with <see cref="Load"/>.
    /// </summary>
    public sealed class CigarBench
    {
        float m_PressElapsed;
        float m_Cooldown;

        public CigarBenchState State { get; private set; }

        /// <summary>Quality of the leaf on the bench, or 0 when it is empty.</summary>
        public int LeafQuality { get; private set; }

        /// <summary>Wrap turns done on the leaf (0 to <see cref="CigarTuning.WrapTurns"/>).</summary>
        public int Turns { get; private set; }

        /// <summary>0 to 100 of the pressing time, for the view and the prompt.</summary>
        public int PressPercent
        {
            get
            {
                switch (State)
                {
                    case CigarBenchState.Ready:
                        return 100;
                    case CigarBenchState.Pressing:
                        return (int)(Math.Min(m_PressElapsed, CigarTuning.PressSeconds) / CigarTuning.PressSeconds * 100f);
                    default:
                        return 0;
                }
            }
        }

        public bool IsEmpty => State == CigarBenchState.Empty;

        /// <summary>True while a leaf waits for its next wrap turn and the hands have rested long enough.</summary>
        public bool CanWrap => State == CigarBenchState.Wrapping && m_Cooldown <= 0f;

        /// <summary>The quality the cigar on the bench will have (leaf plus <see cref="CigarTuning.QualityBonus"/>).</summary>
        public int CigarQuality => Quality(LeafQuality);

        /// <summary>The quality of a cigar wrapped from a leaf of <paramref name="leafQuality"/>.</summary>
        public static int Quality(int leafQuality) =>
            Math.Max(0, Math.Min(NightItem.MaxQuality, leafQuality + CigarTuning.QualityBonus));

        /// <summary>
        /// True for the leaf a cigar is wrapped from: dried tobacco from the crew's own plants (CG-2). The shelf's starter
        /// tobacco is cut for blending, so it is not whole leaf.
        /// </summary>
        public static bool IsWrapLeaf(NightItem item) =>
            item.Kind == NightItemKind.DriedTobacco && !BackRoomFactory.GoesToShelf(item);

        /// <summary>Lays a leaf on the empty bench. Returns false if the bench is taken or it is not a wrap leaf.</summary>
        public bool TryPutLeaf(NightItem leaf)
        {
            if (!IsEmpty || !IsWrapLeaf(leaf))
            {
                return false;
            }

            Clear();
            State = CigarBenchState.Wrapping;
            LeafQuality = leaf.Quality;
            return true;
        }

        /// <summary>One wrap turn. The last turn puts the cigar in the press. Returns false while the hands must rest.</summary>
        public bool TryWrap()
        {
            if (!CanWrap)
            {
                return false;
            }

            Turns++;
            m_Cooldown = CigarTuning.WrapCooldownSeconds;
            if (Turns >= CigarTuning.WrapTurns)
            {
                Turns = CigarTuning.WrapTurns;
                State = CigarBenchState.Pressing;
                m_PressElapsed = 0f;
            }

            return true;
        }

        /// <summary>Takes the finished cigar, or <see cref="NightItem.Empty"/> if none is ready.</summary>
        public NightItem TakeCigar()
        {
            if (State != CigarBenchState.Ready)
            {
                return NightItem.Empty;
            }

            var cigar = new NightItem(NightItemKind.Cigar, Additive.None, CigarQuality);
            Clear();
            return cigar;
        }

        /// <summary>
        /// Lets the hands rest and the press work. <paramref name="pressing"/> is false while the factory is closed, so
        /// the press only runs at night (like the rack, GD-4). Returns true when the state or the whole percent changed.
        /// </summary>
        public bool Tick(float deltaTime, bool pressing = true)
        {
            if (deltaTime <= 0f)
            {
                return false;
            }

            m_Cooldown = Math.Max(0f, m_Cooldown - deltaTime);
            if (State != CigarBenchState.Pressing || !pressing)
            {
                return false;
            }

            var percent = PressPercent;
            m_PressElapsed += deltaTime;
            if (m_PressElapsed >= CigarTuning.PressSeconds)
            {
                State = CigarBenchState.Ready;
                return true;
            }

            return PressPercent != percent;
        }

        /// <summary>Replaces the bench with a state received from the server. Clients only.</summary>
        public void Load(CigarBenchState state, int leafQuality, int turns, int pressPercent)
        {
            Clear();
            if (state == CigarBenchState.Empty || state > CigarBenchState.Ready)
            {
                return;
            }

            State = state;
            LeafQuality = Math.Max(0, Math.Min(NightItem.MaxQuality, leafQuality));
            Turns = state == CigarBenchState.Wrapping
                ? Math.Max(0, Math.Min(CigarTuning.WrapTurns - 1, turns))
                : CigarTuning.WrapTurns;
            if (state == CigarBenchState.Pressing)
            {
                m_PressElapsed = Math.Max(0, Math.Min(99, pressPercent)) / 100f * CigarTuning.PressSeconds;
            }
        }

        void Clear()
        {
            State = CigarBenchState.Empty;
            LeafQuality = 0;
            Turns = 0;
            m_PressElapsed = 0f;
            m_Cooldown = 0f;
        }
    }
}
