namespace CircusGame.Intro
{
    /// <summary>Where the crew is in the first-day intro (issue #4). The numbers are sent over the network, so don't reorder.</summary>
    public enum IntroStep
    {
        /// <summary>The crew stands at the edge of Braila and has to find Stefan's rusty truck.</summary>
        Arrive = 0,

        /// <summary>Stefan is met; the opening dialogue runs one line per interaction.</summary>
        TalkToStefan = 1,

        /// <summary>"Stefan joins the crew" moment, lasts a few seconds.</summary>
        StefanJoins = 2,

        /// <summary>Waypoint to the tent and its prep room.</summary>
        GoToTent = 3,

        /// <summary>The tent is found; waiting for the first night to fall.</summary>
        WaitForNight = 4,

        /// <summary>First night: Stefan points out the back room stations one by one.</summary>
        BackRoomTour = 5,

        /// <summary>The intro is finished.</summary>
        Done = 6,

        /// <summary>The host skipped the intro, or <c>-skipintro</c> was used.</summary>
        Skipped = 7,
    }
}
