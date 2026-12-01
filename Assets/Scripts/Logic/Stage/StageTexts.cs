namespace CircusGame.Stage
{
    /// <summary>English player-facing texts for the stage builder.</summary>
    public static class StageTexts
    {
        public static string ForError(PlacementError error)
        {
            switch (error)
            {
                case PlacementError.None: return string.Empty;
                case PlacementError.UnknownPart: return "That part doesn't exist.";
                case PlacementError.InvalidLength: return "That length won't work.";
                case PlacementError.OutOfBounds: return "Outside the stage or too high.";
                case PlacementError.Overlaps: return "Something is already there.";
                case PlacementError.NotSupported: return "Must stand on the floor or on something that can hold it.";
                case PlacementError.NothingToHangFrom: return "Aim at a platform to hang it up.";
                case PlacementError.TooManyParts: return "The stage is full.";
                case PlacementError.Locked: return "You can't build while the show is running.";
                case PlacementError.Reserved: return "The middle of the ring is for Stefan's ladder.";
                default: return "Can't be placed here.";
            }
        }

        public static string ForRemoval(RemovalReason reason, int count)
        {
            switch (reason)
            {
                case RemovalReason.Toppled: return $"It toppled! ({count} parts)";
                case RemovalReason.Fell: return $"{count} dele faldt ned.";
                default: return string.Empty;
            }
        }
    }
}
