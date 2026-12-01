namespace CircusGame.Stage
{
    /// <summary>Danish player-facing texts for the stage builder.</summary>
    public static class StageTexts
    {
        public static string ForError(PlacementError error)
        {
            switch (error)
            {
                case PlacementError.None: return string.Empty;
                case PlacementError.UnknownPart: return "Den del findes ikke.";
                case PlacementError.InvalidLength: return "Den længde går ikke.";
                case PlacementError.OutOfBounds: return "Uden for scenen eller for højt.";
                case PlacementError.Overlaps: return "Der står allerede noget.";
                case PlacementError.NotSupported: return "Skal stå på gulvet eller på noget, der kan bære.";
                case PlacementError.NothingToHangFrom: return "Sigt på en platform for at hænge den op.";
                case PlacementError.TooManyParts: return "Scenen er fuld.";
                case PlacementError.Locked: return "Man kan ikke bygge, mens showet kører.";
                case PlacementError.Reserved: return "Midten af manegen er til Stefans stige.";
                default: return "Kan ikke sættes her.";
            }
        }

        public static string ForRemoval(RemovalReason reason, int count)
        {
            switch (reason)
            {
                case RemovalReason.Toppled: return $"Det væltede! ({count} dele)";
                case RemovalReason.Fell: return $"{count} dele faldt ned.";
                default: return string.Empty;
            }
        }
    }
}
