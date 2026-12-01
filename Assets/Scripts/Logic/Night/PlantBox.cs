using System;

namespace CircusGame.Night
{
    /// <summary>
    /// One plant box in the back room (#37, spec 4.1): empty, growing or ready. A seed is planted, watered once, and
    /// grows by time (half speed while unwatered). Care decides the quality of the leaves. Plain C#; the server ticks
    /// it and clients mirror it with <see cref="Load"/>.
    /// </summary>
    public sealed class PlantBox
    {
        float m_Grown;

        public PlantState State { get; private set; }

        public WaterCare Water { get; private set; }

        /// <summary>0 to 100: how far the plant has grown.</summary>
        public int Percent => State == PlantState.Ready ? 100 : (int)(m_Grown / GrowTuning.GrowSeconds * 100f);

        /// <summary>0 (empty), 1 or 2 (growing), 3 (ready): the visible size stage for the grey-box plant.</summary>
        public int Stage
        {
            get
            {
                if (State == PlantState.Empty)
                {
                    return 0;
                }

                return State == PlantState.Ready ? 3 : 1 + Math.Min(1, Percent / 50);
            }
        }

        public bool CanPlant => State == PlantState.Empty;

        public bool CanWater => State == PlantState.Growing && Water == WaterCare.None;

        public bool CanHarvest => State == PlantState.Ready;

        /// <summary>Quality of the leaves this plant gives, by how it was watered.</summary>
        public int LeafQuality
        {
            get
            {
                switch (Water)
                {
                    case WaterCare.OnTime:
                        return GrowTuning.QualityOnTimeWater;
                    case WaterCare.Late:
                        return GrowTuning.QualityLateWater;
                    default:
                        return GrowTuning.QualityNeglected;
                }
            }
        }

        public bool Plant()
        {
            if (!CanPlant)
            {
                return false;
            }

            State = PlantState.Growing;
            Water = WaterCare.None;
            m_Grown = 0f;
            return true;
        }

        /// <summary>Waters the plant once. Within <see cref="GrowTuning.WaterWindowSeconds"/> of growth it counts as on time.</summary>
        public bool TryWater()
        {
            if (!CanWater)
            {
                return false;
            }

            Water = m_Grown <= GrowTuning.WaterWindowSeconds ? WaterCare.OnTime : WaterCare.Late;
            return true;
        }

        /// <summary>Empties the box and returns the leaves, or <see cref="NightItem.Empty"/> if nothing is ready.</summary>
        public NightItem Harvest()
        {
            if (!CanHarvest)
            {
                return NightItem.Empty;
            }

            var leaves = new NightItem(NightItemKind.FreshLeaves, Additive.None, LeafQuality, GrowTuning.BundlesPerHarvest);
            State = PlantState.Empty;
            Water = WaterCare.None;
            m_Grown = 0f;
            return leaves;
        }

        /// <summary>Grows the plant. Returns true when the percent or state changed (worth telling clients).</summary>
        public bool Tick(float deltaTime)
        {
            if (State != PlantState.Growing || deltaTime <= 0f)
            {
                return false;
            }

            var before = Percent;
            m_Grown += deltaTime * (Water == WaterCare.None ? GrowTuning.UnwateredSpeed : 1f);
            if (m_Grown >= GrowTuning.GrowSeconds)
            {
                m_Grown = GrowTuning.GrowSeconds;
                State = PlantState.Ready;
                return true;
            }

            return Percent != before;
        }

        /// <summary>Replaces the state with one received from the server. Clients only.</summary>
        public void Load(PlantState state, WaterCare water, int percent)
        {
            State = state;
            Water = state == PlantState.Empty ? WaterCare.None : water;
            if (state == PlantState.Ready)
            {
                m_Grown = GrowTuning.GrowSeconds;
            }
            else
            {
                m_Grown = state == PlantState.Empty ? 0f : Math.Max(0, Math.Min(99, percent)) / 100f * GrowTuning.GrowSeconds;
            }
        }
    }
}
