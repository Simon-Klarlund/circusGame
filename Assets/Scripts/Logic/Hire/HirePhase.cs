namespace CircusGame.Hire
{
    /// <summary>Where the "Stefan wants a job" scene is (LOT-1, LOT-3). New values go at the end.</summary>
    public enum HirePhase : byte
    {
        /// <summary>No hire scene: everything is open (sessions that skip the lobby or the intro).</summary>
        Off = 0,

        /// <summary>The crew is still driving in or parking; Stefan is not there yet.</summary>
        Pending = 1,

        /// <summary>Stefan walks onto the lot with her suitcase and her sign.</summary>
        Walking = 2,

        /// <summary>She stands by the truck with "WILL WORK FOR CIGARETTES"; one player can hire her.</summary>
        Waiting = 3,

        /// <summary>"You're hired." She hands everyone an old flip phone.</summary>
        Handout = 4,

        /// <summary>Done: the phone is unlocked.</summary>
        Done = 5,
    }
}
