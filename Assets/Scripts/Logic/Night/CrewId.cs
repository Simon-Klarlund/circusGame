namespace CircusGame.Night
{
    /// <summary>The crew members in the grey-box night (milestone 3 spec section 6, M3-2). Stored as a byte.</summary>
    public enum CrewId : byte
    {
        Stefan = 0,
        Mouse = 1,
        BlindMan = 2,

        /// <summary>The snake man (slangemennesket, Q34), the demo's fourth artist (CR-3).</summary>
        SnakeMan = 3,

        /// <summary>The bear (#62): fast but sloppy at night. A later artist (CA-2).</summary>
        Bear = 4,

        /// <summary>The tiger (#63): works no station, guards the circus from the police bear (CA-3).</summary>
        Tiger = 5,

        /// <summary>The dwarf (#64): an average worker, at home inside the rolling machine (CA-4).</summary>
        Dwarf = 6,

        /// <summary>The very fat man (#65): slow and tires fast, but has a hidden talent (CA-5, CA-7).</summary>
        FatMan = 7,

        // The 14 approved freakshow artists (#67, FA-1). The snake person is SnakeMan above; the other 13 follow here.
        // Later artists (M6): not part of Braila's "buy everything" target. Every number is in FreakshowTuning.

        /// <summary>The blind knife thrower: cuts paper by feel, fast at the stations.</summary>
        KnifeThrower = 8,

        /// <summary>The two-headed man: the heads take turns napping, so he tires slowly.</summary>
        TwoHeadedMan = 9,

        /// <summary>The cannonball man: shoots through jobs, sloppily.</summary>
        CannonballMan = 10,

        /// <summary>The fire eater with a cold: sneezes, so his cigarettes are anything from great to ruined.</summary>
        FireEater = 11,

        /// <summary>The fakir: slow, but a bed of nails is restful; he hardly tires.</summary>
        Fakir = 12,

        /// <summary>The woman with 40 cigarettes: a connoisseur who rolls the best cigarettes of the crew.</summary>
        CigaretteWoman = 13,

        /// <summary>The strongman with glass bones: careful hands, but never carries goods to the truck.</summary>
        GlassStrongman = 14,

        /// <summary>The fortune teller: knows the blend before it is mixed, quick at the bowl.</summary>
        FortuneTeller = 15,

        /// <summary>The hypnotist: the rolling machine's rhythm puts him in a trance, quick at the machine.</summary>
        Hypnotist = 16,

        /// <summary>The smallest horse in the world: works no station and carries nothing; a stage act only.</summary>
        SmallestHorse = 17,

        /// <summary>The tattooed grandmother: steady old hands, but she tires quickly.</summary>
        TattooedGrandmother = 18,

        /// <summary>The mime: mimes the blend first, then mixes it; quick at the bowl.</summary>
        Mime = 19,

        /// <summary>The clown who hates children: quick and sloppy, and tires fast from sulking.</summary>
        Clown = 20,
    }
}
