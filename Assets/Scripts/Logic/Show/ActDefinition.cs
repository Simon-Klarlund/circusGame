using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// Stefan Lazar's act "Beard and Ladder" as data (docs/milestone-2.md, section 4). Without the ladder the act is the
    /// short version (one beard lift instead of beats 1–3 and 6); without cigarettes the smoke ring beat is skipped.
    /// With a built stage that has a trick part, a stage act follows the free act (SB-11).
    /// </summary>
    public static class ActDefinition
    {
        public static IReadOnlyList<BeatDefinition> Build(bool hasLadder, bool hasCigarettes, bool hasStage = false)
        {
            var beats = new List<BeatDefinition>();

            if (hasLadder)
            {
                beats.Add(new BeatDefinition(BeatType.PlaceLadder, 15f, 0f,
                    "Set the ladder up in the spotlight! (E with the ladder)", "Scara! Aici, repede! (Ladder! Here, quick!)"));
                beats.Add(new BeatDefinition(BeatType.HoldLadder, 12f, 0f,
                    "Hold the ladder! Stand by it, hold E and counter the sway with the mouse", "Ţine scara, bre! (Hold the ladder, man!)"));
                beats.Add(new BeatDefinition(BeatType.GrabBeard, 8f, 0f,
                    "Grab the beard! (E at the ladder)", "Prinde barba mea! (Grab my beard!)"));
                beats.Add(new BeatDefinition(BeatType.FreeAct, 20f, 0f,
                    "Free act! Pose (Q), jump, flip, smoke rings", "Arată-le, puiule! (Show them, kid!)"));
            }
            else
            {
                beats.Add(new BeatDefinition(BeatType.BeardLift, 12f, 0f,
                    "No ladder?! Grab the beard (E at Stefan) and she'll toss you up", "Fără scară?! Of... prinde barba. (No ladder?! Ugh... grab the beard.)"));
                beats.Add(new BeatDefinition(BeatType.FreeAct, 20f, 0f,
                    "Free act! Pose (Q), jump, flip, smoke rings", "Arată-le ceva, măcar! (Show them something, at least!)"));
            }

            if (hasStage)
            {
                beats.Add(new BeatDefinition(BeatType.StageAct, StageComboTuning.StageActSeconds, 0f,
                    "Stage act! Use what you built. Trampoline into the ring, swing through the ring, climb up and jump",
                    "Scena voastră! Arătaţi-mi ce aţi construit! (Your stage! Show me what you built!)"));
            }

            if (hasCigarettes)
            {
                beats.Add(new BeatDefinition(BeatType.SmokeRing, 12f, 0f,
                    "Smoke ring! Hold left click to inhale, release to blow it at Stefan", "Fum! Un cerc pentru barbă!"));
            }

            if (hasLadder)
            {
                beats.Add(new BeatDefinition(BeatType.Jump, 9f, 3f,
                    "Jump down from the top on the cymbal crash! Land on your feet", "Sari! Acum!"));
            }

            beats.Add(new BeatDefinition(BeatType.Bow, 7f, 3f,
                "Bow! (Q on the floor facing the crowd, on the cymbal crash)", "Plecăciune, toţi!"));

            return beats;
        }
    }
}
