namespace CircusGame.Vehicles
{
    /// <summary>English player text for the truck's seats on the drive (CH-1, AR-4, HUD-1).</summary>
    public static class TruckCabTexts
    {
        public const string DriverHint = "W/S: drive    A/D: steer    Space: handbrake    V: horn";
        public const string PassengerHint = "R: radio    T: roll the windows";

        public static string ChannelName(byte channel)
        {
            switch (channel)
            {
                case 0: return "Radio off";
                case 1: return "Radio Dunarea: manele all day";
                case 2: return "Braila FM: yesterday's hits";
                case 3: return "Static (and maybe a football match)";
                default: return "Radio";
            }
        }

        public static string Windows(bool up) => up ? "Windows up" : "Windows down";
    }
}
