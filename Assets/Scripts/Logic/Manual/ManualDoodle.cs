namespace CircusGame.Manual
{
    /// <summary>The drawing on a page of Viorel's manual. The manual is mostly drawings (LOT-2).</summary>
    public enum ManualDoodle : byte
    {
        /// <summary>The huge debt figure circled three times, and an angry moustache.</summary>
        Debt = 0,

        /// <summary>A sun over a tent, a moon over a cigarette.</summary>
        DayAndNight = 1,

        /// <summary>Tent and cigarettes, arrows to a pile of coins, an arrow from the coins to Viorel.</summary>
        Money = 2,

        /// <summary>Little stick people with a hiring sign.</summary>
        Hiring = 3,

        /// <summary>The police bear in a hat, with a jail cell scribbled out.</summary>
        DontGetCaught = 4,
    }
}
