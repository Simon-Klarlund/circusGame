namespace CircusGame.PreShow
{
    /// <summary>English player text for the time before the show (CH-1, SH-2, SH-4).</summary>
    public static class PreShowTexts
    {
        public static string RoleName(PreShowRole role)
        {
            switch (role)
            {
                case PreShowRole.TicketSeller: return "ticket seller";
                case PreShowRole.Barker: return "barker";
                case PreShowRole.Kiosk: return "kiosk";
                case PreShowRole.Helper: return "Stefan's helper";
                default: return "no job";
            }
        }

        public static string TakePrompt(PreShowRole role) => $"E: Work as {RoleName(role)}";

        public static string TakenPrompt(PreShowRole role) => $"The {RoleName(role)} job is taken";

        public static string LeavePrompt(PreShowRole role) => $"E: Stop working as {RoleName(role)}";

        public static string WorkPrompt(PreShowRole role)
        {
            switch (role)
            {
                case PreShowRole.TicketSeller: return "E: Hand over the change (Left/Right: count it out. Hold E: quit this job)";
                case PreShowRole.Barker: return "E: Shout when the marker hits the target (Left/Right: pick a shout. Hold E: quit this job)";
                case PreShowRole.Kiosk: return "E: Sell a snack (Hold E: quit this job)";
                case PreShowRole.Helper: return "E: Care for the beard when the marker hits the target (Left/Right: pick the tool. Hold E: quit this job)";
                default: return null;
            }
        }

        public static string Objective(int inside, int needed) =>
            inside >= needed ? "Start the show at the ring" : $"Take a job and let people in: {inside} inside, {needed} needed to start";

        public static string StartLockReason(int inside, int needed) =>
            $"Not enough people yet: {inside} of {needed} inside";

        public const string NoticedShout = "Hey! That is not the right change!";

        public static string CareTool(int index) => index == 0 ? "Comb" : index == 1 ? "Powder" : "Dye";

        public static string CareResult(ShoutHit hit) =>
            hit == ShoutHit.Perfect ? "Perfect! The beard looks magnificent." : hit == ShoutHit.Ok ? "Nicely done." : "A bit rough, but it will do.";

        public static string WrongTool(int next) => next >= BeardCare.StepCount ? "The beard is done." : $"Not that one. Next up: {CareTool(next).ToLowerInvariant()}.";

        public static string Customer(int note, int price) => $"Customer pays {note} lei for a {price} lei ticket";

        public static string ChangeCount(int given) => $"Change: {given} lei";

        public static string ChangeResultLine(ChangeResult r)
        {
            if (r.Noticed)
            {
                return r.WalkedOut > 0 ? "Short change! The customer storms off and others leave with them." : "Short change! The customer storms off.";
            }

            return r.Profit > 0 ? $"Sold. You pocket {r.Profit} lei." : "Sold. Fair change.";
        }

        public const string ThiefInLine = "THIEF in the line! People are leaving!";

        public static string ShoutResult(ShoutHit hit) =>
            hit == ShoutHit.Perfect ? "Perfect shout! The crowd comes running." : hit == ShoutHit.Ok ? "Good shout." : "Missed the beat. Few people turn.";

        public static string Shouts(int index)
        {
            switch (((index % BarkerShout.ShoutCount) + BarkerShout.ShoutCount) % BarkerShout.ShoutCount)
            {
                case 0: return "Come see the BEARDED LADY!";
                case 1: return "Step right up! Tonight only!";
                default: return "Freaks, fire and cigarettes!";
            }
        }
    }
}
