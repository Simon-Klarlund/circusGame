namespace CircusGame.Character
{
    /// <summary>The three drop-off customers' looks (#443), in the order of <c>CustomerDefinition.All</c>: baker, old lady, dock worker.</summary>
    public static class CustomerLooks
    {
        public const int Count = 3;

        /// <summary>The look of customer <paramref name="index"/> (wraps around for more customers).</summary>
        public static NpcLook For(int index)
        {
            var look = NpcLook.Default;
            look.BrowAngle = 0.7f;
            switch (((index % Count) + Count) % Count)
            {
                case 0: // the nervous baker, shady in a flat cap
                    look.Weight = 0.75f;
                    look.Skin = 0;
                    look.Beard = FacialHair.Moustache;
                    look.ShirtRgb = 0x4D4D5C;
                    look.Extras = AppearanceExtras.None.WithHat(Hat.FlatCap).WithHatColor(2);
                    break;
                case 1: // the old lady by the church
                    look.Weight = 0.35f;
                    look.Skin = 5;
                    look.Hair = HairStyle.Curly;
                    look.HairColor = 4;
                    look.ShirtRgb = 0x4D3340;
                    look.Height = 0.93f;
                    look.BrowAngle = 0.4f;
                    look.Extras = AppearanceExtras.None.WithAccessory(Accessory.RoundGlasses);
                    break;
                default: // the dock worker under the bridge
                    look.Weight = 0.9f;
                    look.Skin = 2;
                    look.HairColor = 0;
                    look.Beard = FacialHair.Beard;
                    look.ShirtRgb = 0x3A4A5C;
                    look.Height = 1.04f;
                    look.Extras = AppearanceExtras.None.WithHat(Hat.Beanie).WithHatColor(1);
                    break;
            }

            return look;
        }
    }
}
