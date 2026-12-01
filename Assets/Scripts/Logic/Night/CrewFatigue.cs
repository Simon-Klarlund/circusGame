using System;

namespace CircusGame.Night
{
    /// <summary>
    /// How night shifts tire the crew (#34, milestone 4 spec section 8, Q35). Fatigue runs from 0 to 100: it rises
    /// while a crew member stands at a post at night and falls while they rest in their bunk or it is day. Tired crew
    /// work slower and sloppier; exhausted crew fall asleep at their post until a player wakes them. Plain rules with
    /// no state, so they can be tested in EditMode. All numbers are guesses to tune after a playtest.
    /// </summary>
    public static class CrewFatigue
    {
        public const float Max = 100f;

        /// <summary>Per minute at a post at night: a whole 20-minute night gives 80.</summary>
        public const float WorkPerMinute = 4f;

        /// <summary>Per minute resting in the bunk at night, and per minute for everyone by day (40 over a 20-minute day).</summary>
        public const float RestPerMinute = 2f;

        /// <summary>From here a crew member is tired: slower and sloppier.</summary>
        public const int TiredFrom = 50;

        /// <summary>From here a crew member falls asleep at their post.</summary>
        public const int ExhaustedFrom = 80;

        /// <summary>Fatigue right after a player wakes a sleeping crew member, so they last a while before dozing off again.</summary>
        public const float AfterWakeUp = 70f;

        /// <summary>Coffee from the phone shop (#83).</summary>
        public const float Coffee = 30f;

        /// <summary>Tired crew work 25 % slower.</summary>
        public const float TiredSpeed = 0.75f;

        /// <summary>Quality points a tired crew member loses on each cigarette, so more fall apart.</summary>
        public const int TiredQualityPenalty = 10;

        public static bool IsTired(float fatigue) => fatigue >= TiredFrom;

        public static bool IsExhausted(float fatigue) => fatigue >= ExhaustedFrom;

        /// <summary>Fatigue after <paramref name="deltaTime"/> seconds, working at a post or resting.</summary>
        public static float Step(float fatigue, float deltaTime, bool working)
        {
            var perSecond = (working ? WorkPerMinute : -RestPerMinute) / 60f;
            return Math.Max(0f, Math.Min(Max, fatigue + perSecond * deltaTime));
        }

        /// <summary>How fast a job goes at this fatigue, 1 when fresh.</summary>
        public static float Speed(float fatigue) => IsTired(fatigue) ? TiredSpeed : 1f;

        /// <summary>English word for how the crew member feels, shown in prompts.</summary>
        public static string Mood(float fatigue, bool asleep)
        {
            if (asleep)
            {
                return "asleep and snoring";
            }

            if (IsExhausted(fatigue))
            {
                return "worn out";
            }

            return IsTired(fatigue) ? "tired" : "fresh";
        }
    }
}
