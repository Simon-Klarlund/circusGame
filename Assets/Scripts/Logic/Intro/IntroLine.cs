namespace CircusGame.Intro
{
    /// <summary>One line of intro dialogue (English, shown to the players). <see cref="Where"/> is the place it is about.</summary>
    public sealed class IntroLine
    {
        public IntroLine(string text, IntroLocation where = IntroLocation.None)
        {
            Text = text;
            Where = where;
        }

        public string Text { get; }

        public IntroLocation Where { get; }
    }
}
