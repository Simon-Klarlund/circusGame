namespace CircusGame.Night
{
    /// <summary>
    /// Which back room stations exist in the caravan and which need the big top's real back room (LOT-7, CH-14). The
    /// caravan is small and cramped with room for two stations: blending and rolling (with the shelf, jars, workbench and
    /// pack holder that belong to them). Growing, drying and every purchased expansion need <see cref="Expansion.BigTopRoom"/>.
    /// </summary>
    public static class CaravanStages
    {
        public static bool NeedsBigTopRoom(FactoryTarget target)
        {
            switch (target)
            {
                case FactoryTarget.SeedTray:
                case FactoryTarget.PlantBox1:
                case FactoryTarget.PlantBox2:
                case FactoryTarget.PlantBox3:
                case FactoryTarget.PlantBox4:
                case FactoryTarget.DryingRack:
                case FactoryTarget.RollingMachine:
                case FactoryTarget.SecretRoom:
                case FactoryTarget.CigarBench:
                    return true;
                default:
                    return false;
            }
        }
    }
}
