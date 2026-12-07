using System.Collections.Generic;
using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>
    /// The cards each freak brings to the planning bench (SP-1): everyone can bow, pose and smoke a pack; Stefan has her beard act and every
    /// other crew member one signature move. Hype per second grows with the energy a move costs, so a freak's energy is never enough to fill
    /// the 30 seconds with signature moves alone. Numbers are guesses (SP-6).
    /// </summary>
    public static class ShowMoves
    {
        public static readonly ShowMove Bow = new ShowMove("bow", "Bow", 2, 0, 2f, TrickFamily.Routine);
        public static readonly ShowMove Pose = new ShowMove("pose", "Strike a Pose", 3, 6, 6f, TrickFamily.Routine);
        public static readonly ShowMove Smoke = new ShowMove("smoke", "Smoke a Pack", 4, 10, 10f, TrickFamily.Smoke, true);

        static readonly ShowMove[] k_Stefan =
        {
            new ShowMove("comb", "Comb the Beard", 3, 8, 7f, TrickFamily.Routine),
            new ShowMove("braid", "Beard Braid Twirl", 5, 20, 14f, TrickFamily.Routine),
            new ShowMove("ladder", "Beard Ladder Climb", 8, 40, 28f, TrickFamily.Ladder),
            new ShowMove("tug", "Beard Tug-of-War", 8, 45, 31f, TrickFamily.Stage),
        };

        /// <summary>Every card <paramref name="freak"/> can put on their lane, the shared ones first.</summary>
        public static IReadOnlyList<ShowMove> For(CrewId freak)
        {
            var list = new List<ShowMove> { Bow, Pose, Smoke };
            if (freak == CrewId.Stefan)
            {
                list.AddRange(k_Stefan);
            }
            else
            {
                list.Add(Signature(freak));
            }

            return list;
        }

        /// <summary>The card with this id in <paramref name="freak"/>'s hand, or null.</summary>
        public static ShowMove Find(CrewId freak, string id)
        {
            foreach (var move in For(freak))
            {
                if (move.Id == id)
                {
                    return move;
                }
            }

            return null;
        }

        static ShowMove Signature(CrewId freak)
        {
            switch (freak)
            {
                case CrewId.Mouse: return Sig("Mouse Parade", 5, 22, 15f, TrickFamily.Routine);
                case CrewId.BlindMan: return Sig("Blind Juggling", 6, 30, 20f, TrickFamily.Stage);
                case CrewId.SnakeMan: return Sig("Through the Hoop", 6, 32, 22f, TrickFamily.Stage);
                case CrewId.Bear: return Sig("Bear on a Bicycle", 8, 42, 29f, TrickFamily.Stage);
                case CrewId.Tiger: return Sig("Fire Hoop Leap", 5, 35, 24f, TrickFamily.Stage);
                case CrewId.Dwarf: return Sig("Stilt Walk", 6, 28, 19f, TrickFamily.Ladder);
                case CrewId.FatMan: return Sig("Belly Drum Solo", 6, 30, 20f, TrickFamily.Routine);
                case CrewId.KnifeThrower: return Sig("Apple on the Pole", 6, 38, 26f, TrickFamily.Stage);
                case CrewId.TwoHeadedMan: return Sig("Duet for One", 7, 34, 23f, TrickFamily.Routine);
                case CrewId.CannonballMan: return Sig("Cannon Shot", 4, 40, 27f, TrickFamily.Ladder);
                case CrewId.FireEater: return Sig("Fire Breath", 5, 36, 25f, TrickFamily.Smoke);
                case CrewId.Fakir: return Sig("Bed of Nails", 8, 34, 23f, TrickFamily.Routine);
                case CrewId.CigaretteWoman: return Sig("Forty at Once", 6, 36, 25f, TrickFamily.Smoke);
                case CrewId.GlassStrongman: return Sig("Lift the Feather", 5, 30, 21f, TrickFamily.Ladder);
                case CrewId.FortuneTeller: return Sig("Read the Front Row", 7, 26, 18f, TrickFamily.Routine);
                case CrewId.Hypnotist: return Sig("Mass Hypnosis", 8, 40, 28f, TrickFamily.Routine);
                case CrewId.SmallestHorse: return Sig("Lap of Honour", 5, 20, 14f, TrickFamily.Routine);
                case CrewId.TattooedGrandmother: return Sig("Sleeve Reveal", 4, 22, 15f, TrickFamily.Routine);
                case CrewId.Mime: return Sig("Invisible Ladder", 6, 30, 21f, TrickFamily.Ladder);
                case CrewId.Clown: return Sig("Glare at the Kids", 4, 24, 17f, TrickFamily.Routine);
                default: return Sig("Party Piece", 5, 25, 17f, TrickFamily.Routine);
            }
        }

        static ShowMove Sig(string name, int seconds, int energy, float hype, TrickFamily family) =>
            new ShowMove("signature", name, seconds, energy, hype, family);
    }
}
