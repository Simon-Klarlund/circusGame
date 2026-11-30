using System;
using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// Final score, stars and success (docs/milestone-2.md, section 6). The audience's hype is the base; in co-op
    /// the judges' average card moves it by at most ±<see cref="ShowTuning.JudgeMaxShift"/> (M2-2). Solo has no judges.
    /// </summary>
    public static class ScoreCalculator
    {
        /// <summary>How much the judges move the score: card 1 gives −max, 5.5 gives 0, 10 gives +max. 0 with no cards.</summary>
        public static float JudgeShift(IReadOnlyList<int> judgeCards, ShowTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (judgeCards == null || judgeCards.Count == 0)
            {
                return 0f;
            }

            var sum = 0f;
            foreach (var card in judgeCards)
            {
                sum += Math.Max(1, Math.Min(10, card));
            }

            var average = sum / judgeCards.Count;
            return (average - 5.5f) / 4.5f * tuning.JudgeMaxShift;
        }

        public static int FinalScore(float hype, IReadOnlyList<int> judgeCards, ShowTuning tuning)
        {
            var score = hype + JudgeShift(judgeCards, tuning);
            return (int)Math.Round(Math.Max(0f, Math.Min(tuning.MaxHype, score)), MidpointRounding.AwayFromZero);
        }

        public static int Stars(int score, ShowTuning tuning)
        {
            var stars = 1;
            foreach (var threshold in tuning.StarThresholds)
            {
                if (score >= threshold)
                {
                    stars++;
                }
            }

            return stars;
        }

        public static bool IsSuccess(int score, ShowTuning tuning) => score >= tuning.SuccessScore;

        /// <summary>Ticket sales in lei. Only shown for now; money that can be spent comes in a later milestone.</summary>
        public static int TicketSalesLei(int score, ShowTuning tuning)
        {
            return (int)Math.Round(tuning.AudienceSize * tuning.TicketPriceLei * (0.5f + score / 100f));
        }
    }
}
