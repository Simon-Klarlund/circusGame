using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// Stefan Lazar's act "Beard and Ladder" as data (docs/milestone-2.md, section 4). Without the ladder the act is the
    /// short version (one beard lift instead of placing, climbing and the final jump); without cigarettes the smoke ring beat is skipped.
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
                // PT-10: Stefan holds the ladder and the performers do the tricks up top.
                beats.Add(new BeatDefinition(BeatType.ClimbLadder, 12f, 0f,
                    "Stefan holds the ladder. Climb to the top! (walk into it with W)", "Sus! Te ţin eu! (Up! I've got you!)"));
                beats.Add(new BeatDefinition(BeatType.FreeAct, 20f, 0f,
                    "Free act on top! Pose (Q), jump, flip, smoke rings", "Arată-le, puiule! (Show them, kid!)"));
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
                    hasLadder ? "Smoke ring from the top! Hold left click, release to blow, then jump through it"
                        : "Smoke ring! Hold left click to inhale, release to blow it at Stefan", "Fum! Un cerc pentru barbă!"));
            }

            if (hasLadder)
            {
                beats.Add(new BeatDefinition(BeatType.Jump, 9f, 3f,
                    "Flip down from the top on the cymbal crash! Spin the mouse in the air, land on your feet", "Sari! Acum!"));
            }

            beats.Add(new BeatDefinition(BeatType.Bow, 7f, 3f,
                "Bow! (Q on the floor facing the crowd, on the cymbal crash)", "Plecăciune, toţi!"));

            return beats;
        }
    }
}
