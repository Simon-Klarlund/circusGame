namespace CircusGame.Character
{
    /// <summary>The faces a character can pull (GFX-31). <see cref="FacePoses.For"/> turns each into numbers the rig blends to.</summary>
    public enum FaceExpression : byte
    {
        Neutral = 0,
        Smile = 1,
        Laugh = 2,
        Frown = 3,
        Shock = 4,
        Sick = 5,
        /// <summary>Mouth wide open, eyes squeezed.</summary>
        Cough = 6,
        /// <summary>Lips pursed round a cigarette, eyes half closed.</summary>
        Smoking = 7,
    }
}
