using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// Stefan Lazar's act "Skæg og stige" as data (docs/milestone-2.md, section 4). Without the ladder the act is the
    /// short version (one beard lift instead of beats 1–3 and 6); without cigarettes the smoke ring beat is skipped.
    /// </summary>
    public static class ActDefinition
    {
        public static IReadOnlyList<BeatDefinition> Build(bool hasLadder, bool hasCigarettes)
        {
            var beats = new List<BeatDefinition>();

            if (hasLadder)
            {
                beats.Add(new BeatDefinition(BeatType.PlaceLadder, 15f, 0f,
                    "Stil stigen op i spotlightet! (E med stigen)", "Scara! Aici, repede!"));
                beats.Add(new BeatDefinition(BeatType.HoldLadder, 12f, 0f,
                    "Hold stigen! Stå ved den, hold E og mod-styr svajet med musen", "Ţine scara, bre!"));
                beats.Add(new BeatDefinition(BeatType.GrabBeard, 8f, 0f,
                    "Grib skægget! (E ved stigen)", "Prinde barba mea!"));
                beats.Add(new BeatDefinition(BeatType.FreeAct, 20f, 0f,
                    "Frit nummer! Posér (Q), hop, flip, røgring", "Arată-le, puiule!"));
            }
            else
            {
                beats.Add(new BeatDefinition(BeatType.BeardLift, 12f, 0f,
                    "Ingen stige?! Grib skægget (E ved Stefan), så kaster hun dig op", "Fără scară?! Of... prinde barba."));
                beats.Add(new BeatDefinition(BeatType.FreeAct, 20f, 0f,
                    "Frit nummer! Posér (Q), hop, flip, røgring", "Arată-le ceva, măcar!"));
            }

            if (hasCigarettes)
            {
                beats.Add(new BeatDefinition(BeatType.SmokeRing, 12f, 0f,
                    "Røgring! Hold venstre klik for at inhalere, slip for at puste mod Stefan", "Fum! Un cerc pentru barbă!"));
            }

            if (hasLadder)
            {
                beats.Add(new BeatDefinition(BeatType.Jump, 9f, 3f,
                    "Spring ned fra toppen på bækkenslaget! Land på benene", "Sari! Acum!"));
            }

            beats.Add(new BeatDefinition(BeatType.Bow, 7f, 3f,
                "Buk! (Q på gulvet mod publikum, på bækkenslaget)", "Plecăciune, toţi!"));

            return beats;
        }
    }
}
