using System;

namespace CircusGame.Townsfolk
{
    /// <summary>The townsfolk's English lines (CH-1, #74). Each has a name, two chat lines that take turns by day, and a gift line.</summary>
    public static class TownsfolkTexts
    {
        /// <summary>The prompt shown next to a townsperson by day.</summary>
        public const string Prompt = "E: talk";

        /// <summary>The prompt's name line, shown above <see cref="Prompt"/>.</summary>
        public static string Name(Townsperson npc)
        {
            switch (npc)
            {
                case Townsperson.Fisherman: return "Vasile the fisherman";
                case Townsperson.Baker: return "Rodica the baker";
                case Townsperson.Accordionist: return "Old Petru, the accordion player";
                default: throw new ArgumentOutOfRangeException(nameof(npc));
            }
        }

        /// <summary>The chat lines of a townsperson. <see cref="ChatLine"/> picks one by day.</summary>
        public static string[] ChatLines(Townsperson npc)
        {
            switch (npc)
            {
                case Townsperson.Fisherman:
                    return new[]
                    {
                        "\"The Danube gave me a carp as long as my arm this morning. Then it took it back.\"",
                        "\"A circus in Braila? Last time it was a bear on a bicycle. Is the bear still with you?\"",
                    };
                case Townsperson.Baker:
                    return new[]
                    {
                        "\"Covrigi, still warm! No? Then at least smell them, that's free.\"",
                        "\"My cousin saw your show. She laughed so hard she dropped a whole tray of bread.\"",
                    };
                case Townsperson.Accordionist:
                    return new[]
                    {
                        "\"I have played this square for forty years. The square has not got tired of me yet.\"",
                        "\"Listen... that is a song about a girl from Galati. Nobody in Braila likes it. I play it anyway.\"",
                    };
                default:
                    throw new ArgumentOutOfRangeException(nameof(npc));
            }
        }

        /// <summary>Today's chat line: the lines take turns from one in-game day to the next.</summary>
        public static string ChatLine(Townsperson npc, int dayNumber)
        {
            var lines = ChatLines(npc);
            var index = ((dayNumber % lines.Length) + lines.Length) % lines.Length;
            return lines[index];
        }

        /// <summary>What a townsperson says when they hand over something, after the chat line.</summary>
        public static string GiftLine(Townsperson npc)
        {
            switch (npc)
            {
                case Townsperson.Fisherman: return "\"Here, an old fisherman's trick. Don't tell your friends.\"";
                case Townsperson.Baker: return "\"Take this with you. Only you, mind. The others can buy bread.\"";
                case Townsperson.Accordionist: return "\"You have a Braila heart. Let me teach you the Braila charm. Nobody else in your troupe gets it.\"";
                default: throw new ArgumentOutOfRangeException(nameof(npc));
            }
        }

        /// <summary>The whole line shown to the player who talked, for a result on a given day.</summary>
        public static string For(Townsperson npc, TownsfolkResult result, int dayNumber, string abilityName = null)
        {
            var name = Name(npc);
            switch (result)
            {
                case TownsfolkResult.CommonGranted:
                case TownsfolkResult.TownGift:
                    // Name what was given, so the line alone says it (#395).
                    return $"{name}: {ChatLine(npc, dayNumber)} {GiftLine(npc)}" +
                        (string.IsNullOrEmpty(abilityName) ? string.Empty : $" (New ability: {abilityName})");
                case TownsfolkResult.AlreadyTalkedToday:
                    return $"{name}: {ChatLine(npc, dayNumber)} \"Come back tomorrow, I have nothing more to teach today.\"";
                case TownsfolkResult.GiftAlreadyGiven:
                    return $"{name}: {ChatLine(npc, dayNumber)} \"The charm is yours already. Use it well.\"";
                case TownsfolkResult.NoRoom:
                    return $"{name}: \"Your head is too full for anything new. Make some room first.\"";
                default:
                    return $"{name} has gone home for the night. Come back by day.";
            }
        }
    }
}
