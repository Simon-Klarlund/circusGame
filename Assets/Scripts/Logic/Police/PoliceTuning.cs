namespace CircusGame.Police
{
    /// <summary>
    /// Every number of the police bear (#52), the jail night (#53) and bail (#54) in one place, so playtests can retune
    /// them without hunting through the code. All values are guesses (decision-tree PB-1 and following). Distances are
    /// in metres on the ground plane, speeds in m/s, money in lei.
    /// </summary>
    public static class PoliceTuning
    {
        /// <summary>How far the bear sees a player on foot who carries illegal goods.</summary>
        public const float SightRange = 14f;

        /// <summary>The bear's walking pace on patrol. Players walk 4 m/s.</summary>
        public const float PatrolSpeed = 3f;

        /// <summary>Chase pace: faster than walking (4) but slower than a sprint (6.5), so running away works.</summary>
        public const float ChaseSpeed = 6f;

        /// <summary>Within this distance the bear has caught its target.</summary>
        public const float CatchDistance = 1.5f;

        /// <summary>Further away than this and the bear loses the player and gives up.</summary>
        public const float GiveUpDistance = 30f;

        /// <summary>The longest a chase lasts (milestone 3 spec: 15 s).</summary>
        public const float ChaseSeconds = 15f;

        /// <summary>After giving up, the bear ignores everyone for this long so it doesn't re-notice at once.</summary>
        public const float CooldownSeconds = 3f;

        /// <summary>The bear is close enough to a patrol point when it is within this distance.</summary>
        public const float WaypointReachedDistance = 0.4f;

        /// <summary>Share of the shared wallet's dirty money taken as a fine when someone is caught (M3-5: 20 %).</summary>
        public const int FinePercent = 20;

        /// <summary>
        /// A caught player is released at this point of the next day's day phase (M4-9: noon, 0.5 of a 20 minute day
        /// is 10 minutes in).
        /// </summary>
        public const double ReleaseDayProgress = 0.5;

        /// <summary>What a friend pays, in dirty lei from the shared wallet, to let a caught player out early (Q39).</summary>
        public const long BailPrice = 100;

        /// <summary>
        /// The tent yard, where the bear can't see anyone: the big top, the prep room, the back room and the spawn
        /// area. A rectangle on the ground plane (x and z in metres).
        /// </summary>
        public const float YardMinX = -20f;
        public const float YardMaxX = 20f;
        public const float YardMinZ = -14f;
        public const float YardMaxZ = 30f;

        /// <summary>
        /// The police station on Strada Mare (#409, CH-4d): a footprint on the ground plane, its front door spot on the
        /// street (also where the bear starts and where a released player stands) and the middle of the cell inside it.
        /// </summary>
        public const float StationMinX = 84f;
        public const float StationMaxX = 96f;
        public const float StationMinZ = 20f;
        public const float StationMaxZ = 29f;
        public static readonly PlanePoint StationDoor = new PlanePoint(90f, 18f);
        public static readonly PlanePoint CellCentre = new PlanePoint(92f, 25f);

        /// <summary>
        /// The bear's beat through town (docs/braila-town.md, #384, CH-4g), a closed loop from the station's door: the
        /// east gate, Lane B up to the bakery street (45, 104) with a detour east to (58, 104) past the bakery drop-off (59, 103),
        /// back down Lane B, the main road to the crossroads, home. The bakery is on it, the church drop-off (46, 120) is only
        /// sometimes in sight and the bridge (150, 90) is never.
        /// </summary>
        public static readonly PlanePoint[] PatrolRoute =
        {
            StationDoor,
            new PlanePoint(36f, 14f),
            new PlanePoint(45f, 14f),
            new PlanePoint(45f, 104f),
            new PlanePoint(58f, 104f),
            new PlanePoint(45f, 104f),
            new PlanePoint(45f, 14f),
            new PlanePoint(100f, 14f),
            new PlanePoint(96f, 14f),
        };
    }
}
