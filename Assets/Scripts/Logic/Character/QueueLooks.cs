namespace CircusGame.Character
{
    /// <summary>
    /// Everyday Braila townsfolk for the ticket line (#477, SH-3): varied but fixed looks, picked from the person's running number so
    /// every machine draws the same line. No circus hats; caps, bowlers and beanies only.
    /// </summary>
    public static class QueueLooks
    {
        static readonly HairStyle[] k_Hair = { HairStyle.Short, HairStyle.Bald, HairStyle.Curly, HairStyle.Long, HairStyle.Slicked, HairStyle.Ponytail };
        static readonly FacialHair[] k_Beard = { FacialHair.None, FacialHair.Moustache, FacialHair.None, FacialHair.Beard, FacialHair.None, FacialHair.Sideburns };
        static readonly Hat[] k_Hats = { Hat.None, Hat.FlatCap, Hat.None, Hat.Bowler, Hat.None, Hat.Beanie, Hat.None };

        // Worn, muted coats and shirts: brown, olive, navy, grey, rust, mustard, plum.
        static readonly uint[] k_Shirts = { 0x6B4F3A, 0x5C6440, 0x37435C, 0x6E6E6A, 0x8A4B32, 0x9A7F3C, 0x5A3E52, 0x46594F };

        /// <summary>The look of queue person number <paramref name="index"/> (any int, also negative).</summary>
        public static NpcLook For(int index)
        {
            var n = (uint)index * 2654435761u;
            var look = NpcLook.Default;
            look.Weight = 0.2f + (n % 7) * 0.11f;
            look.HeadWidth = 0.35f + ((n >> 3) % 5) * 0.07f;
            look.NoseSize = 0.3f + ((n >> 6) % 5) * 0.1f;
            look.EyeSize = 0.4f + ((n >> 9) % 3) * 0.1f;
            look.BrowAngle = 0.35f + ((n >> 11) % 4) * 0.1f;
            look.Height = 0.92f + ((n >> 13) % 6) * 0.025f;
            look.Skin = (int)((n >> 16) % 6);
            look.Hair = k_Hair[(n >> 19) % (uint)k_Hair.Length];
            look.HairColor = (int)((n >> 22) % 5);
            look.Beard = k_Beard[(n >> 25) % (uint)k_Beard.Length];
            look.ShirtRgb = k_Shirts[(uint)index % (uint)k_Shirts.Length];
            var hat = k_Hats[(n >> 27) % (uint)k_Hats.Length];
            look.Extras = hat == Hat.None ? AppearanceExtras.None : AppearanceExtras.None.WithHat(hat).WithHatColor((int)((n >> 29) % 4));
            return look;
        }
    }
}
