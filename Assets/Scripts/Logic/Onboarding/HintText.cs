namespace CircusGame.Onboarding
{
    /// <summary>One hint card: a short heading and one or two sentences.</summary>
    public sealed class HintText
    {
        public HintText(string title, string body)
        {
            Title = title;
            Body = body;
        }

        public string Title { get; }

        public string Body { get; }
    }
}
