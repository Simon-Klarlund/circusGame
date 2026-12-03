namespace CircusGame.Hire
{
    /// <summary>English player text for the hire scene (CH-1, LOT-1, LOT-3).</summary>
    public static class HireTexts
    {
        public const string HirePrompt = "E: Hire her";
        public const string HireTitle = "Stefan Lazar";
        public const string Hired = "You're hired!";

        public static string Objective(HirePhase phase)
        {
            switch (phase)
            {
                case HirePhase.Pending: return "Park the truck in the marked field";
                case HirePhase.Walking: return "Someone is walking up to the truck…";
                case HirePhase.Waiting: return "Talk to the bearded woman by the truck";
                case HirePhase.Handout: return "Take the phone Stefan hands you";
                default: return null;
            }
        }

        public static string StefanLine(HirePhase phase)
        {
            switch (phase)
            {
                case HirePhase.Handout: return "Finally. Phones for everyone. Old, but they ring. Press Tab.";
                case HirePhase.Waiting: return "I do hair, beards and tricks. Mostly beards. I work for cigarettes.";
                default: return null;
            }
        }

        public const string PhoneLocked = "You don't have a phone yet.";

        public const string LandlordTitle = "The landlord";
        public static readonly string PayPrompt = $"E: Pay the rent ({HireTuning.RentLei} lei)";
        public static readonly string RentObjective = $"Pay the landlord his rent: {HireTuning.RentLei} lei (Viorel's envelope)";
        public static readonly string RentShort = $"You need {HireTuning.RentLei} clean lei for the rent";
        public const string RentPaid = "Rent paid. The lot is yours.";
        public const string LandlordLine = "My lot, my rules. Rent first, then you can juggle. Nothing personal. Mostly personal.";
        public const string LandlordPaidLine = "Pleasure. Don't burn it down. Again.";    }
}
