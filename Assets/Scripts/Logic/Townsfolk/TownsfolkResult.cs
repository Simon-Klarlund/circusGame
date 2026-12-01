namespace CircusGame.Townsfolk
{
    /// <summary>What happened when a player talked to a townsperson. The value is what the network sends, so only ever append.</summary>
    public enum TownsfolkResult : byte
    {
        /// <summary>A chat and a common ability (<c>AbilitySource.NpcTalk</c>), once per in-game day per townsperson.</summary>
        CommonGranted = 0,

        /// <summary>The town's NPC gave the player the town-unique ability (once per player and session).</summary>
        TownGift = 1,

        /// <summary>This player already got today's ability from this townsperson. Only a chat line.</summary>
        AlreadyTalkedToday = 2,

        /// <summary>It is night: the townsfolk have gone home.</summary>
        AwayAtNight = 3,

        /// <summary>The town's NPC already gave this player the town-unique ability. Only a chat line.</summary>
        GiftAlreadyGiven = 4,

        /// <summary>The slots are full and another offer already waits, so nothing could be given (EV-2).</summary>
        NoRoom = 5,
    }
}
