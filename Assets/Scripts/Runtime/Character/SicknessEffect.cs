namespace CircusGame.Character
{
    /// <summary>
    /// The comic smoking diseases from AD3 (docs/art-direction.md). Each one has an intensity on the character
    /// (<see cref="SicknessState"/>). What triggers them and how they escalate is still an open decision.
    /// </summary>
    public enum SicknessEffect
    {
        /// <summary>Skæve ansigter: the face tilts.</summary>
        CrookedFace = 0,
        /// <summary>Grøn i hovedet: the skin turns green.</summary>
        GreenFace = 1,
        /// <summary>Hosteanfald med røgsky: smoke puffs from the mouth.</summary>
        CoughCloud = 2,
        /// <summary>Rystende hænder.</summary>
        ShakyHands = 3,
        /// <summary>Rød, hævet næse.</summary>
        RedNose = 4,
        /// <summary>Hæs stemme. No voice yet, so this is only a value for the audio to read later.</summary>
        HoarseVoice = 5,
        /// <summary>En tand falder ud.</summary>
        LostTooth = 6,
        /// <summary>Sved.</summary>
        Sweat = 7,
        /// <summary>Blod fra øjnene.</summary>
        BleedingEyes = 8,
        /// <summary>Man bliver mega fed: weight beyond the wardrobe slider's maximum.</summary>
        Obesity = 9,
        /// <summary>Man skider over det hele: leaves brown splats behind.</summary>
        Diarrhea = 10,
    }
}
