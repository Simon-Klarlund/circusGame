namespace CircusGame.Manual
{
    /// <summary>One page of Viorel's manual: an angry heading, a doodle and a few scrawled lines.</summary>
    public sealed class ManualPage
    {
        public ManualPage(string heading, ManualDoodle doodle, string[] lines)
        {
            Heading = heading;
            Doodle = doodle;
            Lines = lines ?? new string[0];
        }

        public string Heading { get; }
        public ManualDoodle Doodle { get; }
        public string[] Lines { get; }
    }
}
