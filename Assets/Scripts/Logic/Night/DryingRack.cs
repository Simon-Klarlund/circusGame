using System;

namespace CircusGame.Night
{
    /// <summary>
    /// The drying rack (#37, spec 4.2): <see cref="GrowTuning.DryingHooks"/> hooks, each holding one bundle of leaves.
    /// A bundle dries in <see cref="GrowTuning.DrySeconds"/>; left hanging too long it turns brittle and gives lower
    /// quality. Plain C#; the server ticks it and clients mirror it with <see cref="Load"/>.
    /// </summary>
    public sealed class DryingRack
    {
        readonly float[] m_Elapsed = new float[GrowTuning.DryingHooks];
        readonly int[] m_Quality = new int[GrowTuning.DryingHooks];
        readonly bool[] m_Used = new bool[GrowTuning.DryingHooks];

        public int HookCount => GrowTuning.DryingHooks;

        public HookState StateOf(int hook)
        {
            if (hook < 0 || hook >= m_Used.Length || !m_Used[hook])
            {
                return HookState.Empty;
            }

            if (m_Elapsed[hook] < GrowTuning.DrySeconds)
            {
                return HookState.Drying;
            }

            return m_Elapsed[hook] < GrowTuning.DrySeconds + GrowTuning.CrispAfterSeconds ? HookState.Dried : HookState.Crisp;
        }

        /// <summary>0 to 100 of the drying time, for the visible green-to-brown colour.</summary>
        public int PercentOf(int hook) =>
            StateOf(hook) == HookState.Empty ? 0 : (int)(Math.Min(m_Elapsed[hook], GrowTuning.DrySeconds) / GrowTuning.DrySeconds * 100f);

        /// <summary>Quality of the leaves that were hung up (before the brittle penalty).</summary>
        public int LeafQualityOf(int hook) => StateOf(hook) == HookState.Empty ? 0 : m_Quality[hook];

        public bool HasFreeHook => FreeHook() >= 0;

        public int FreeHookCount
        {
            get
            {
                var free = 0;
                for (var i = 0; i < m_Used.Length; i++)
                {
                    free += m_Used[i] ? 0 : 1;
                }

                return free;
            }
        }

        public bool HasFinished => FinishedHook() >= 0;

        /// <summary>The first hook with a bundle that is dry (or brittle), or -1.</summary>
        public int FinishedHook()
        {
            for (var i = 0; i < m_Used.Length; i++)
            {
                var state = StateOf(i);
                if (state == HookState.Dried || state == HookState.Crisp)
                {
                    return i;
                }
            }

            return -1;
        }

        int FreeHook()
        {
            for (var i = 0; i < m_Used.Length; i++)
            {
                if (!m_Used[i])
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Hangs one bundle of fresh leaves on a free hook. Returns false if there is none.</summary>
        public bool TryHang(int leafQuality)
        {
            var hook = FreeHook();
            if (hook < 0)
            {
                return false;
            }

            m_Used[hook] = true;
            m_Elapsed[hook] = 0f;
            m_Quality[hook] = Math.Max(0, Math.Min(NightItem.MaxQuality, leafQuality));
            return true;
        }

        /// <summary>Takes the first finished bundle as dried tobacco, or <see cref="NightItem.Empty"/> if none is.</summary>
        public NightItem TakeFinished()
        {
            var hook = FinishedHook();
            if (hook < 0)
            {
                return NightItem.Empty;
            }

            var quality = m_Quality[hook];
            if (StateOf(hook) == HookState.Crisp)
            {
                quality -= GrowTuning.CrispQualityPenalty;
            }

            m_Used[hook] = false;
            m_Elapsed[hook] = 0f;
            return new NightItem(NightItemKind.DriedTobacco, Additive.None, quality);
        }

        /// <summary>Dries the hanging bundles. Returns true when a hook changed state or percent.</summary>
        public bool Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return false;
            }

            var changed = false;
            for (var i = 0; i < m_Used.Length; i++)
            {
                if (!m_Used[i])
                {
                    continue;
                }

                var state = StateOf(i);
                var percent = PercentOf(i);
                m_Elapsed[i] = Math.Min(m_Elapsed[i] + deltaTime, GrowTuning.DrySeconds + GrowTuning.CrispAfterSeconds);
                changed |= StateOf(i) != state || PercentOf(i) != percent;
            }

            return changed;
        }

        /// <summary>Replaces one hook with a state received from the server. Clients only.</summary>
        public void Load(int hook, HookState state, int leafQuality, int percent)
        {
            if (hook < 0 || hook >= m_Used.Length)
            {
                return;
            }

            m_Used[hook] = state != HookState.Empty;
            m_Quality[hook] = Math.Max(0, Math.Min(NightItem.MaxQuality, leafQuality));
            switch (state)
            {
                case HookState.Drying:
                    m_Elapsed[hook] = Math.Max(0, Math.Min(99, percent)) / 100f * GrowTuning.DrySeconds;
                    break;
                case HookState.Dried:
                    m_Elapsed[hook] = GrowTuning.DrySeconds;
                    break;
                case HookState.Crisp:
                    m_Elapsed[hook] = GrowTuning.DrySeconds + GrowTuning.CrispAfterSeconds;
                    break;
                default:
                    m_Elapsed[hook] = 0f;
                    break;
            }
        }
    }
}
