namespace CircusGame.Art
{
    /// <summary>The prop names <see cref="ArtLibrary.Prop"/> knows. A test checks every one of them is in the library.</summary>
    public static class PropNames
    {
        public const string Barrel = "barrel";
        public const string BarrelOpen = "barrel-open";
        public const string Crate = "box-large";
        public const string CrateSmall = "box";
        public const string CrateOpen = "box-large-open";
        public const string Campfire = "campfire-pit";
        public const string CanvasTent = "tent-canvas";
        public const string Signpost = "signpost";
        public const string Bottle = "bottle-large";
        public const string Bucket = "bucket";
        public const string Workbench = "workbench";
        public const string LogStack = "log_stack";
        public const string Tomato = "tomato";
        public const string Chair = "chair";
        public const string CoatRack = "coatRackStanding";
        public const string Mirror = "bathroomMirror";
        public const string FloorLamp = "lampSquareFloor";
        public const string CardboardBox = "cardboardBoxClosed";
        public const string CardboardBoxOpen = "cardboardBoxOpen";
        public const string Radio = "radio";

        /// <summary>Every name above, for the library test.</summary>
        public static readonly string[] All =
        {
            Barrel, BarrelOpen, Crate, CrateSmall, CrateOpen, Campfire, CanvasTent, Signpost, Bottle, Bucket, Workbench,
            LogStack, Tomato, Chair, CoatRack, Mirror, FloorLamp, CardboardBox, CardboardBoxOpen, Radio,
        };
    }
}
