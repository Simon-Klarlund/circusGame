namespace CircusGame.Character
{
    /// <summary>The English wardrobe text for face tattoos (#55, CH-1).</summary>
    public static class FaceTattooTexts
    {
        /// <summary>Names of the designs, in enum order.</summary>
        public static readonly string[] Names = { "None", "Teardrop", "Three dots", "Cheek star", "Anchor", "Lightning bolt" };

        /// <summary>The wardrobe's remove button. Removing is for good: the wardrobe can't put one back.</summary>
        public const string RemoveButton = "Remove the tattoo (for good)";

        /// <summary>Wardrobe line above the remove button.</summary>
        public static string WardrobeLine(FaceTattoo tattoo) =>
            $"Face tattoo: {Name(tattoo)}. Only the tattoo artist in the jail cell can give you a new one.";

        public static string Name(FaceTattoo tattoo)
        {
            var index = (int)tattoo;
            return index >= 0 && index < Names.Length ? Names[index] : Names[0];
        }
    }
}
