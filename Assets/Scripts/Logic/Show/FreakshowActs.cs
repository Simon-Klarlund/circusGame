using System;
using System.Collections.Generic;
using System.Text;
using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>
    /// The stage side of the 14 approved freakshow artists (#67, FA-4, FA-5): who adds what to a show while on the crew.
    /// The server asks <see cref="Opening"/> once at the start of a show and <see cref="FamilyFactor"/> for every trick.
    /// The crew is at most <see cref="CrewRoster.MaxCrew"/> people, so a show gets at most five of these acts; the caps
    /// in <see cref="FreakshowTuning"/> keep even that a warm-up, not a win.
    /// </summary>
    public static class FreakshowActs
    {
        /// <summary>One act per freakshow artist, the snake person (<see cref="CrewId.SnakeMan"/>) first.</summary>
        public static readonly IReadOnlyList<FreakshowAct> All = new[]
        {
            new FreakshowAct(CrewId.SnakeMan, FreakshowTuning.SnakeManOpeningHype, CrowdReaction.Ooh,
                "The Contortionist folds himself through a hoop and out the other side.", TrickFamily.Stage),
            new FreakshowAct(CrewId.KnifeThrower, FreakshowTuning.KnifeThrowerOpeningHype, CrowdReaction.Gasp,
                "The Blind Knife Thrower pins an apple to the tent pole. Blindfolded. Mostly.", TrickFamily.Stage),
            new FreakshowAct(CrewId.TwoHeadedMan, FreakshowTuning.TwoHeadedManOpeningHype, CrowdReaction.Laugh,
                "The Two-Headed Man bows twice, once for each head.", TrickFamily.Routine),
            new FreakshowAct(CrewId.CannonballMan, FreakshowTuning.CannonballManOpeningHype, CrowdReaction.Cheer,
                "BOOM! The Cannonball Man lands in the sawdust, smoking slightly.", TrickFamily.Ladder),
            new FreakshowAct(CrewId.FireEater, FreakshowTuning.FireEaterOpeningHype, CrowdReaction.Cough,
                "The Fire Eater sneezes a fireball over the front row. Bless you.", TrickFamily.Smoke),
            new FreakshowAct(CrewId.Fakir, FreakshowTuning.FakirOpeningHype, CrowdReaction.Ooh,
                "The Fakir lies down on his bed of nails and yawns.", TrickFamily.Routine),
            new FreakshowAct(CrewId.CigaretteWoman, FreakshowTuning.CigaretteWomanOpeningHype, CrowdReaction.Applause,
                "The Woman with 40 Cigarettes lights all forty at once.", TrickFamily.Smoke),
            new FreakshowAct(CrewId.GlassStrongman, FreakshowTuning.GlassStrongmanOpeningHype, CrowdReaction.Gasp,
                "The Glass-Boned Strongman lifts a feather. The whole tent holds its breath.", TrickFamily.Ladder),
            new FreakshowAct(CrewId.FortuneTeller, FreakshowTuning.FortuneTellerOpeningHype, CrowdReaction.Ooh,
                "The Fortune Teller looks into her ball and predicts a wonderful show."),
            new FreakshowAct(CrewId.Hypnotist, FreakshowTuning.HypnotistOpeningHype, CrowdReaction.Applause,
                "The Hypnotist swings his watch: you are getting very, very excited."),
            new FreakshowAct(CrewId.SmallestHorse, FreakshowTuning.SmallestHorseOpeningHype, CrowdReaction.Cheer,
                "The Smallest Horse in the World trots once round the ring. Awww."),
            new FreakshowAct(CrewId.TattooedGrandmother, FreakshowTuning.TattooedGrandmotherOpeningHype, CrowdReaction.Whistle,
                "The Tattooed Grandmother rolls up a sleeve and shows the anchor on her arm.", TrickFamily.Routine),
            new FreakshowAct(CrewId.Mime, FreakshowTuning.MimeOpeningHype, CrowdReaction.Laugh,
                "The Mime climbs an invisible ladder and waves from the top.", TrickFamily.Ladder),
            new FreakshowAct(CrewId.Clown, FreakshowTuning.ClownOpeningHype, CrowdReaction.Laugh,
                "The Clown Who Hates Children glares at the front row. The grown-ups howl."),
        };

        /// <summary>The act of <paramref name="artist"/>, or null for crew without one (Stefan, the demo and CA artists).</summary>
        public static FreakshowAct For(CrewId artist)
        {
            foreach (var act in All)
            {
                if (act.Artist == artist)
                {
                    return act;
                }
            }

            return null;
        }

        /// <summary>
        /// What the hired artists give a show at its start. <paramref name="showNumber"/> picks whose line the announcer
        /// reads, so a fixed crew doesn't open every show the same way.
        /// </summary>
        public static FreakshowOpening Opening(CrewRoster roster, int showNumber)
        {
            if (roster == null)
            {
                return FreakshowOpening.None;
            }

            var acts = new List<FreakshowAct>();
            var hype = 0f;
            foreach (var act in All)
            {
                if (roster.IsHired(act.Artist))
                {
                    acts.Add(act);
                    hype += act.OpeningHype;
                }
            }

            if (acts.Count == 0)
            {
                return FreakshowOpening.None;
            }

            hype = Math.Min(hype, FreakshowTuning.MaxOpeningHype);
            var featured = (showNumber % acts.Count + acts.Count) % acts.Count;
            var reactions = new List<CrowdReaction>();
            for (var i = 0; i < acts.Count && reactions.Count < FreakshowTuning.MaxOpeningReactions; i++)
            {
                var reaction = acts[(featured + i) % acts.Count].Reaction;
                if (!reactions.Contains(reaction))
                {
                    reactions.Add(reaction);
                }
            }

            var line = new StringBuilder(acts[featured].Line);
            if (acts.Count > 1)
            {
                line.Append(" Also on the bill: ");
                var named = 0;
                for (var i = 1; i < acts.Count; i++)
                {
                    var name = CrewDefinition.Get(acts[(featured + i) % acts.Count].Artist).Name;
                    line.Append(named == 0 ? string.Empty : i == acts.Count - 1 ? " and " : ", ");
                    line.Append(name);
                    named++;
                }

                line.Append('.');
            }

            line.Append($" (+{hype:0} hype)");
            return new FreakshowOpening(hype, line.ToString(), reactions);
        }

        /// <summary>
        /// How much the hired artists add to <paramref name="trick"/> (FA-4): <see cref="FreakshowTuning.FamilyBoost"/> for
        /// each hired artist whose favourite is the trick's family, capped at <see cref="FreakshowTuning.MaxFamilyFactor"/>.
        /// The fixed steps of every show (putting the ladder up, holding it, the bow) get nothing, like with town tastes.
        /// </summary>
        public static float FamilyFactor(CrewRoster roster, TrickType trick)
        {
            if (roster == null || TrickFamilies.IsFixedStep(trick))
            {
                return 1f;
            }

            var family = TrickFamilies.Of(trick);
            var factor = 1f;
            foreach (var act in All)
            {
                if (act.HasFavourite && act.Favourite == family && roster.IsHired(act.Artist))
                {
                    factor *= FreakshowTuning.FamilyBoost;
                }
            }

            return Math.Min(factor, FreakshowTuning.MaxFamilyFactor);
        }
    }
}
