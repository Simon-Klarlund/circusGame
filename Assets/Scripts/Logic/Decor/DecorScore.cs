using System;
using System.Collections.Generic;

namespace CircusGame.Decor
{
    /// <summary>
    /// What the lot's decor is worth to a show (#502): points from the standing pieces, with each further piece of one kind worth
    /// <see cref="DecorTuning.DiminishingShare"/> of the one before, and a total cap. The score becomes a fill bonus (like posters and
    /// marketing) and a little start hype. Engine-free; every machine works it out from the synced list.
    /// </summary>
    public static class DecorScore
    {
        /// <summary>The decor score of the standing pieces, 0 to <see cref="DecorTuning.MaxScore"/>.</summary>
        public static double Of(IReadOnlyList<DecorPiece> pieces)
        {
            var counts = new int[256];
            var total = 0.0;
            foreach (var piece in pieces)
            {
                var definition = DecorCatalog.Get(piece.Kind);
                if (definition == null)
                {
                    continue;
                }

                total += definition.Score * Math.Pow(DecorTuning.DiminishingShare, counts[(int)piece.Kind]++);
            }

            return Math.Min(DecorTuning.MaxScore, total);
        }

        /// <summary>0 to 1: how much of the most decor can give this lot has.</summary>
        public static double Fraction(double score) => Math.Max(0.0, Math.Min(1.0, score / DecorTuning.MaxScore));

        /// <summary>Extra share of seats filled at the next show.</summary>
        public static double FillBonus(double score) => Fraction(score) * DecorTuning.MaxFillBonus;

        /// <summary>Extra start hype at the next show.</summary>
        public static float StartHype(double score) => (float)Fraction(score) * DecorTuning.MaxStartHype;
    }
}
