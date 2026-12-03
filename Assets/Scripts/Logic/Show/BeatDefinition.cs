namespace CircusGame.Show
{
    /// <summary>One beat of the act: what to do, how long it lasts, when the cymbal hits and what is on screen.</summary>
    public sealed class BeatDefinition
    {
        public BeatType Type { get; }

        /// <summary>The beat ends after this many seconds, or earlier when its goal is reached.</summary>
        public float DurationSeconds { get; }

        /// <summary>Seconds after the beat starts when the cymbal hits ("now!").</summary>
        public float CymbalAtSeconds { get; }

        /// <summary>Helper text at the bottom of the screen (on by default in milestone 2, M2-7).</summary>
        public string HelperText { get; }

        /// <summary>Stefan's line in her made-up Romanian-ish language.</summary>
        public string StefanLine { get; }

        public BeatDefinition(BeatType type, float durationSeconds, float cymbalAtSeconds, string helperText, string stefanLine)
        {
            Type = type;
            DurationSeconds = durationSeconds;
            CymbalAtSeconds = cymbalAtSeconds;
            HelperText = helperText;
            StefanLine = stefanLine;
        }

        /// <summary>Tricks that count fully in this beat; anything else gets the off-beat multiplier.</summary>
        public bool Counts(TrickType trick)
        {
            switch (Type)
            {
                case BeatType.PlaceLadder: return trick == TrickType.LadderPlaced;
                case BeatType.GrabBeard: return trick == TrickType.GrabBeard;
                case BeatType.SmokeRing: return trick == TrickType.SmokeRing || trick == TrickType.SmokeDive;
                case BeatType.Jump:
                    return trick == TrickType.JumpFromLadder || trick == TrickType.Flip || trick == TrickType.Landing ||
                           trick == TrickType.TrampolineBounce || trick == TrickType.SmokeDive;
                case BeatType.Bow: return trick == TrickType.Bow;
                case BeatType.BeardLift: return trick == TrickType.GrabBeard || trick == TrickType.Flip || trick == TrickType.Landing;
                case BeatType.FreeAct:
                    return trick == TrickType.Pose || trick == TrickType.JumpFromLadder || trick == TrickType.Flip ||
                           trick == TrickType.Landing || trick == TrickType.SmokeRing || trick == TrickType.SmokeDive || trick == TrickType.Bow ||
                           CircusGame.Stage.StageTricks.IsStageTrick(trick) || StageComboTuning.IsCombo(trick);
                case BeatType.StageAct:
                    return trick == TrickType.JumpFromLadder || trick == TrickType.Flip || trick == TrickType.Landing ||
                           CircusGame.Stage.StageTricks.IsStageTrick(trick) || StageComboTuning.IsCombo(trick);
                default: return false;
            }
        }
    }
}
