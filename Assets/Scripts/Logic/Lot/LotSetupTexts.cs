namespace CircusGame.Lot
{
    /// <summary>English player text for setting up the lot (CH-1, CH-6).</summary>
    public static class LotSetupTexts
    {
        public static string ItemName(LotItem item)
        {
            switch (item)
            {
                case LotItem.Tent: return "tent";
                case LotItem.Ladders: return "ladders";
                case LotItem.PackTable: return "cigarette table";
                case LotItem.Mirror: return "mirror";
                case LotItem.Ring: return "ring";
                case LotItem.Benches: return "benches";
                case LotItem.TicketBooth: return "ticket booth";
                default: return "crate";
            }
        }

        public static string Objective(LotStep step, int gearPlaced, int gearTotal)
        {
            switch (step)
            {
                case LotStep.CarryTent: return "Carry the tent from the truck to the tent spot";
                case LotStep.RaiseTent: return "Raise the big top together";
                case LotStep.UnpackGear: return $"Unpack the circus from the truck ({gearPlaced}/{gearTotal})";
                default: return null;
            }
        }

        public static string StartLockReason(LotStep step)
        {
            switch (step)
            {
                case LotStep.CarryTent:
                case LotStep.RaiseTent: return "There is no tent yet. Raise the big top first.";
                case LotStep.UnpackGear: return "The circus is still packed. Unpack the truck first.";
                default: return null;
            }
        }

        public static string TakePrompt(LotItem item) => $"E: Take the {ItemName(item)}";
        public static string PutBackPrompt(LotItem item) => $"E: Put the {ItemName(item)} back on the truck";
        public const string PlaceTentPrompt = "E: Put the tent down here";
        public static string UnpackPrompt(LotItem item) => $"E: Unpack the {ItemName(item)}";
        /// <summary>The peg minigame's hint (#260): the one holding the mast keeps E down, the others hammer on the beat.</summary>
        public const string HammerHint = "Click on the beat to hammer pegs: counts as another pair of hands";

        public const string RaisePrompt = "Hold E: Raise the tent (more hands are faster)";
        public const string GearNeedsTent = "Raise the tent before you unpack the rest.";
        public static string CarryHint(LotItem item)
        {
            switch (LotSetup.PlaceFor(item))
            {
                case LotPlace.TentSpot: return "Carry the tent to the marked spot";
                case LotPlace.BigTop: return $"Carry the {ItemName(item)} into the big top";
                case LotPlace.Entrance: return "Carry the ticket booth to the big top's entrance";
                default: return $"Carry the {ItemName(item)} into the prep room";
            }
        }

        public const string TentSpotSign = "TENT GOES HERE";
        public const string TentUp = "The big top is up!";
        public const string AllUnpacked = "The circus is ready for its first show.";
        public const string HangPosterPrompt = "E: Hang a poster";
        public static string PostersObjective(int hung, int total) => $"Hang posters around town so people come to the show ({hung}/{total})";

        public const string DebugFinish = "F4: finish the setup (host, debug)";
    }
}
